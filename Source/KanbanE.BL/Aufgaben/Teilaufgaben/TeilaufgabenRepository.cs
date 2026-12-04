using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Aufgaben.Teilaufgaben;

// Jede Stelle trägt die Aufgabe aus dem Pfad (Angriffsmatrix I0104, Schutzziel 1): kein Zugriff über die Kennung allein außer der
// Wiederholungsprüfung, die ausdrücklich fragt, wem eine Kennung gehört. Alles läuft unter der Sperre der Aufgabe.
internal sealed class TeilaufgabenRepository
{
    private const string LiesNachKennung = """
        SELECT t.AufgabeId, t.Position, t.Id, t.Text, t.Erledigt, t.Version
          FROM dbo.AufgabeTeilaufgabe t
         WHERE t.Id = @Id;
        """;

    private const string LiesDerAufgabe = """
        SELECT t.AufgabeId, t.Position, t.Id, t.Text, t.Erledigt, t.Version
          FROM dbo.AufgabeTeilaufgabe t
         WHERE t.Id        = @Id
           AND t.AufgabeId = @AufgabeId;
        """;

    private const string ZaehleBestand = """
        SELECT COUNT(*), ISNULL(MAX(Position), 0)
          FROM dbo.AufgabeTeilaufgabe
         WHERE AufgabeId = @AufgabeId;
        """;

    private const string FuegeEin = """
        INSERT INTO dbo.AufgabeTeilaufgabe (Id, AufgabeId, Position, Text, Erledigt, Version, AngelegtAm, AngelegtVonBenutzerId, AngelegtVonPersonId,
                                            GeaendertAm, GeaendertVonBenutzerId, GeaendertVonPersonId)
        SELECT @Id, @AufgabeId, @Position, @Text, 0, 1, @Jetzt, b.Id, b.PersonId, @Jetzt, b.Id, b.PersonId
          FROM dbo.Benutzer b
         WHERE b.Id          = @BenutzerId
           AND b.GeloeschtAm IS NULL;
        """;

    private const string Aendere = """
        UPDATE t
           SET Text                   = @Text,
               Erledigt               = @Erledigt,
               Version                = t.Version + 1,
               GeaendertAm            = @Jetzt,
               GeaendertVonBenutzerId = b.Id,
               GeaendertVonPersonId   = b.PersonId
          FROM dbo.AufgabeTeilaufgabe t
          JOIN dbo.Benutzer           b ON b.Id = @BenutzerId
         WHERE b.GeloeschtAm IS NULL
           AND t.Id        = @Id
           AND t.AufgabeId = @AufgabeId
           AND t.Version   = @Version;
        """;

    // Eine Anweisung für alle Positionen: die bewegte Teilaufgabe sortiert hinter das Ziel (halbe Stelle), danach wird 1…n neu vergeben.
    private const string Nummeriere = """
        WITH Reihe AS
        (
            SELECT t.Id,
                   ROW_NUMBER() OVER (ORDER BY CASE
                                                   WHEN t.Id = @Id
                                                   THEN @ZielPosition + 0.5
                                                   ELSE CAST(t.Position AS DECIMAL(12, 1))
                                               END) AS Neu
              FROM dbo.AufgabeTeilaufgabe t
             WHERE t.AufgabeId = @AufgabeId
        )
        UPDATE t
           SET Position = r.Neu
          FROM dbo.AufgabeTeilaufgabe t
          JOIN Reihe                  r ON r.Id = t.Id
         WHERE t.Position <> r.Neu;
        """;

    public async Task<Teilaufgabenzeile?> LiesNachKennungAsync(SqlTransaktion tx, Guid id, CancellationToken ct)
    {
        var zeilen = await tx.LiesAsync(LiesNachKennung, [new("@Id", id)], LiesZeile, ct);
        return zeilen.SingleOrDefault();
    }

    public async Task<Teilaufgabenzeile?> LiesDerAufgabeAsync(SqlTransaktion tx, Guid aufgabe, Guid id, CancellationToken ct)
    {
        var zeilen = await tx.LiesAsync(LiesDerAufgabe, [new("@Id", id), new("@AufgabeId", aufgabe)], LiesZeile, ct);
        return zeilen.SingleOrDefault();
    }

    public async Task<Teilaufgabenbestand> ZaehleAsync(SqlTransaktion tx, Guid aufgabe, CancellationToken ct)
    {
        var bestaende = await tx.LiesAsync(ZaehleBestand, [new("@AufgabeId", aufgabe)], leser => new Teilaufgabenbestand(leser.GetInt32(0), leser.GetInt32(1)), ct);
        return bestaende.Single();
    }

    public async Task<bool> FuegeEinAsync(SqlTransaktion tx, Guid aufgabe, Guid id, int position, string text, int benutzerId, DateTimeOffset jetzt,
        CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@Id", id), new("@AufgabeId", aufgabe), new("@Position", position), new("@Text", text), new("@Jetzt", jetzt), new("@BenutzerId", benutzerId)
        ];
        try
        {
            var zeilen = await tx.FuehreAusAsync(FuegeEin, parameter, ct);
            var istAngelegt = zeilen == 1;
            if (!istAngelegt)
            {
                throw new InvalidOperationException("Der angemeldete Benutzer besteht nicht mehr.");
            }

            return true;
        }
        catch (SqlException fehler) when (SqlEindeutigkeit.WurdeVerletzt(fehler, "PK_AufgabeTeilaufgabe"))
        {
            // Dieselbe neue Kennung gleichzeitig an einer anderen Aufgabe: der Primärschlüssel ist global (E3).
            return false;
        }
    }

    public async Task<bool> AendereAsync(SqlTransaktion tx, Guid aufgabe, Guid id, string text, bool erledigt, int gelesenerStand, int benutzerId,
        DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@Id", id), new("@AufgabeId", aufgabe), new("@Text", text), new("@Erledigt", erledigt), new("@Version", gelesenerStand),
            new("@BenutzerId", benutzerId), new("@Jetzt", jetzt)
        ];
        var zeilen = await tx.FuehreAusAsync(Aendere, parameter, ct);
        return zeilen == 1;
    }

    public async Task NummeriereAsync(SqlTransaktion tx, Guid aufgabe, Guid id, int zielPosition, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@Id", id), new("@AufgabeId", aufgabe), new("@ZielPosition", zielPosition)];
        await tx.FuehreAusAsync(Nummeriere, parameter, ct);
    }

    private static Teilaufgabenzeile LiesZeile(SqlDataReader leser) =>
        new(leser.GetGuid(0), leser.GetInt32(1), new Teilaufgabeneintrag(leser.GetGuid(2), leser.GetString(3), leser.GetBoolean(4), leser.GetInt32(5)));
}
