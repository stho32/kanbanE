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
           AND DATALENGTH(p.Kuerzel)                     = DATALENGTH(@Kuerzel);
        """;

    private const string LiesNeuesteEreignisse = """
        SELECT TOP (@Hoechstens)
               e.Zeitpunkt, e.Art, hp.Kuerzel, hp.Name, e.NeuerWert, ka.Kuerzel, kn.Kuerzel
          FROM dbo.BenutzerEreignis     e
          JOIN dbo.Benutzer             bb ON bb.Id = e.BetroffenerBenutzerId
          LEFT JOIN dbo.Benutzer        hb ON hb.Id = e.BenutzerId
          LEFT JOIN dbo.Person          hp ON hp.Id = hb.PersonId
          LEFT JOIN dbo.Kuerzelregister ka ON e.Art       = 'benutzer.kuerzel-geaendert'
                                          AND ka.PersonId = bb.PersonId
                                          AND ka.Id       = TRY_CAST(JSON_VALUE(e.NeuerWert, '$.altkuerzelId') AS INT)
          LEFT JOIN dbo.Kuerzelregister kn ON e.Art       = 'benutzer.kuerzel-geaendert'
                                          AND kn.PersonId = bb.PersonId
                                          AND kn.Id       = TRY_CAST(JSON_VALUE(e.NeuerWert, '$.neukuerzelId') AS INT)
         WHERE e.BetroffenerBenutzerId = @Id
         ORDER BY e.Zeitpunkt DESC,
                  e.Nr        DESC;
        """;

    private readonly SqlZugriff _sql = new();

    // Liefert null, wenn es keinen Benutzer mit diesem Kürzel gibt.
    public Task<Benutzerverlaufszeilen?> LiesAsync(string kuerzel, int hoechstens, CancellationToken ct)
    {
        return _sql.MitVerbindungAsync(verbindungszeichenfolge, sql => LiesGezaehltAsync(sql, kuerzel, hoechstens, ct), ct);
    }

    private static async Task<Benutzerverlaufszeilen?> LiesGezaehltAsync(SqlVerbindung sql, string kuerzel, int hoechstens, CancellationToken ct)
    {
        var betroffene = await sql.LiesAsync(LiesBetroffenenNachKuerzel, [new Abfrageparameter("@Kuerzel", kuerzel)], leser => leser.GetInt32(0), ct);
        if (betroffene.Count == 0)
        {
            return null;
        }

        sql.ZaehleGelieferteZeilen();
        Abfrageparameter[] parameter = [new("@Id", betroffene[0]), new("@Hoechstens", hoechstens)];
        var zeilen = await sql.LiesAsync(LiesNeuesteEreignisse, parameter, LiesZeile, ct);
        return new Benutzerverlaufszeilen(zeilen, sql.GelieferteZeilen(), sql.GelieferteAbfragen());
    }

    private static Benutzerverlaufszeile LiesZeile(SqlDataReader leser)
    {
        return new Benutzerverlaufszeile(leser.GetDateTimeOffset(0), leser.GetString(1), OptionalerText(leser, 2), OptionalerText(leser, 3),
            OptionalerText(leser, 4), OptionalerText(leser, 5), OptionalerText(leser, 6));
    }

    private static string? OptionalerText(SqlDataReader leser, int spalte)
    {
        if (leser.IsDBNull(spalte))
        {
            return null;
        }

        return leser.GetString(spalte);
    }
}
