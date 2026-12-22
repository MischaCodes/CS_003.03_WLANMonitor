namespace WLANMonitor.Domain;

/// <summary>Merkt sich die letzten Pings an ein Ziel und fasst sie zusammen (letzte Zeit, Mittelwert, Verlust).</summary>
public sealed class PingStats
{
    /// <summary>Wie viele Pings in die Zusammenfassung eingehen.</summary>
    public const int Window = 30;

    /// <summary>Antwortzeiten in Millisekunden; null = unbeantwortet.</summary>
    private readonly Queue<int?> _results = new();

    /// <summary>Trägt das Ergebnis eines Pings ein.</summary>
    /// <param name="milliseconds">Antwortzeit in Millisekunden; null, wenn keine Antwort kam.</param>
    public void Add(int? milliseconds)
    {
        _results.Enqueue(milliseconds);
        while (_results.Count > Window)
        {
            _results.Dequeue();
        }
    }

    /// <summary>Verwirft alle Ergebnisse (z. B. nach einem Wechsel des Netzes).</summary>
    public void Clear() => _results.Clear();

    /// <summary>Die Zusammenfassung der gespeicherten Pings.</summary>
    public PingSummary Summary()
    {
        if (_results.Count == 0)
        {
            return PingSummary.Empty;
        }
        var answered = _results.Where(r => r.HasValue).Select(r => r!.Value).ToArray();
        var lost = _results.Count - answered.Length;
        return new PingSummary(
            _results.Last(),
            answered.Length > 0 ? (int)Math.Round(answered.Average()) : null,
            (int)Math.Round(100.0 * lost / _results.Count),
            _results.Count);
    }
}
