using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Ereignisse.Nachtragen;

// Die Zeitgrenze eines nachgetragenen Kommentars (ADR-0080 Festlegung 6, PO #269 I0241 (1)): nicht vor dem Zeitpunkt der Zeile `aufgabe.angelegt`
// der Aufgabe, Gleichheit erlaubt. Gelesen wird der fachliche Zeitpunkt der Historienzeile — nie Aufgabe.AngelegtAm, das die Schreibzeit ist und jeden
// Nachtrag einer übernommenen Aufgabe abwiese. Die Zeile ist unveränderlich und liegt vor dem ersten Kommentar, die Sperre der Aufgabe genügt.
internal sealed class AnlagegrenzeRepository
{
    private const string LiesAnlagezeitpunkt = """
        SELECT MIN(Zeitpunkt)
          FROM dbo.AufgabeEreignis
         WHERE AufgabeId = @AufgabeId
           AND Art       = 'aufgabe.angelegt';
        """;

    public async Task<bool> LiegtVorDerAnlageAsync(SqlTransaktion tx, Guid aufgabe, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        var anlagen = await tx.LiesAsync(LiesAnlagezeitpunkt, [new("@AufgabeId", aufgabe)], LiesZeitpunkt, ct);
        var angelegt = anlagen.Single();
        var hatKeineAnlagezeile = angelegt is null;
        if (hatKeineAnlagezeile)
        {
            return false;
        }

        return zeitpunkt < angelegt!.Value;
    }

    private static DateTimeOffset? LiesZeitpunkt(SqlDataReader leser)
    {
        var gibtEsKeineAnlage = leser.IsDBNull(0);
        if (gibtEsKeineAnlage)
        {
            return null;
        }

        return leser.GetDateTimeOffset(0);
    }
}
