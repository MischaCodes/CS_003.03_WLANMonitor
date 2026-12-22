namespace WLANMonitor.Domain;

/// <summary>
/// Ringspeicher mit den letzten Signalwerten (ein Wert je Sekunde). Dient dem kleinen Verlaufsdiagramm.
/// Ein Eintrag ohne Wert (null) bedeutet „in dieser Sekunde nicht verbunden“.
/// </summary>
public sealed class SignalHistory
{
    /// <summary>Wie viele Sekunden das Diagramm zeigt.</summary>
    public const int Capacity = 120;

    private readonly Queue<int?> _values = new();

    /// <summary>Hängt den neuesten Wert an; der älteste fällt heraus, sobald der Speicher voll ist.</summary>
    /// <param name="dbm">Signalstärke in dBm oder null.</param>
    public void Add(int? dbm)
    {
        _values.Enqueue(dbm);
        while (_values.Count > Capacity)
        {
            _values.Dequeue();
        }
    }

    /// <summary>Kopie der Werte, ältester zuerst.</summary>
    public IReadOnlyList<int?> Values => _values.ToArray();
}
