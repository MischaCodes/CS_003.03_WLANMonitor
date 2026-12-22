using WLANMonitor.Domain;

namespace WLANMonitor.Tests;

/// <summary>Tests der Umrechnungen für Funkdaten.</summary>
public class WirelessTests
{
    [Theory]
    [InlineData(2412000, 1)]
    [InlineData(2437000, 6)]
    [InlineData(2472000, 13)]
    [InlineData(2484000, 14)]
    [InlineData(5180000, 36)]
    [InlineData(5580000, 116)]
    [InlineData(5955000, 1)]
    [InlineData(1000000, 0)]
    public void Channel_FromFrequency(long khz, int expected) => Assert.Equal(expected, Wireless.Channel(khz));

    [Theory]
    [InlineData(2437000, "2,4 GHz")]
    [InlineData(5580000, "5 GHz")]
    [InlineData(6115000, "6 GHz")]
    [InlineData(900000, "")]
    public void Band_FromFrequency(long khz, string expected) => Assert.Equal(expected, Wireless.Band(khz));

    [Theory]
    [InlineData(6, "2,4 GHz")]
    [InlineData(116, "5 GHz")]
    [InlineData(0, "")]
    public void BandOfChannel(int channel, string expected) => Assert.Equal(expected, Wireless.BandOfChannel(channel));

    [Theory]
    [InlineData(10, "802.11ax (WLAN 6)", "WLAN 6")]
    [InlineData(4, "802.11a", "802.11a")]
    [InlineData(99, "", "")]
    public void Standard_AndShortName(int phy, string longName, string shortName)
    {
        Assert.Equal(longName, Wireless.Standard(phy));
        Assert.Equal(shortName, Wireless.StandardShort(Wireless.Standard(phy)));
    }

    [Theory]
    [InlineData(7, true, "WPA2-Personal")]
    [InlineData(9, true, "WPA3-Personal")]
    [InlineData(1, false, "Offen")]
    [InlineData(0, false, "Offen")]
    [InlineData(1, true, "WEP")]
    [InlineData(42, true, "")]
    public void Security_Names(int auth, bool enabled, string expected) => Assert.Equal(expected, Wireless.Security(auth, enabled));

    [Theory]
    [InlineData(-40, 100)]
    [InlineData(-50, 100)]
    [InlineData(-75, 50)]
    [InlineData(-100, 0)]
    [InlineData(-120, 0)]
    public void PercentFromDbm_IsClamped(int dbm, int expected) => Assert.Equal(expected, Wireless.PercentFromDbm(dbm));

    [Fact]
    public void Address_IsFormatted() => Assert.Equal("0A:BC:00:FF:10:20", Wireless.Address(new byte[] { 0x0A, 0xBC, 0, 0xFF, 0x10, 0x20 }));
}
