namespace KanbanE.BL.Transkripterfassung;

// Der geltende Wert je Board, Schlüssel ist die Board-Id.
public sealed class WirksameTranskriptwerte
{
    private readonly IReadOnlyDictionary<int, WirksamerTranskriptwert> _werte;

    public WirksameTranskriptwerte(IReadOnlyDictionary<int, WirksamerTranskriptwert> werte)
    {
        _werte = werte;
    }

    public int Anzahl => _werte.Count;

    public WirksamerTranskriptwert this[int boardId] => _werte[boardId];

    public override bool Equals(object? andere) =>
        andere is WirksameTranskriptwerte gleiche && _werte.Count == gleiche._werte.Count
        && _werte.All(paar => gleiche._werte.TryGetValue(paar.Key, out var wert) && wert == paar.Value);

    public override int GetHashCode() => _werte.Count;

    public override string ToString() => string.Join(", ", _werte.OrderBy(paar => paar.Key).Select(paar => $"{paar.Key}={paar.Value}"));
}
