using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Aufgaben.Lesen;

// Der Lesezugang des Topics Aufgaben für Kennung, Nummer und Titel einer Menge von Aufgaben, nur für die, die der Leser heute sieht (ADR-0111, Angriffsmatrix I0043 C1, C2): eine Abfrage für
// die ganze Menge, gleich für jede Seitengröße. Sichtbarkeit und Kreis entscheiden dieselben Bausteine wie die Liste (Aufgabensichtbarkeit, Kreissichtbarkeit) — es gibt keine zweite Regel.
// Eine Aufgabe, die der Leser nicht sieht, fehlt im Ergebnis; der Aufrufer nennt dann nur ihre Kennung.
internal sealed class AufgabenangabenRepository
{
    private static readonly string LiesSichtbare = $$"""
        SELECT a.Id, a.Titel, {{Kreissichtbarkeit.Spalte("n", "n.Kennung")}} AS Kennung, {{Kreissichtbarkeit.Spalte("n", "a.Nummer")}} AS Nummer,
               {{Kreissichtbarkeit.Spalte("n", "n.Art")}} AS KreisArt
          FROM dbo.Aufgabe a
          LEFT JOIN dbo.Nummernkreis n ON n.Id = a.NummernkreisId
         WHERE a.Id IN (SELECT j.Id FROM OPENJSON(@Aufgaben) WITH (Id UNIQUEIDENTIFIER '$') j)
           AND {{Aufgabensichtbarkeit.IstSichtbar("a.Id")}};
        """;

    public async Task<IReadOnlyDictionary<Guid, Aufgabenangabe>> LiesSichtbareAsync(SqlVerbindung sql, AngemeldeterBenutzer benutzer, IReadOnlyCollection<Guid> aufgaben, CancellationToken ct)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(aufgaben.Select(aufgabe => aufgabe.ToString("D")));
        Abfrageparameter[] parameter = [.. Sichtbarkeitsfilter.Parameter(benutzer), new("@Aufgaben", json)];
        var zeilen = await sql.LiesAsync(LiesSichtbare, parameter, leser =>
        {
            Aufgabennummer? nummer = null;
            var hatNummer = !leser.IsDBNull(3);
            if (hatNummer)
            {
                nummer = new Aufgabennummer(Nummernkreisarten.Aus(leser.GetString(4)), leser.GetString(2), leser.GetInt64(3));
            }

            return new Aufgabenangabe(leser.GetGuid(0), true, nummer, leser.GetString(1));
        }, ct);
        return zeilen.ToDictionary(zeile => zeile.Id);
    }
}
