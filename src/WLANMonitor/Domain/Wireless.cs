namespace WLANMonitor.Domain;

/// <summary>Umrechnungen für Funkdaten (Kanäle, Standards, Verschlüsselung, Signalstärke) – ohne Zugriff auf Windows, daher testbar.</summary>
public static class Wireless
{
    /// <summary>Funkkanal aus der Mittenfrequenz; 0, wenn die Frequenz in keinem WLAN-Band liegt.</summary>
    /// <param name="frequencyKhz">Mittenfrequenz in kHz, wie Windows sie meldet (z. B. 2437000).</param>
    public static int Channel(long frequencyKhz)
    {
        var mhz = (int)(frequencyKhz / 1000);
        return mhz switch
        {
            2484 => 14,
            >= 2412 and <= 2472 => (mhz - 2407) / 5,
            >= 5160 and <= 5885 => (mhz - 5000) / 5,
            >= 5955 and <= 7115 => (mhz - 5950) / 5,
            _ => 0
        };
    }

    /// <summary>Frequenzband aus der Mittenfrequenz; leer, wenn sie in keinem WLAN-Band liegt.</summary>
    /// <param name="frequencyKhz">Mittenfrequenz in kHz.</param>
    public static string Band(long frequencyKhz) => (frequencyKhz / 1000) switch
    {
        >= 2400 and < 2500 => "2,4 GHz",
        >= 5000 and < 5925 => "5 GHz",
        >= 5925 and < 7200 => "6 GHz",
        _ => ""
    };

    /// <summary>Frequenzband, wenn nur die Kanalnummer bekannt ist (6-GHz-Kanäle lassen sich so nicht erkennen; sie gelten als 5 GHz).</summary>
    /// <param name="channel">Kanalnummer.</param>
    public static string BandOfChannel(int channel) => channel switch
    {
        >= 1 and <= 14 => "2,4 GHz",
        >= 32 => "5 GHz",
        _ => ""
    };

    /// <summary>WLAN-Standard aus dem PHY-Typ von Windows (DOT11_PHY_TYPE).</summary>
    /// <param name="phyType">PHY-Typ-Code.</param>
    public static string Standard(int phyType) => phyType switch
    {
        4 => "802.11a",
        5 => "802.11b",
        6 => "802.11g",
        7 => "802.11n (WLAN 4)",
        8 => "802.11ac (WLAN 5)",
        10 => "802.11ax (WLAN 6)",
        11 => "802.11be (WLAN 7)",
        _ => ""
    };

    /// <summary>Kurzname des Standards, z. B. „WLAN 6“; ersatzweise der lange Name.</summary>
    /// <param name="standard">Text aus <see cref="Standard"/>.</param>
    public static string StandardShort(string standard)
    {
        var open = standard.IndexOf('(');
        var close = standard.IndexOf(')');
        return open >= 0 && close > open ? standard[(open + 1)..close] : standard;
    }

    /// <summary>Verschlüsselung aus dem Authentifizierungs-Code von Windows (DOT11_AUTH_ALGORITHM).</summary>
    /// <param name="authAlgorithm">Code des Verfahrens.</param>
    /// <param name="securityEnabled">Ob das Netz überhaupt Sicherheit verlangt.</param>
    public static string Security(int authAlgorithm, bool securityEnabled)
    {
        if (!securityEnabled && authAlgorithm <= 1)
        {
            return "Offen";
        }
        return authAlgorithm switch
        {
            1 => "WEP",
            2 => "WEP (Shared Key)",
            3 => "WPA-Enterprise",
            4 => "WPA-Personal",
            6 => "WPA2-Enterprise",
            7 => "WPA2-Personal",
            8 or 11 => "WPA3-Enterprise",
            9 => "WPA3-Personal",
            10 => "Offen (OWE)",
            _ => ""
        };
    }

    /// <summary>
    /// Wandelt „dBm“ in eine Qualität von 0–100 % (−100 dBm oder schlechter = 0, −50 dBm oder besser = 100),
    /// wie sie auch Windows für die Balkenanzeige verwendet.
    /// </summary>
    /// <param name="dbm">Empfangsstärke in dBm.</param>
    public static int PercentFromDbm(int dbm) => Math.Clamp(2 * (dbm + 100), 0, 100);

    /// <summary>Hardware-Adresse als Text „AA:BB:CC:DD:EE:FF“.</summary>
    /// <param name="bytes">Die Adresse als Bytefolge (6 Bytes).</param>
    public static string Address(IEnumerable<byte> bytes) => string.Join(':', bytes.Select(b => b.ToString("X2")));
}
