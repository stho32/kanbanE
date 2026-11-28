using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Migrationen;

public sealed class MigrationenEinspielen
{
    private readonly MigrationenAusRessourcen _ressourcen = new();
    private readonly Journal _journal = new();
    private readonly MigrationEinspielen _einspielen = new();

    public async Task<Einspielbericht> EinspielenAsync(string verbindungszeichenfolge, DateTimeOffset zeitpunkt, CancellationToken ct = default)
    {
        return await new SqlZugriff().MitVerbindungAsync(verbindungszeichenfolge, async verbindung =>
        {
            var alle = _ressourcen.Lesen();
            var journal = await _journal.LiesAsync(verbindung, ct);
            var ausstehende = AusstehendeMigrationenBestimmen.Bestimme(alle, journal);

            foreach (var migration in ausstehende)
            {
                await _einspielen.EinspielenAsync(verbindung, migration, zeitpunkt, ct);
            }

            return new Einspielbericht(ausstehende.Anzahl);
        }, ct);
    }
}
