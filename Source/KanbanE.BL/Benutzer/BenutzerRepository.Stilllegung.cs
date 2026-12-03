using KanbanE.BL.Benutzer.Stilllegung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Personen;

namespace KanbanE.BL.Benutzer;

// Bausteine des Stilllegens mit der Transaktion des Aufrufers (ADR-0043): Ziel sperren, Sitzungen beenden, Zeile markieren.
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
         WHERE p.Kuerzel COLLATE Latin1_General_100_BIN2 = @Kuerzel COLLATE Latin1_General_100_BIN2
           AND DATALENGTH(p.Kuerzel)                     = DATALENGTH(@Kuerzel);
        """;

    private const string MarkiereNochNichtGeloeschten = """
        UPDATE dbo.Benutzer
           SET GeloeschtAm = @GeloeschtAm
         WHERE Id          = @Id
           AND GeloeschtAm IS NULL;
        """;

    private const string BeendeSitzungenDesBenutzers = """
        DELETE FROM dbo.Sitzung
              WHERE BenutzerId = @Id;
        """;

    internal async Task<Loeschziel?> SperreNachKuerzelAsync(SqlTransaktion transaktion, string kuerzel, CancellationToken ct)
    {
        var hatKuerzelform = Kuerzelregel.IstGueltig(kuerzel);
        if (!hatKuerzelform)
        {
            return null;
        }

        var ziele = await transaktion.LiesAsync(SperreZielNachKuerzel, [new Abfrageparameter("@Kuerzel", kuerzel)],
            leser => new Loeschziel(leser.GetInt32(0), leser.GetInt32(1), leser.GetString(2), leser.GetString(3), leser.GetBoolean(4), leser.GetBoolean(5)),
            ct);
        return ziele.SingleOrDefault();
    }

    internal Task<int> BeendeAlleSitzungenAsync(SqlTransaktion transaktion, int benutzerId, CancellationToken ct) =>
        transaktion.FuehreAusAsync(BeendeSitzungenDesBenutzers, [new Abfrageparameter("@Id", benutzerId)], ct);

    internal async Task<bool> MarkiereGeloeschtAsync(SqlTransaktion transaktion, int benutzerId, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@Id", benutzerId), new("@GeloeschtAm", zeitpunkt)];
        var markiert = await transaktion.FuehreAusAsync(MarkiereNochNichtGeloeschten, parameter, ct);
        return markiert == 1;
    }
}
