namespace WLANMonitor.Domain;

/// <summary>Aktuelle Funkverbindung des WLAN-Adapters.</summary>
/// <param name="Present">Ein WLAN-Adapter ist vorhanden.</param>
/// <param name="Connected">Der Adapter ist mit einem Netz verbunden.</param>
/// <param name="Adapter">Name des Adapters laut Windows.</param>
/// <param name="InterfaceId">Kennung des Adapters (für die Suche nach dem Router).</param>
/// <param name="Ssid">Netzwerkname; leer, wenn nicht verbunden.</param>
/// <param name="Bssid">Hardware-Adresse des Zugangspunkts („AA:BB:CC:DD:EE:FF“); leer, wenn nicht verbunden.</param>
/// <param name="SignalDbm">Empfangsstärke in dBm (näher an 0 = stärker); null, wenn unbekannt.</param>
/// <param name="SignalPercent">Signalqualität laut Windows, 0–100.</param>
/// <param name="Band">„2,4 GHz“, „5 GHz“, „6 GHz“ oder leer.</param>
/// <param name="Channel">Funkkanal; 0, wenn unbekannt.</param>
/// <param name="Standard">WLAN-Standard, z. B. „802.11ax (WLAN 6)“.</param>
/// <param name="Security">Verschlüsselung, z. B. „WPA3-Personal“.</param>
/// <param name="RxMbps">Empfangstempo der Funkstrecke in Mbit/s.</param>
/// <param name="TxMbps">Sendetempo der Funkstrecke in Mbit/s.</param>
public sealed record WlanLink(
    bool Present, bool Connected, string Adapter = "", Guid InterfaceId = default, string Ssid = "", string Bssid = "",
    int? SignalDbm = null, int SignalPercent = 0, string Band = "", int Channel = 0, string Standard = "", string Security = "",
    int RxMbps = 0, int TxMbps = 0)
{
    /// <summary>Kein WLAN-Adapter (oder kein WLAN-Dienst) vorhanden.</summary>
    public static WlanLink None { get; } = new(false, false);
}

/// <summary>Zusammenfassung der letzten Pings an ein Ziel.</summary>
/// <param name="Last">Antwortzeit des letzten Pings in Millisekunden; null, wenn er unbeantwortet blieb oder noch keiner lief.</param>
/// <param name="Average">Mittlere Antwortzeit der beantworteten Pings im Fenster; null, wenn keine beantwortet wurde.</param>
/// <param name="LossPercent">Anteil unbeantworteter Pings im Fenster in Prozent.</param>
/// <param name="Samples">Anzahl der Pings im Fenster.</param>
public sealed record PingSummary(int? Last, int? Average, int LossPercent, int Samples)
{
    /// <summary>Noch kein Ping gesendet.</summary>
    public static PingSummary Empty { get; } = new(null, null, 0, 0);
}

/// <summary>Alles, was das Fenster anzeigt: die Verbindung, der Signalverlauf und die Ping-Ergebnisse.</summary>
/// <param name="Link">Aktuelle Funkverbindung.</param>
/// <param name="Signal">Signalverlauf in dBm, ältester Wert zuerst; null = in dieser Sekunde nicht verbunden.</param>
/// <param name="Router">Pings an den Router (Standardgateway).</param>
/// <param name="Internet">Pings ins Internet.</param>
/// <param name="RadioOn">Zustand des WLAN-Schalters: wahr = ein, falsch = aus, null = unbekannt oder kein Funkmodul.</param>
public sealed record WlanState(WlanLink Link, IReadOnlyList<int?> Signal, PingSummary Router, PingSummary Internet, bool? RadioOn = null);
