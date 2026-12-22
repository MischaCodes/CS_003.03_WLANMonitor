using WLANMonitor.Domain;

namespace WLANMonitor.Tests;

/// <summary>Tests der Bewertungen, Texte und der Ereignisbeschreibung.</summary>
public class DisplayTests
{
    private static WlanLink Linked(string ssid = "Heim", string bssid = "AA:00:00:00:00:01", int? dbm = -55, int channel = 36, string band = "5 GHz") =>
        new(true, true, "Adapter", Guid.Empty, ssid, bssid, dbm, 90, band, channel, "802.11ax (WLAN 6)", "WPA3-Personal", 866, 866);

    [Theory]
    [InlineData(null, WlanDisplay.Level.Unknown)]
    [InlineData(-50, WlanDisplay.Level.Good)]
    [InlineData(-67, WlanDisplay.Level.Good)]
    [InlineData(-68, WlanDisplay.Level.Warn)]
    [InlineData(-75, WlanDisplay.Level.Warn)]
    [InlineData(-76, WlanDisplay.Level.Bad)]
    public void SignalLevel_Thresholds(int? dbm, WlanDisplay.Level expected) => Assert.Equal(expected, WlanDisplay.SignalLevel(dbm));

    [Fact]
    public void PingLevel_Cases()
    {
        Assert.Equal(WlanDisplay.Level.Unknown, WlanDisplay.PingLevel(PingSummary.Empty));
        Assert.Equal(WlanDisplay.Level.Good, WlanDisplay.PingLevel(new PingSummary(5, 5, 0, 10)));
        Assert.Equal(WlanDisplay.Level.Warn, WlanDisplay.PingLevel(new PingSummary(5, 5, 10, 10)));
        Assert.Equal(WlanDisplay.Level.Warn, WlanDisplay.PingLevel(new PingSummary(60, 60, 0, 10)));
        Assert.Equal(WlanDisplay.Level.Bad, WlanDisplay.PingLevel(new PingSummary(150, 60, 0, 10)));
        Assert.Equal(WlanDisplay.Level.Bad, WlanDisplay.PingLevel(new PingSummary(null, 60, 10, 10)));
        Assert.Equal(WlanDisplay.Level.Bad, WlanDisplay.PingLevel(new PingSummary(5, 5, 30, 10)));
    }

    [Fact]
    public void Verdict_Texts()
    {
        Assert.Equal("KEIN WLAN", WlanDisplay.Verdict(WlanLink.None));
        Assert.Equal("GETRENNT", WlanDisplay.Verdict(new WlanLink(true, false)));
        Assert.Equal("VERBUNDEN", WlanDisplay.Verdict(Linked(dbm: null)));
        Assert.Equal("AUSGEZEICHNET", WlanDisplay.Verdict(Linked(dbm: -45)));
        Assert.Equal("SEHR GUT", WlanDisplay.Verdict(Linked(dbm: -55)));
        Assert.Equal("GUT", WlanDisplay.Verdict(Linked(dbm: -65)));
        Assert.Equal("SCHWACH", WlanDisplay.Verdict(Linked(dbm: -75)));
        Assert.Equal("SEHR SCHWACH", WlanDisplay.Verdict(Linked(dbm: -85)));
    }

    [Fact]
    public void RadioOff_ShowsOff()
    {
        Assert.Equal("AUS", WlanDisplay.Verdict(new WlanLink(true, false), false));
        Assert.Equal("GETRENNT", WlanDisplay.Verdict(new WlanLink(true, false), true));
        Assert.Equal("WLAN ist aus", WlanDisplay.Title(new WlanLink(true, false), false));
        Assert.Equal("Nicht verbunden", WlanDisplay.Title(new WlanLink(true, false), true));
    }

    [Fact]
    public void Title_Cases()
    {
        Assert.Equal("Kein WLAN-Adapter", WlanDisplay.Title(WlanLink.None));
        Assert.Equal("Nicht verbunden", WlanDisplay.Title(new WlanLink(true, false)));
        Assert.Equal("(verstecktes Netz)", WlanDisplay.Title(Linked(ssid: "")));
        Assert.Equal("Heim", WlanDisplay.Title(Linked()));
    }

    [Fact]
    public void Texts_Formatting()
    {
        Assert.Equal("−52 dBm", WlanDisplay.Signal(-52));
        Assert.Equal("–", WlanDisplay.Signal(null));
        Assert.Equal("–", WlanDisplay.Channel(0));
        var link = Linked() with { RxMbps = 721, TxMbps = 576 };
        Assert.Equal("721", WlanDisplay.Speed(link, link.RxMbps));
        Assert.Equal("576", WlanDisplay.Speed(link, link.TxMbps));
        Assert.Equal("–", WlanDisplay.Speed(link, 0));
        Assert.Equal("–", WlanDisplay.Speed(new WlanLink(true, false), 100));
        Assert.Equal("WLAN 6 · WPA3-Personal", WlanDisplay.Details(Linked()));
        Assert.Equal("", WlanDisplay.Details(new WlanLink(true, false)));
        Assert.Equal("–", WlanDisplay.PingValue(PingSummary.Empty));
        Assert.Equal("×", WlanDisplay.PingValue(new PingSummary(null, 5, 50, 2)));
        Assert.Equal("12", WlanDisplay.PingValue(new PingSummary(12, 12, 0, 2)));
        Assert.Equal("", WlanDisplay.PingLoss(new PingSummary(12, 12, 0, 2)));
        Assert.Equal("3 % Verlust", WlanDisplay.PingLoss(new PingSummary(12, 12, 3, 30)));
    }

    [Fact]
    public void LinkChanges_Cases()
    {
        var off = new WlanLink(true, false);
        Assert.Null(LinkChanges.Describe(Linked(), Linked()));
        Assert.Null(LinkChanges.Describe(off, off));
        Assert.Contains("Verbunden mit „Heim“", LinkChanges.Describe(off, Linked()));
        Assert.Contains("Getrennt von „Heim“", LinkChanges.Describe(Linked(), off));
        Assert.Contains("Netzwechsel", LinkChanges.Describe(Linked(), Linked(ssid: "Gast")));
        var roam = LinkChanges.Describe(Linked(), Linked(bssid: "AA:00:00:00:00:02", channel: 6, band: "2,4 GHz"));
        Assert.Contains("Roaming", roam);
        Assert.Contains("Kanal 6", roam);
    }
}
