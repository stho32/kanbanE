using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Aufgaben.Lesen;

// Liest Kopf und Zuständige einer Aufgabe auf der Verbindung des Aufrufers, damit er die Abfragen eines Lesens zählen kann.
// Ob der Benutzer die Aufgabe sehen darf, entscheidet der Aufrufer vorher.
internal sealed class AufgabenleseRepository
{
    private const string LiesKopf = """
        SELECT a.Titel, n.Kennung, a.Nummer, ISNULL(b.Text, N''), a.Version
          FROM dbo.Aufgabe                  a
          LEFT JOIN dbo.Nummernkreis        n ON n.Id = a.NummernkreisId
          LEFT JOIN dbo.AufgabeBeschreibung b ON b.AufgabeId = a.Id
         WHERE a.Id = @AufgabeId;
        """;

    private const string LiesZustaendigeMitNamen = """
        SELECT p.Kuerzel, p.Name
          FROM dbo.AufgabeZustaendige z
          JOIN dbo.Person             p ON p.Id = z.PersonId
         WHERE z.AufgabeId = @AufgabeId
         ORDER BY p.Kuerzel;
        """;

    public async Task<Aufgabenkopf?> LiesKopfAsync(SqlVerbindung sql, Aufgabenkennung kennung, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@AufgabeId", kennung.Wert)];
        var koepfe = await sql.LiesAsync(LiesKopf, parameter, leser => LiesKopfzeile(leser, kennung), ct);
        return koepfe.SingleOrDefault();
    }

    public async Task<Zustaendigenliste> LiesZustaendigeAsync(SqlVerbindung sql, Aufgabenkennung kennung, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@AufgabeId", kennung.Wert)];
        var zustaendige = await sql.LiesAsync(LiesZustaendigeMitNamen, parameter, leser => new Zustaendiger(leser.GetString(0), leser.GetString(1)), ct);
        return new Zustaendigenliste(zustaendige);
    }

    private static Aufgabenkopf LiesKopfzeile(SqlDataReader leser, Aufgabenkennung kennung)
    {
        string? kreis = null;
        long? nummer = null;
        var hatNummer = !leser.IsDBNull(1) && !leser.IsDBNull(2);
        if (hatNummer)
        {
            kreis = leser.GetString(1);
            nummer = leser.GetInt64(2);
        }

        return new Aufgabenkopf(kennung, kreis, nummer, leser.GetString(0), leser.GetString(3), leser.GetInt32(4));
    }
}
