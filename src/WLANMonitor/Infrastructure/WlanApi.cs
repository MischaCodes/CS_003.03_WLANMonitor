using System.Runtime.InteropServices;
using System.Text;
using WLANMonitor.Domain;

namespace WLANMonitor.Infrastructure;

/// <summary>
/// Dünne Hülle um die native Windows-WLAN-API (wlanapi.dll): liefert die aktuelle Verbindung (Netz, Signal, Tempo, Kanal)
/// und meldet Änderungen der Verbindung sofort per Ereignis.
/// </summary>
public sealed class WlanApi : IDisposable
{
    /// <summary>Benachrichtigungsquelle „Auto Configuration Module“ (alle Verbindungsereignisse).</summary>
    private const uint SourceAcm = 0x00000008;

    /// <summary>Abfrage-Codes für WlanQueryInterface.</summary>
    private const int OpcodeCurrentConnection = 7;
    private const int OpcodeChannelNumber = 8;
    private const int OpcodeRssi = 0x10000102;   // wlan_intf_opcode_rssi (Teil der Verbindungsverwaltung, daher der hohe Code)

    /// <summary>Zustand „verbunden“ der Schnittstelle.</summary>
    private const int StateConnected = 1;

    // Versätze in WLAN_CONNECTION_ATTRIBUTES (64-Bit): Zustand(4), Modus(4), Profilname(512), danach die Funkdaten.
    private const int OffsetSsidLength = 520;
    private const int OffsetSsid = 524;
    private const int OffsetBssid = 560;
    private const int OffsetPhyType = 568;
    private const int OffsetQuality = 576;
    private const int OffsetRxRate = 580;
    private const int OffsetTxRate = 584;
    private const int OffsetSecurityEnabled = 588;
    private const int OffsetAuthAlgorithm = 596;
    private const int ConnectionSize = 604;

    // Aufbau von WLAN_BSS_ENTRY (Größe 360 Byte): Versatz der benötigten Felder.
    private const int BssEntrySize = 360;
    private const int BssOffsetBssid = 40;
    private const int BssOffsetFrequency = 92;

    /// <summary>Benachrichtigung, die Windows an die Rückruffunktion übergibt.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct NotificationData
    {
        public uint Source;
        public uint Code;
        public Guid InterfaceGuid;
        public uint DataSize;
        public IntPtr Data;
    }

    /// <summary>Beschreibung eines WLAN-Adapters in der Adapterliste.</summary>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct InterfaceInfo
    {
        public Guid Guid;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Description;
        public int State;
    }

    private delegate void NotificationCallback(ref NotificationData data, IntPtr context);

    [DllImport("wlanapi.dll")]
    private static extern uint WlanOpenHandle(uint clientVersion, IntPtr reserved, out uint negotiatedVersion, out IntPtr handle);

    [DllImport("wlanapi.dll")]
    private static extern uint WlanCloseHandle(IntPtr handle, IntPtr reserved);

    [DllImport("wlanapi.dll")]
    private static extern uint WlanEnumInterfaces(IntPtr handle, IntPtr reserved, out IntPtr list);

    [DllImport("wlanapi.dll")]
    private static extern uint WlanQueryInterface(IntPtr handle, ref Guid interfaceGuid, int opcode, IntPtr reserved,
        out uint dataSize, out IntPtr data, IntPtr opcodeValueType);

    [DllImport("wlanapi.dll")]
    private static extern uint WlanGetNetworkBssList(IntPtr handle, ref Guid interfaceGuid, IntPtr ssid, int bssType,
        bool securityEnabled, IntPtr reserved, out IntPtr list);

    [DllImport("wlanapi.dll")]
    private static extern uint WlanRegisterNotification(IntPtr handle, uint source, bool ignoreDuplicate,
        NotificationCallback? callback, IntPtr context, IntPtr reserved, IntPtr previousSource);

    [DllImport("wlanapi.dll")]
    private static extern void WlanFreeMemory(IntPtr memory);

    private IntPtr _handle;

    /// <summary>Hält die Rückruffunktion fest, damit der Garbage Collector sie nicht einsammelt, solange Windows sie aufrufen kann.</summary>
    private readonly NotificationCallback _callback;

    /// <summary>
    /// Wird ausgelöst, wenn sich die Verbindung ändert (Aufbau, Abbruch, Trennung ...).
    /// Achtung: Der Aufruf kommt aus einem Windows-Hintergrundthread.
    /// </summary>
    public event Action? Changed;

    /// <summary>Öffnet die WLAN-API und registriert sich für Verbindungsereignisse.</summary>
    public WlanApi()
    {
        _callback = (ref NotificationData data, IntPtr _) =>
        {
            if (data.Source == SourceAcm)
            {
                Changed?.Invoke();
            }
        };
        if (WlanOpenHandle(2, IntPtr.Zero, out _, out _handle) != 0)
        {
            _handle = IntPtr.Zero;   // Kein WLAN-Dienst vorhanden (z. B. Desktop ohne WLAN).
            return;
        }
        WlanRegisterNotification(_handle, SourceAcm, false, _callback, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
    }

    /// <summary>
    /// Liefert die aktuelle Verbindung. Gibt es mehrere Adapter, gewinnt der verbundene; ohne Adapter kommt <see cref="WlanLink.None"/>.
    /// </summary>
    public WlanLink Query()
    {
        if (_handle == IntPtr.Zero || WlanEnumInterfaces(_handle, IntPtr.Zero, out var list) != 0)
        {
            return WlanLink.None;
        }
        try
        {
            // Aufbau der Liste: Anzahl (4 Byte), Index (4 Byte), danach die Adapter nacheinander.
            var count = Marshal.ReadInt32(list);
            var size = Marshal.SizeOf<InterfaceInfo>();
            WlanLink? first = null;
            for (var i = 0; i < count; i++)
            {
                var link = QueryConnection(Marshal.PtrToStructure<InterfaceInfo>(list + 8 + i * size));
                if (link.Connected)
                {
                    return link;
                }
                first ??= link;
            }
            return first ?? WlanLink.None;
        }
        finally
        {
            WlanFreeMemory(list);
        }
    }

    /// <summary>Fragt für einen Adapter die Verbindung, die Empfangsstärke und den Kanal ab.</summary>
    private WlanLink QueryConnection(InterfaceInfo info)
    {
        var guid = info.Guid;
        var disconnected = new WlanLink(true, false, info.Description, guid);
        if (info.State != StateConnected ||
            WlanQueryInterface(_handle, ref guid, OpcodeCurrentConnection, IntPtr.Zero, out var size, out var data, IntPtr.Zero) != 0)
        {
            return disconnected;
        }
        try
        {
            if (size < ConnectionSize)
            {
                return disconnected;
            }
            var ssidLength = Math.Min(Marshal.ReadInt32(data, OffsetSsidLength), 32);
            var ssidBytes = new byte[ssidLength];
            Marshal.Copy(data + OffsetSsid, ssidBytes, 0, ssidLength);
            var bssid = new byte[6];
            Marshal.Copy(data + OffsetBssid, bssid, 0, 6);
            var bssidText = Wireless.Address(bssid);

            var (frequencyKhz, channelFromList) = FindAccessPoint(guid, bssid);
            var channel = channelFromList > 0 ? channelFromList : ReadChannel(guid);
            var band = frequencyKhz > 0 ? Wireless.Band(frequencyKhz) : Wireless.BandOfChannel(channel);
            var rssi = ReadRssi(guid);
            var quality = Marshal.ReadInt32(data, OffsetQuality);

            return new WlanLink(
                true, true, info.Description, guid,
                Encoding.UTF8.GetString(ssidBytes), bssidText,
                rssi, rssi is { } dbm ? Wireless.PercentFromDbm(dbm) : quality,
                band, channel,
                Wireless.Standard(Marshal.ReadInt32(data, OffsetPhyType)),
                Wireless.Security(Marshal.ReadInt32(data, OffsetAuthAlgorithm), Marshal.ReadInt32(data, OffsetSecurityEnabled) != 0),
                (int)((uint)Marshal.ReadInt32(data, OffsetRxRate) / 1000),
                (int)((uint)Marshal.ReadInt32(data, OffsetTxRate) / 1000));
        }
        finally
        {
            WlanFreeMemory(data);
        }
    }

    /// <summary>Sucht den verbundenen Zugangspunkt in der Liste der gehörten Netze und liefert seine Frequenz (kHz) und seinen Kanal.</summary>
    private (long FrequencyKhz, int Channel) FindAccessPoint(Guid interfaceGuid, byte[] bssid)
    {
        // BSS-Typ 3 = alle (Infrastruktur und Ad-hoc). Die Liste kommt aus dem Zwischenspeicher von Windows, ein Funkscan ist nicht nötig.
        if (WlanGetNetworkBssList(_handle, ref interfaceGuid, IntPtr.Zero, 3, false, IntPtr.Zero, out var list) != 0)
        {
            return (0, 0);
        }
        try
        {
            var count = Marshal.ReadInt32(list, 4);
            var entryBssid = new byte[6];
            for (var i = 0; i < count; i++)
            {
                var entry = list + 8 + i * BssEntrySize;
                Marshal.Copy(entry + BssOffsetBssid, entryBssid, 0, 6);
                if (entryBssid.AsSpan().SequenceEqual(bssid))
                {
                    var frequency = (uint)Marshal.ReadInt32(entry, BssOffsetFrequency);
                    return (frequency, Wireless.Channel(frequency));
                }
            }
        }
        finally
        {
            WlanFreeMemory(list);
        }
        return (0, 0);
    }

    /// <summary>Empfangsstärke der aktuellen Verbindung in dBm; null, wenn Windows keine meldet.</summary>
    private int? ReadRssi(Guid guid)
    {
        if (WlanQueryInterface(_handle, ref guid, OpcodeRssi, IntPtr.Zero, out var size, out var data, IntPtr.Zero) != 0)
        {
            return null;
        }
        try
        {
            var value = size >= 4 ? Marshal.ReadInt32(data) : 0;
            return value is < 0 and > -120 ? value : null;
        }
        finally
        {
            WlanFreeMemory(data);
        }
    }

    /// <summary>Kanalnummer der aktuellen Verbindung (Ersatz, falls der Zugangspunkt nicht in der Liste steht); 0, wenn unbekannt.</summary>
    private int ReadChannel(Guid guid)
    {
        if (WlanQueryInterface(_handle, ref guid, OpcodeChannelNumber, IntPtr.Zero, out var size, out var data, IntPtr.Zero) != 0)
        {
            return 0;
        }
        try
        {
            return size >= 4 ? Marshal.ReadInt32(data) : 0;
        }
        finally
        {
            WlanFreeMemory(data);
        }
    }

    /// <summary>Meldet die Rückruffunktion ab und schließt die WLAN-API.</summary>
    public void Dispose()
    {
        if (_handle == IntPtr.Zero)
        {
            return;
        }
        WlanRegisterNotification(_handle, 0, false, null, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        WlanCloseHandle(_handle, IntPtr.Zero);
        _handle = IntPtr.Zero;
    }
}
