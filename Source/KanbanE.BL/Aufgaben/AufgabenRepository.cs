using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Aufgaben;

// Einziger Schreiber von dbo.Aufgabe, dbo.AufgabeZustaendige und dbo.AufgabeBeschreibung.
internal sealed class AufgabenRepository
{
    private const string FuegeAufgabeEin = """
        INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             VALUES (@Id, @Titel, @Jetzt, @BenutzerId, @Jetzt, @BenutzerId);
        """;

    // Je Zuständigem eine Anweisung: ein INSERT ... SELECT aus OPENJSON prüft den Fremdschlüssel per Durchsuchen von PK_Aufgabe
    // und stößt dabei auf die unbestätigten Aufgaben gleichzeitiger Anlegen (Verklemmung, Probe mit 20 gleichzeitigen).
    private const string FuegeZustaendigeEin = """
        INSERT INTO dbo.AufgabeZustaendige (AufgabeId, PersonId)
             VALUES (@Id, @PersonId);
        """;

    // Die Zeile der Aufgabe bleibt bis zum Ende der Transaktion gesperrt (Prüfen-dann-Handeln unter Sperre, A00099).
    private const string SperreStand = """
        SELECT a.Version, ISNULL(b.Text, N'')
          FROM dbo.Aufgabe                  a WITH (UPDLOCK, HOLDLOCK)
          LEFT JOIN dbo.AufgabeBeschreibung b ON b.AufgabeId = a.Id
         WHERE a.Id = @AufgabeId;
        """;

    private const string SchreibeStand = """
        UPDATE dbo.Aufgabe
           SET Version = Version + 1,
               GeaendertAm = @Jetzt,
               GeaendertVonBenutzerId = @BenutzerId
         WHERE Id = @AufgabeId
           AND Version = @Version;
        """;

    private const string EntferneBeschreibung = """
        DELETE
          FROM dbo.AufgabeBeschreibung
         WHERE AufgabeId = @AufgabeId;
        """;

    private const string ErsetzeBeschreibung = """
        UPDATE dbo.AufgabeBeschreibung
           SET Text = @Text
         WHERE AufgabeId = @AufgabeId;

        IF @@ROWCOUNT = 0
            INSERT INTO dbo.AufgabeBeschreibung (AufgabeId, Text)
                 VALUES (@AufgabeId, @Text);
        """;

    private const string TrageNummerEin = """
        UPDATE dbo.Aufgabe
           SET NummernkreisId = @KreisId,
               Nummer = @Nummer
         WHERE Id = @Id;
        """;

    public async Task EinfuegenAsync(SqlTransaktion transaktion, Guid id, string titel, IReadOnlyList<int> zustaendigePersonIds, int benutzerId,
        DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] aufgabe = [new("@Id", id), new("@Titel", titel), new("@Jetzt", jetzt), new("@BenutzerId", benutzerId)];
        await transaktion.FuehreAusAsync(FuegeAufgabeEin, aufgabe, ct);
        foreach (var personId in zustaendigePersonIds)
        {
            Abfrageparameter[] zustaendige = [new("@Id", id), new("@PersonId", personId)];
            await transaktion.FuehreAusAsync(FuegeZustaendigeEin, zustaendige, ct);
        }
    }

    public async Task NummerEintragenAsync(SqlTransaktion transaktion, Guid id, int kreisId, long nummer, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@Id", id), new("@KreisId", kreisId), new("@Nummer", nummer)];
        await transaktion.FuehreAusAsync(TrageNummerEin, parameter, ct);
    }

    public async Task<GesperrterAufgabenstand?> SperreStandAsync(SqlTransaktion transaktion, Guid id, CancellationToken ct)
    {
        var staende = await transaktion.LiesAsync(SperreStand, [new("@AufgabeId", id)],
            leser => new GesperrterAufgabenstand(leser.GetInt32(0), leser.GetString(1)), ct);
        return staende.SingleOrDefault();
    }

    // Ein leerer Text entfernt die Zeile der Beschreibung; der Stand steigt um 1.
    public async Task SchreibeBeschreibungAsync(SqlTransaktion transaktion, Guid id, string text, int gelesenerStand, int benutzerId,
        DateTimeOffset jetzt, CancellationToken ct)
    {
        Abfrageparameter[] stand = [new("@AufgabeId", id), new("@Jetzt", jetzt), new("@BenutzerId", benutzerId), new("@Version", gelesenerStand)];
        var geschrieben = await transaktion.FuehreAusAsync(SchreibeStand, stand, ct);
        if (geschrieben != 1)
        {
            throw new InvalidOperationException("Der gesperrte Stand der Aufgabe hat sich unter der Sperre verändert.");
        }

        var istLeer = text.Length == 0;
        if (istLeer)
        {
            await transaktion.FuehreAusAsync(EntferneBeschreibung, [new("@AufgabeId", id)], ct);
            return;
        }

        await transaktion.FuehreAusAsync(ErsetzeBeschreibung, [new("@AufgabeId", id), new("@Text", text)], ct);
    }
}

internal sealed record GesperrterAufgabenstand(int Version, string Text);
