namespace WLANMonitor.Domain;

/// <summary>Ein per Funk gehörter Zugangspunkt.</summary>
/// <param name="Ssid">Netzwerkname; leer bei versteckten Netzen.</param>
/// <param name="Bssid">Hardware-Adresse des Zugangspunkts.</param>
/// <param name="Channel">Funkkanal.</param>
/// <param name="Band">„2,4 GHz“, „5 GHz“, „6 GHz“ oder leer.</param>
/// <param name="SignalDbm">Empfangsstärke in dBm.</param>
/// <param name="Security">Verschlüsselung, z. B. „WPA2-Personal“; leer, wenn unbekannt.</param>
public sealed record WifiNetwork(string Ssid, string Bssid, int Channel, string Band, int SignalDbm, string Security);

/// <summary>Eine Zeile der Liste „Umliegende Netze“: ein Netzwerkname, zusammengefasst über alle seine Zugangspunkte.</summary>
/// <param name="Ssid">Anzeigename („(verstecktes Netz)“ bei leerem Namen).</param>
/// <param name="SignalDbm">Stärkster Empfang unter den Zugangspunkten.</param>
/// <param name="Detail">Zweite Zeile: Band, Kanal, Verschlüsselung und ggf. Anzahl der Zugangspunkte.</param>
/// <param name="IsConnected">Mit diesem Netz ist der PC gerade verbunden.</param>
public sealed record NetworkRow(string Ssid, int SignalDbm, string Detail, bool IsConnected);

/// <summary>Fasst die gehörten Zugangspunkte zu einer übersichtlichen Liste zusammen – ohne Windows-Zugriff, daher testbar.</summary>
public static class NearbyNetworks
{
    /// <summary>
    /// Gruppiert nach Netzwerkname (Repeater und Mesh-Knoten erscheinen so nur einmal), zeigt je Netz den stärksten Zugangspunkt
    /// und sortiert nach Empfang (das verbundene Netz zuerst).
    /// </summary>
    /// <param name="networks">Alle gehörten Zugangspunkte.</param>
    /// <param name="connectedBssid">Adresse des Zugangspunkts, mit dem der PC verbunden ist; leer, wenn nicht verbunden.</param>
    public static IReadOnlyList<NetworkRow> Group(IEnumerable<WifiNetwork> networks, string connectedBssid)
    {
        return networks
            .GroupBy(n => n.Ssid)
            .Select(g =>
            {
                var best = g.OrderByDescending(n => n.SignalDbm).First();
                var connected = connectedBssid.Length > 0 && g.Any(n => n.Bssid == connectedBssid);
                var shown = connected ? g.First(n => n.Bssid == connectedBssid) : best;
                var parts = new List<string>();
                if (shown.Band.Length > 0) parts.Add(shown.Band);
                if (shown.Channel > 0) parts.Add($"Kanal {shown.Channel}");
                if (shown.Security.Length > 0) parts.Add(shown.Security);
                if (g.Count() > 1) parts.Add($"{g.Count()} Zugangspunkte");
                return new NetworkRow(shown.Ssid.Length > 0 ? shown.Ssid : "(verstecktes Netz)", best.SignalDbm,
                    string.Join(" · ", parts), connected);
            })
            .OrderByDescending(r => r.IsConnected)
            .ThenByDescending(r => r.SignalDbm)
            .ToList();
    }
}
