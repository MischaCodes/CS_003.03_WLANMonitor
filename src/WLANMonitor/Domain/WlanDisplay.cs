namespace WLANMonitor.Domain;

/// <summary>Bewertungsstufe für Farben (grün, orange, rot) und Texte der Anzeige – ohne Oberfläche, daher testbar.</summary>
public static class WlanDisplay
{
    /// <summary>Bewertung eines Werts für die Einfärbung.</summary>
    public enum Level { Unknown, Good, Warn, Bad }

    /// <summary>Bewertung der Empfangsstärke: ab −67 dBm gut (Video und Anrufe laufen sicher), ab −75 dBm grenzwertig, darunter schwach.</summary>
    /// <param name="dbm">Empfangsstärke in dBm; null = unbekannt.</param>
    public static Level SignalLevel(int? dbm) => dbm switch
    {
        null => Level.Unknown,
        >= -67 => Level.Good,
        >= -75 => Level.Warn,
        _ => Level.Bad
    };

    /// <summary>Bewertung einer Ping-Zeit: unter 30 ms gut, unter 100 ms spürbar, sonst schlecht; keine Antwort ist schlecht.</summary>
    /// <param name="summary">Zusammenfassung der Pings.</param>
    public static Level PingLevel(PingSummary summary)
    {
        if (summary.Samples == 0)
        {
            return Level.Unknown;
        }
        if (summary.Last is not { } ms || summary.LossPercent >= 20)
        {
            return Level.Bad;
        }
        return ms switch { < 30 => summary.LossPercent > 0 ? Level.Warn : Level.Good, < 100 => Level.Warn, _ => Level.Bad };
    }

    /// <summary>Kurzes Urteil für die Marke oben rechts, z. B. „SEHR GUT“ oder „GETRENNT“.</summary>
    /// <param name="link">Aktuelle Verbindung.</param>
    /// <param name="radioOn">Zustand des WLAN-Schalters; falsch zeigt „AUS“.</param>
    public static string Verdict(WlanLink link, bool? radioOn = null)
    {
        if (radioOn == false)
        {
            return "AUS";
        }
        if (!link.Present)
        {
            return "KEIN WLAN";
        }
        if (!link.Connected)
        {
            return "GETRENNT";
        }
        return link.SignalDbm switch
        {
            null => "VERBUNDEN",
            >= -50 => "AUSGEZEICHNET",
            >= -60 => "SEHR GUT",
            >= -70 => "GUT",
            >= -80 => "SCHWACH",
            _ => "SEHR SCHWACH"
        };
    }

    /// <summary>Netzwerkname für die große Zeile; Hinweis, wenn nicht verbunden; „(verstecktes Netz)“, wenn der Name leer ist.</summary>
    /// <param name="link">Aktuelle Verbindung.</param>
    /// <param name="radioOn">Zustand des WLAN-Schalters; falsch zeigt „WLAN ist aus“.</param>
    public static string Title(WlanLink link, bool? radioOn = null) =>
        radioOn == false ? "WLAN ist aus"
        : !link.Present ? "Kein WLAN-Adapter"
        : !link.Connected ? "Nicht verbunden"
        : link.Ssid.Length > 0 ? link.Ssid : "(verstecktes Netz)";

    /// <summary>Empfangsstärke als Text, z. B. „−52 dBm“; „–“, wenn unbekannt.</summary>
    /// <param name="dbm">Empfangsstärke in dBm.</param>
    public static string Signal(int? dbm) => dbm is { } value ? $"{value} dBm".Replace('-', '−') : "–";

    /// <summary>Kanalnummer als Text; „–“, wenn unbekannt.</summary>
    /// <param name="channel">Kanal.</param>
    public static string Channel(int channel) => channel > 0 ? channel.ToString() : "–";

    /// <summary>Tempo einer Richtung der Funkstrecke als Zahl in Mbit/s; „–“, wenn nicht verbunden oder unbekannt.</summary>
    /// <param name="link">Aktuelle Verbindung.</param>
    /// <param name="mbps">Empfangs- oder Sendetempo der Verbindung.</param>
    public static string Speed(WlanLink link, int mbps) => link.Connected && mbps > 0 ? mbps.ToString() : "–";

    /// <summary>Zeile zu Standard und Verschlüsselung, z. B. „WLAN 6 · WPA3-Personal“; leer, wenn beides unbekannt ist.</summary>
    /// <param name="link">Aktuelle Verbindung.</param>
    public static string Details(WlanLink link)
    {
        if (!link.Connected)
        {
            return "";
        }
        return string.Join(" · ", new[] { Wireless.StandardShort(link.Standard), link.Security }.Where(t => t.Length > 0));
    }

    /// <summary>Ping-Zeit für die Karte, z. B. „12“; „–“, wenn noch keine Antwort vorliegt, „×“ bei Ausfall.</summary>
    /// <param name="summary">Zusammenfassung der Pings.</param>
    public static string PingValue(PingSummary summary) =>
        summary.Samples == 0 ? "–" : summary.Last is { } ms ? ms.ToString() : "×";

    /// <summary>Zusatz zur Ping-Karte: Verlust in Prozent, wenn Pings verloren gingen; sonst leer.</summary>
    /// <param name="summary">Zusammenfassung der Pings.</param>
    public static string PingLoss(PingSummary summary) => summary.LossPercent > 0 ? $"{summary.LossPercent} % Verlust" : "";
}

/// <summary>Vergleicht zwei Verbindungsstände und beschreibt Änderungen für das Ereignisprotokoll.</summary>
public static class LinkChanges
{
    /// <summary>
    /// Liefert einen Satz, wenn sich die Verbindung geändert hat (Verbunden, Getrennt, Netzwechsel oder Wechsel des
    /// Zugangspunkts im selben Netz = Roaming, auch Kanal/Band); sonst null.
    /// </summary>
    /// <param name="before">Stand vorher.</param>
    /// <param name="after">Stand jetzt.</param>
    public static string? Describe(WlanLink before, WlanLink after)
    {
        if (!before.Connected && after.Connected)
        {
            return $"Verbunden mit „{after.Ssid}“ ({Where(after)})";
        }
        if (before.Connected && !after.Connected)
        {
            return $"Getrennt von „{before.Ssid}“";
        }
        if (before.Connected && after.Connected)
        {
            if (before.Ssid != after.Ssid)
            {
                return $"Netzwechsel: „{before.Ssid}“ → „{after.Ssid}“ ({Where(after)})";
            }
            if (before.Bssid != after.Bssid)
            {
                return $"Zugangspunkt gewechselt (Roaming) in „{after.Ssid}“: {Where(before)} → {Where(after)}";
            }
        }
        return null;
    }

    /// <summary>Wo die Verbindung liegt: Band, Kanal und Zugangspunkt.</summary>
    private static string Where(WlanLink link) =>
        string.Join(", ", new[] { link.Band, link.Channel > 0 ? $"Kanal {link.Channel}" : "", link.Bssid }.Where(t => t.Length > 0));
}
