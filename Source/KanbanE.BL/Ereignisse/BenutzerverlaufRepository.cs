using KanbanE.BL.Benutzer.Verzeichnis;
using KanbanE.BL.Benutzerverwaltung.Verlauf;
using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Ereignisse;

// Die eine Lesestelle des Verlaufs eines Benutzers; der Handelnde kommt über seinen Primärschlüssel, nie über ein Kürzel im Ereignis.
public sealed class BenutzerverlaufRepository(string verbindungszeichenfolge)
{
    private const string LiesBetroffenenNachKuerzel = """
        SELECT b.Id
          FROM dbo.Benutzer b
          JOIN dbo.Person   p ON p.Id = b.PersonId
         WHERE p.Kuerzel COLLATE Latin1_General_100_BIN2 = @Kuerzel COLLATE Latin1_General_100_BIN2
        """;

    private const string LiesNeuesteEreignisse = """
        SELECT TOP (@Hoechstens)
               e.Zeitpunkt, e.Art, hp.Kuerzel, hp.Name, e.NeuerWert
          FROM dbo.BenutzerEreignis e
          LEFT JOIN dbo.Benutzer hb ON hb.Id = e.BenutzerId
          LEFT JOIN dbo.Person   hp ON hp.Id = hb.PersonId
         WHERE e.BetroffenerBenutzerId = @Id
         ORDER BY e.Zeitpunkt DESC,
                  e.Nr        DESC;
        """;

    private readonly SqlZugriff _sql = new();

    // Liefert null, wenn es keinen Benutzer mit diesem Kürzel gibt.
    public Task<Verlaufseintraege?> LiesAsync(string kuerzel, int hoechstens, CancellationToken ct)
    {
        return _sql.MitVerbindungAsync(verbindungszeichenfolge, sql => LiesGezaehltAsync(sql, kuerzel, hoechstens, ct), ct);
    }

    private static async Task<Verlaufseintraege?> LiesGezaehltAsync(SqlVerbindung sql, string kuerzel, int hoechstens, CancellationToken ct)
    {
        var betroffene = await sql.LiesAsync(LiesBetroffenenNachKuerzel, [new Abfrageparameter("@Kuerzel", kuerzel)], leser => leser.GetInt32(0), ct);
        if (betroffene.Count == 0)
        {
            return null;
        }

        sql.ZaehleGelieferteZeilen();
        Abfrageparameter[] parameter = [new("@Id", betroffene[0]), new("@Hoechstens", hoechstens)];
        var eintraege = await sql.LiesAsync(LiesNeuesteEreignisse, parameter, LiesEintrag, ct);
        return new Verlaufseintraege(eintraege, new Lesemass(sql.GelieferteAbfragen(), sql.GelieferteZeilen()));
    }

    private static Verlaufseintrag LiesEintrag(SqlDataReader leser)
    {
        Handelnder? durch = null;
        var hatHandelnden = !leser.IsDBNull(2);
        if (hatHandelnden)
        {
            durch = new Handelnder(leser.GetString(2), leser.GetString(3));
        }

        string? neuerWert = null;
        if (!leser.IsDBNull(4))
        {
            neuerWert = leser.GetString(4);
        }

        return new Verlaufseintrag(leser.GetDateTimeOffset(0), leser.GetString(1), durch, Verlaufszusatz.NurZahlenAus(neuerWert));
    }
}
