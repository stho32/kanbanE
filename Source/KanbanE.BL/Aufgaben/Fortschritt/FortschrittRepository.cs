using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Aufgaben.Fortschritt;

internal sealed class FortschrittRepository
{
    private const string SperreStand = """
        SELECT f.Prozent, f.Kurzstatus, f.GesetztAm, p.Kuerzel, p.Name,
               CASE
                   WHEN eigentuemer.Id = p.Id
                   THEN NULL
                   ELSE eigentuemer.Kuerzel
               END,
               CASE
                   WHEN eigentuemer.Id = p.Id
                   THEN NULL
                   ELSE eigentuemer.Name
               END
          FROM dbo.AufgabeFortschritt f WITH (UPDLOCK, HOLDLOCK, FORCESEEK)
          JOIN dbo.Person             p           ON p.Id = f.GesetztVonPersonId
          JOIN dbo.Benutzer           b           ON b.Id = f.GesetztVonBenutzerId
          JOIN dbo.Person             eigentuemer ON eigentuemer.Id = b.PersonId
         WHERE f.AufgabeId = @AufgabeId;
        """;

    private const string FuegeEin = """
        INSERT INTO dbo.AufgabeFortschritt (AufgabeId, Prozent, Kurzstatus, GesetztAm, GesetztVonBenutzerId, GesetztVonPersonId)
             VALUES (@AufgabeId, @Prozent, @Kurzstatus, @GesetztAm, @BenutzerId, @PersonId);
        """;

    private const string Ersetze = """
        UPDATE dbo.AufgabeFortschritt
           SET Prozent = @Prozent,
               Kurzstatus = @Kurzstatus,
               GesetztAm = @GesetztAm,
               GesetztVonBenutzerId = @BenutzerId,
               GesetztVonPersonId = @PersonId
         WHERE AufgabeId = @AufgabeId;
        """;

    private const string Entferne = """
        DELETE
          FROM dbo.AufgabeFortschritt
         WHERE AufgabeId = @AufgabeId;
        """;

    public async Task<Fortschrittsbild?> SperreStandAsync(SqlTransaktion tx, Guid aufgabeId, CancellationToken ct)
    {
        var staende = await tx.LiesAsync(SperreStand, [new("@AufgabeId", aufgabeId)], leser => Fortschrittsbildzeile.Lies(leser, 0), ct);
        return staende.SingleOrDefault();
    }

    public Task SchreibeAsync(SqlTransaktion tx, Guid aufgabeId, Fortschrittsanfrage anfrage, DateTimeOffset jetzt, int benutzerId, int personId,
        bool warGesetzt, CancellationToken ct)
    {
        var sql = FuegeEin;
        if (warGesetzt)
        {
            sql = Ersetze;
        }

        object prozent = DBNull.Value;
        if (anfrage.Prozent is int wert)
        {
            prozent = wert;
        }

        object kurzstatus = DBNull.Value;
        if (anfrage.Kurzstatus is string text)
        {
            kurzstatus = text;
        }

        Abfrageparameter[] parameter =
        [
            new("@AufgabeId", aufgabeId), new("@Prozent", prozent), new("@Kurzstatus", kurzstatus),
            new("@GesetztAm", jetzt), new("@BenutzerId", benutzerId), new("@PersonId", personId)
        ];
        return tx.FuehreAusAsync(sql, parameter, ct);
    }

    public async Task<bool> EntferneAsync(SqlTransaktion tx, Guid aufgabeId, CancellationToken ct)
    {
        var geloescht = await tx.FuehreAusAsync(Entferne, [new("@AufgabeId", aufgabeId)], ct);
        return geloescht == 1;
    }
}
