using WLANMonitor.Domain;

namespace WLANMonitor.Tests;

/// <summary>Tests des Signalverlaufs und der Ping-Zusammenfassung.</summary>
public class HistoryAndPingTests
{
    [Fact]
    public void History_KeepsOnlyCapacityValues_OldestFirst()
    {
        var history = new SignalHistory();
        for (var i = 0; i < SignalHistory.Capacity + 5; i++)
        {
            history.Add(-i);
        }
        var values = history.Values;
        Assert.Equal(SignalHistory.Capacity, values.Count);
        Assert.Equal(-5, values[0]);
        Assert.Equal(-(SignalHistory.Capacity + 4), values[^1]);
    }

    [Fact]
    public void History_KeepsGaps()
    {
        var history = new SignalHistory();
        history.Add(-50);
        history.Add(null);
        Assert.Equal(new int?[] { -50, null }, history.Values);
    }

    [Fact]
    public void Ping_Empty_HasNoSamples() => Assert.Equal(PingSummary.Empty, new PingStats().Summary());

    [Fact]
    public void Ping_SummarisesLastAverageAndLoss()
    {
        var stats = new PingStats();
        stats.Add(10);
        stats.Add(null);
        stats.Add(20);
        stats.Add(null);
        var summary = stats.Summary();
        Assert.Null(summary.Last);
        Assert.Equal(15, summary.Average);
        Assert.Equal(50, summary.LossPercent);
        Assert.Equal(4, summary.Samples);
    }

    [Fact]
    public void Ping_AllLost_HasNoAverage()
    {
        var stats = new PingStats();
        stats.Add(null);
        var summary = stats.Summary();
        Assert.Null(summary.Average);
        Assert.Equal(100, summary.LossPercent);
    }

    [Fact]
    public void Ping_WindowDropsOldResults()
    {
        var stats = new PingStats();
        stats.Add(null);
        for (var i = 0; i < PingStats.Window; i++)
        {
            stats.Add(5);
        }
        Assert.Equal(0, stats.Summary().LossPercent);
        Assert.Equal(PingStats.Window, stats.Summary().Samples);
    }

    [Fact]
    public void Ping_Clear_Resets()
    {
        var stats = new PingStats();
        stats.Add(5);
        stats.Clear();
        Assert.Equal(0, stats.Summary().Samples);
    }
}
