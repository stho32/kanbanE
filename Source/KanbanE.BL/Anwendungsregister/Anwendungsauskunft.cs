namespace KanbanE.BL.Anwendungsregister;

public sealed class Anwendungsauskunft(AnwendungRepository repository)
{
    public async Task<Anwendungsliste> LiesAsync(CancellationToken ct = default)
    {
        var anwendungen = await repository.LiesAsync(ct);
        return new Anwendungsliste(anwendungen);
    }

    public async Task<bool> KenntAsync(string kuerzel, CancellationToken ct = default)
    {
        var anwendungen = await repository.LiesAsync(ct);
        return anwendungen.Any(anwendung => string.Equals(anwendung.Kuerzel, kuerzel, StringComparison.Ordinal));
    }
}
