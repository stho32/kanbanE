using KanbanE.BL.Benutzer.Stilllegung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Personen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Benutzer;

// Bausteine des Stilllegens mit der Transaktion des Aufrufers (ADR-0043): Ziel sperren, Zeile markieren.
public sealed partial class BenutzerRepository
{
    private const string SperreZielNachKuerzel = """
        SELECT b.Id, p.Id, p.Kuerzel, p.Name, b.IstSuperadmin,
               CAST(CASE
                        WHEN b.GeloeschtAm IS NULL
                        THEN 0
                        ELSE 1
                    END AS BIT) AS IstGeloescht
          FROM dbo.Person   p WITH (UPDLOCK, ROWLOCK)
          JOIN dbo.Benutzer b WITH (UPDLOCK, ROWLOCK) ON b.PersonId = p.Id
         WHERE p.Kuerzel = @Kuerzel;
        """;

    private const string MarkiereNochNichtGeloeschten = """
        UPDATE dbo.Benutzer
           SET GeloeschtAm = @GeloeschtAm
         WHERE Id          = @Id
           AND GeloeschtAm IS NULL;
        """;

    internal async Task<Loeschziel?> SperreNachKuerzelAsync(SqlTransaktion transaktion, string kuerzel, CancellationToken ct)
    {
        var hatKuerzelform = Kuerzelregel.IstGueltig(kuerzel);
        if (!hatKuerzelform)
        {
            return null;
        }

        var ziele = await transaktion.LiesAsync(SperreZielNachKuerzel, [new Abfrageparameter("@Kuerzel", kuerzel)], LiesLoeschziel, ct);
        return ziele.SingleOrDefault();
    }

    internal async Task<bool> MarkiereGeloeschtAsync(SqlTransaktion transaktion, int benutzerId, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@Id", benutzerId), new("@GeloeschtAm", zeitpunkt)];
        var markiert = await transaktion.FuehreAusAsync(MarkiereNochNichtGeloeschten, parameter, ct);
        return markiert == 1;
    }

    private static Loeschziel LiesLoeschziel(SqlDataReader leser) =>
        new(leser.GetInt32(0), leser.GetInt32(1), leser.GetString(2), leser.GetString(3), leser.GetBoolean(4), leser.GetBoolean(5));
}
