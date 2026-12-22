using WLANMonitor.Domain;

namespace WLANMonitor.Tests;

/// <summary>Tests der Zusammenfassung der umliegenden Netze.</summary>
public class NearbyNetworksTests
{
    private static WifiNetwork Ap(string ssid, string bssid, int dbm, int channel = 36, string band = "5 GHz", string sec = "WPA2-Personal") =>
        new(ssid, bssid, channel, band, dbm, sec);

    [Fact]
    public void Group_MergesAccessPointsOfOneNetwork_AndCountsThem()
    {
        var rows = NearbyNetworks.Group(new[] { Ap("A", "1", -70), Ap("A", "2", -50, 6, "2,4 GHz") }, "");
        var row = Assert.Single(rows);
        Assert.Equal(-50, row.SignalDbm);
        Assert.Contains("2 Zugangspunkte", row.Detail);
        Assert.Contains("Kanal 6", row.Detail);
    }

    [Fact]
    public void Group_SortsByStrength_ConnectedFirst()
    {
        var rows = NearbyNetworks.Group(new[] { Ap("Strong", "1", -40), Ap("Mine", "2", -72), Ap("Weak", "3", -85) }, "2");
        Assert.Equal(new[] { "Mine", "Strong", "Weak" }, rows.Select(r => r.Ssid));
        Assert.True(rows[0].IsConnected);
        Assert.False(rows[1].IsConnected);
    }

    [Fact]
    public void Group_ConnectedNetwork_ShowsTheConnectedAccessPointDetails()
    {
        var rows = NearbyNetworks.Group(new[] { Ap("A", "1", -40, 1, "2,4 GHz"), Ap("A", "2", -60, 116) }, "2");
        Assert.Contains("Kanal 116", rows[0].Detail);
        Assert.Equal(-40, rows[0].SignalDbm);
    }

    [Fact]
    public void Group_HiddenNetwork_GetsPlaceholderName()
    {
        Assert.Equal("(verstecktes Netz)", NearbyNetworks.Group(new[] { Ap("", "1", -60) }, "")[0].Ssid);
    }

    [Fact]
    public void Group_Empty_GivesNoRows() => Assert.Empty(NearbyNetworks.Group(Array.Empty<WifiNetwork>(), ""));
}
