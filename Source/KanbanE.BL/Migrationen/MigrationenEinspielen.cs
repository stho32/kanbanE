using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Start;

namespace KanbanE.BL.Migrationen;

public sealed class MigrationenEinspielen
{
    private readonly Journal _journal = new();
    private readonly MigrationEinspielen _einspielen = new();
    private readonly Datenbankeinstellung _einstellung = new();
    private readonly Func<Migrationen> _liesMigrationen;

    public MigrationenEinspielen() : this(() => new MigrationenAusRessourcen().Lesen())
    {
    }

    public MigrationenEinspielen(Migrationen migrationen) : this(() => migrationen)
    {
    }

    private MigrationenEinspielen(Func<Migrationen> liesMigrationen)
    {
        _liesMigrationen = liesMigrationen;
    }

    public async Task<Einspielbericht> EinspielenAsync(string verbindungszeichenfolge, DateTimeOffset zeitpunkt, CancellationToken ct = default)
    {
        await using var verbindung = await new SqlZugriff().OeffneZumStartAsync(verbindungszeichenfolge, ct);
        var alle = _liesMigrationen();
        var einstellungGesetzt = await _einstellung.StelleSicherAsync(verbindung, ct);
        var journal = await LiesJournalAsync(verbindung, ct);
        var ausstehende = AusstehendeMigrationenBestimmen.Bestimme(alle, journal);
        MigrationenVorpruefen.Pruefe(alle, journal, ausstehende);

        foreach (var migration in ausstehende)
        {
            await _einspielen.EinspielenAsync(verbindung, migration, zeitpunkt, ct);
        }

        return new Einspielbericht(ausstehende.Anzahl, einstellungGesetzt);
    }

    private async Task<Journalzeilen> LiesJournalAsync(SqlVerbindung verbindung, CancellationToken ct)
    {
        try
        {
            return await _journal.LiesAsync(verbindung, ct);
        }
        catch (Exception fehler) when (fehler is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            var grund = verbindung.Fehlergrund(fehler);
            throw new StartVerweigertException(Startcode.Migration, $"Migrationsjournal dbo.Schemamigration nicht lesbar: {grund}", fehler);
        }
    }
}
