namespace KanbanE.BL.Anwendungsregister;

public sealed class Anwendungsauskunft(AnwendungRepository repository)
{
    public async Task<Anwendungsliste> LiesAsync(CancellationToken ct = default)
    {
        var anwendungen = await repository.LiesAsync(ct);
        return new Anwendungsliste(anwendungen);
    }

    // Die eine Lesestelle „welche Id hat dieses Kürzel“ (A00089); null, wenn das Kürzel nicht registriert ist.
    public Task<int?> IdFuerKuerzelAsync(string kuerzel, CancellationToken ct = default) => repository.IdFuerKuerzelAsync(kuerzel, ct);

    public async Task<bool> KenntAsync(string kuerzel, CancellationToken ct = default)
    {
        var anwendungen = await repository.LiesAsync(ct);
        return anwendungen.Any(anwendung => string.Equals(anwendung.Kuerzel, kuerzel, StringComparison.Ordinal));
    }
}
