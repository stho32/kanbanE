namespace KanbanE.BL.Klassenvorgabe;

public sealed class KlassenAuskunft(KlassenRepository repository)
{
    public async Task<Klassenliste> LiesVorgabeAsync(CancellationToken ct = default)
    {
        var klassen = await repository.LiesAsync(ct);
        return new Klassenliste(klassen);
    }

    public Task<Klassenliste> WirksamFuerBoardAsync(int boardId, CancellationToken ct = default) =>
        LiesVorgabeAsync(ct);
}
