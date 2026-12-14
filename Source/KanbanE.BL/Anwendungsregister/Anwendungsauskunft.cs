namespace KanbanE.BL.Anwendungsregister;

public sealed class Anwendungsauskunft(AnwendungRepository repository)
{
    public async Task<Anwendungsliste> LiesAsync(CancellationToken ct = default)
    {
        var anwendungen = await repository.LiesAsync(ct);
        return new Anwendungsliste(anwendungen);
    }

    // Die Anwendungen mit ihren Zuordnungen und der Klon-Adresse in einer Abfrage (R00057 K2).
    public async Task<IReadOnlyList<Anwendungsansicht>> LiesAnsichtenAsync(CancellationToken ct = default) =>
        await repository.LiesAnsichtenAsync(ct);

    // Eine Anwendung mit Klon-Adresse; ein Kürzel ohne Form ist 400, ein nicht registriertes (auch ein abgelöstes) 404.
    public async Task<Anwendungsansichtsergebnis> LiesAnsichtAsync(string kuerzel, CancellationToken ct = default)
    {
        var formfehler = Anwendungskuerzel.Pruefe(kuerzel);
        if (formfehler is not null)
        {
            return new(null, formfehler);
        }

        var ansicht = await repository.LiesAnsichtAsync(kuerzel, ct);
        if (ansicht is null)
        {
            return new(null, "anwendung.unbekannt");
        }

        return new(ansicht, null);
    }

    // Die eine Lesestelle „welche Id hat dieses Kürzel“ (A00089); null, wenn das Kürzel nicht registriert ist.
    public Task<int?> IdFuerKuerzelAsync(string kuerzel, CancellationToken ct = default) => repository.IdFuerKuerzelAsync(kuerzel, ct);

    // Die Ids einer Menge heutiger Kürzel in einer Abfrage (I0122); ein unbekanntes oder abgelöstes Kürzel fehlt im Ergebnis, nie umgeleitet.
    public Task<IReadOnlyDictionary<string, int>> IdsFuerKuerzelAsync(IReadOnlyCollection<string> kuerzel, CancellationToken ct = default) =>
        repository.IdsFuerKuerzelAsync(kuerzel, ct);

    public async Task<bool> KenntAsync(string kuerzel, CancellationToken ct = default)
    {
        var anwendungen = await repository.LiesAsync(ct);
        return anwendungen.Any(anwendung => string.Equals(anwendung.Kuerzel, kuerzel, StringComparison.Ordinal));
    }
}
