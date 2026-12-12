using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse.Nachtragen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Aufgaben.Kommentare;

// Eine feste Zahl von Abfragen je Seite (Angriffsmatrix I0105 L5): Person per JOIN über PersonId, nie je Kommentar nachgeschlagen.
internal sealed class KommentarleseRepository
{
    private const string LiesSeiteRueckwaerts = """
        SELECT TOP (@Mehr)
               k.Id, k.Text, k.Zeitpunkt, p.Kuerzel, p.Name,
               CASE
                   WHEN eigentuemer.Id = p.Id
                   THEN NULL
                   ELSE eigentuemer.Kuerzel
               END AS UeberKuerzel,
               CASE
                   WHEN eigentuemer.Id = p.Id
                   THEN NULL
                   ELSE eigentuemer.Name
               END AS UeberName,
               k.GeschriebenAm, k.Nachgetragen
          FROM dbo.AufgabeKommentar k
          JOIN dbo.Person           p           ON p.Id = k.PersonId
          JOIN dbo.Benutzer         b           ON b.Id = k.BenutzerId
          JOIN dbo.Person           eigentuemer ON eigentuemer.Id = b.PersonId
         WHERE k.AufgabeId = @AufgabeId
           AND k.Id        < @Frueher
         ORDER BY k.Id DESC;
        """;

    private const string ZaehleKommentare = """
        SELECT COUNT(*)
          FROM dbo.AufgabeKommentar
         WHERE AufgabeId = @AufgabeId;
        """;

    private const string ZaehleAufgabe = """
        SELECT COUNT(*)
          FROM dbo.Aufgabe
         WHERE Id = @AufgabeId;
        """;

    // Liest eine Zeile mehr als die Seite: steht sie da, gibt es frühere Kommentare.
    public async Task<List<Kommentar>> LiesNeuesteZuerstAsync(SqlVerbindung sql, Guid aufgabe, long schranke, int limit, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@AufgabeId", aufgabe), new("@Frueher", schranke), new("@Mehr", limit + 1)];
        return await sql.LiesAsync(LiesSeiteRueckwaerts, parameter, LiesKommentar, ct);
    }

    public async Task<int> ZaehleAsync(SqlVerbindung sql, Guid aufgabe, CancellationToken ct)
    {
        var anzahlen = await sql.LiesAsync(ZaehleKommentare, [new("@AufgabeId", aufgabe)], leser => leser.GetInt32(0), ct);
        return anzahlen.Single();
    }

    public async Task<bool> GibtEsAsync(SqlVerbindung sql, Guid aufgabe, CancellationToken ct)
    {
        var anzahlen = await sql.LiesAsync(ZaehleAufgabe, [new("@AufgabeId", aufgabe)], leser => leser.GetInt32(0), ct);
        return anzahlen.Single() == 1;
    }

    private static Kommentar LiesKommentar(SqlDataReader leser)
    {
        Kommentarperson? ueber = null;
        var hatFremdenEigentuemer = !leser.IsDBNull(5);
        if (hatFremdenEigentuemer)
        {
            ueber = new Kommentarperson(leser.GetString(5), leser.GetString(6));
        }

        return new Kommentar(leser.GetInt64(0), leser.GetString(1), new Kommentarperson(leser.GetString(3), leser.GetString(4)),
            new Zeitangabe(leser.GetDateTimeOffset(2), leser.GetDateTimeOffset(7), leser.GetBoolean(8)), ueber);
    }
}
