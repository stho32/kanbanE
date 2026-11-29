using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Aufgaben;

// Einziger Schreiber von dbo.Aufgabe und dbo.AufgabeZustaendige.
internal sealed class AufgabenRepository
{
    private const string FuegeAufgabeEin = """
        INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             VALUES (@Id, @Titel, @Jetzt, @BenutzerId, @Jetzt, @BenutzerId);
        """;

    // Je Kürzel eine Anweisung: ein INSERT ... SELECT aus OPENJSON prüft den Fremdschlüssel per Durchsuchen von PK_Aufgabe
    // und stößt dabei auf die unbestätigten Aufgaben gleichzeitiger Anlegen (Verklemmung, Probe mit 20 gleichzeitigen).
    private const string FuegeZustaendigeEin = """
        INSERT INTO dbo.AufgabeZustaendige (AufgabeId, Kuerzel)
             VALUES (@Id, @Kuerzel);
        """;

    private const string TrageNummerEin = """
        UPDATE dbo.Aufgabe
           SET NummernkreisId = @KreisId,
               Nummer = @Nummer
         WHERE Id = @Id;
        """;

    public async Task EinfuegenAsync(SqlTransaktion transaktion, Guid id, Aufgabeneingabe eingabe, int benutzerId, DateTimeOffset jetzt,
        CancellationToken ct)
    {
        Abfrageparameter[] aufgabe = [new("@Id", id), new("@Titel", eingabe.Titel), new("@Jetzt", jetzt), new("@BenutzerId", benutzerId)];
        await transaktion.FuehreAusAsync(FuegeAufgabeEin, aufgabe, ct);
        foreach (var kuerzel in eingabe.Zustaendige)
        {
            Abfrageparameter[] zustaendige = [new("@Id", id), new("@Kuerzel", kuerzel)];
            await transaktion.FuehreAusAsync(FuegeZustaendigeEin, zustaendige, ct);
        }
    }

    public async Task NummerEintragenAsync(SqlTransaktion transaktion, Guid id, int kreisId, long nummer, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@Id", id), new("@KreisId", kreisId), new("@Nummer", nummer)];
        await transaktion.FuehreAusAsync(TrageNummerEin, parameter, ct);
    }
}
