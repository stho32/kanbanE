using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Personen;

// Der Lesezugang des Topics Personen für die Namen hinter einer Historie (ADR-0111, Angriffsmatrix I0043 F): zu einer Menge von PersonIds und BenutzerIds die Person mit heutigem Kürzel und Namen —
// eine Abfrage für die ganze Menge, gleich für jede Seitengröße. Der Benutzer führt nur zu seiner Person; Anmeldename und Benutzer-Id verlassen diese Klasse nie.
internal sealed class HistorienpersonenRepository
{
    private const string LiesPersonen = """
        SELECT 'P' AS Art, p.Id AS Schluessel, p.Kuerzel, p.Name, p.Id AS PersonId
          FROM dbo.Person p
         WHERE p.Id IN (SELECT j.Id FROM OPENJSON(@PersonIds) WITH (Id INT '$') j)
        UNION ALL
        SELECT 'B', b.Id, p.Kuerzel, p.Name, p.Id
          FROM dbo.Benutzer b
          JOIN dbo.Person   p ON p.Id = b.PersonId
         WHERE b.Id IN (SELECT j.Id FROM OPENJSON(@BenutzerIds) WITH (Id INT '$') j);
        """;

    public async Task<Historienpersonen> LiesAsync(SqlVerbindung sql, IReadOnlyCollection<int> personIds, IReadOnlyCollection<int> benutzerIds, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@PersonIds", System.Text.Json.JsonSerializer.Serialize(personIds)), new("@BenutzerIds", System.Text.Json.JsonSerializer.Serialize(benutzerIds))];
        var zeilen = await sql.LiesAsync(LiesPersonen, parameter,
            leser => (Art: leser.GetString(0), Schluessel: leser.GetInt32(1), Person: new Historienperson(leser.GetString(2), leser.GetString(3)), PersonId: leser.GetInt32(4)), ct);
        var jePerson = zeilen.Where(zeile => zeile.Art == "P").ToDictionary(zeile => zeile.Schluessel, zeile => zeile.Person);
        var jeBenutzer = zeilen.Where(zeile => zeile.Art == "B").ToDictionary(zeile => zeile.Schluessel, zeile => (zeile.PersonId, zeile.Person));
        return new Historienpersonen(jePerson, jeBenutzer);
    }
}

// Die gelesenen Personen: nach PersonId, und je BenutzerId die Person des Benutzers samt ihrer PersonId.
internal sealed record Historienpersonen(IReadOnlyDictionary<int, Historienperson> JePerson, IReadOnlyDictionary<int, (int PersonId, Historienperson Person)> JeBenutzer);
