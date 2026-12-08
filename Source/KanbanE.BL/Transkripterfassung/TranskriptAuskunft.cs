namespace KanbanE.BL.Transkripterfassung;

// Die eine Auskunft, welcher Wert für ein Board gilt: I0082 (Board-Wert setzen) und I0125 (Ablegen prüfen) fragen hier, nie die Tabellen.
public sealed class TranskriptAuskunft
{
    private readonly TranskripterfassungRepository _repository;

    public TranskriptAuskunft(string verbindung) : this(new TranskripterfassungRepository(verbindung)) { }

    internal TranskriptAuskunft(TranskripterfassungRepository repository)
    {
        _repository = repository;
    }

    public async Task<WirksameTranskriptwerte> WirksamFuerBoardsAsync(IReadOnlyCollection<int> boardIds, CancellationToken ct = default)
    {
        if (boardIds.Count == 0)
        {
            return new WirksameTranskriptwerte(new Dictionary<int, WirksamerTranskriptwert>());
        }

        var vorgabe = await _repository.LiesVorgabeAsync(ct);
        var boardwerte = await _repository.LiesBoardwerteAsync(boardIds, ct);
        var werte = new Dictionary<int, WirksamerTranskriptwert>();
        foreach (var boardId in boardIds)
        {
            bool? eigener = null;
            if (boardwerte.TryGetValue(boardId, out var wert))
            {
                eigener = wert;
            }

            werte[boardId] = Transkriptregel.Wirksam(vorgabe.Erfassen, eigener);
        }

        return new WirksameTranskriptwerte(werte);
    }
}
