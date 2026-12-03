using System.Text.Json;
using KanbanE.BL.Benutzer.Verzeichnis;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Personen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Benutzer.Anzeige;

// Lesefragen des Eigners dbo.Benutzer für andere Topics: nur Kürzel und Name, nie der Anmeldename.
internal sealed class BenutzeranzeigeRepository(string verbindung)
{
    private const string SperreNachKuerzel = """
        SELECT b.Id, p.Kuerzel, p.Name, b.IstSuperadmin
          FROM dbo.Person   p
          JOIN dbo.Benutzer b WITH (UPDLOCK, ROWLOCK) ON b.PersonId = p.Id
         WHERE p.Kuerzel COLLATE Latin1_General_100_BIN2 = @Kuerzel COLLATE Latin1_General_100_BIN2
           AND DATALENGTH(p.Kuerzel)                     = DATALENGTH(@Kuerzel)
           AND b.GeloeschtAm IS NULL;
        """;

    private const string SperreAktivenNachId = """
        SELECT b.Id
          FROM dbo.Benutzer b WITH (UPDLOCK, HOLDLOCK, ROWLOCK)
         WHERE b.Id = @Id
           AND b.GeloeschtAm IS NULL;
        """;

    private const string LiesNachKuerzel = """
        SELECT b.Id, p.Kuerzel, p.Name, b.IstSuperadmin
          FROM dbo.Person   p
          JOIN dbo.Benutzer b ON b.PersonId = p.Id
         WHERE p.Kuerzel COLLATE Latin1_General_100_BIN2 = @Kuerzel COLLATE Latin1_General_100_BIN2
           AND DATALENGTH(p.Kuerzel)                     = DATALENGTH(@Kuerzel)
           AND b.GeloeschtAm IS NULL;
        """;

    private const string LiesAnzeigenNachIds = """
        SELECT b.Id, p.Kuerzel, p.Name
          FROM OPENJSON(@Ids) WITH (Id INT '$') ids
          JOIN dbo.Benutzer b ON b.Id = ids.Id
          JOIN dbo.Person   p ON p.Id = b.PersonId;
        """;

    private readonly SqlZugriff _sql = new();

    public Task<Zielbenutzer?> SperreAktivenNachKuerzelAsync(SqlTransaktion transaktion, string kuerzel, CancellationToken ct) =>
        LiesZielAsync(transaktion, SperreNachKuerzel, kuerzel, ct);

    // Sperrt die eigene Benutzerzeile für Anlagen, die Rechte schreiben (Sperrfolge Benutzer vor Board vor BoardRecht);
    // false, wenn der Benutzer inzwischen gelöscht ist.
    public async Task<bool> SperreAktivenAsync(SqlTransaktion transaktion, int benutzerId, CancellationToken ct)
    {
        var gesperrt = await transaktion.LiesAsync(SperreAktivenNachId, [new Abfrageparameter("@Id", benutzerId)], leser => leser.GetInt32(0), ct);
        return gesperrt.Count == 1;
    }

    public Task<Zielbenutzer?> LiesAktivenNachKuerzelAsync(SqlTransaktion transaktion, string kuerzel, CancellationToken ct) =>
        LiesZielAsync(transaktion, LiesNachKuerzel, kuerzel, ct);

    public Task<Benutzeranzeigen> LiesAnzeigeAsync(IReadOnlyCollection<int> benutzerIds, CancellationToken ct)
    {
        Abfrageparameter[] parameter = [new("@Ids", JsonSerializer.Serialize(benutzerIds))];
        return _sql.MitVerbindungAsync(verbindung, sql => LiesAnzeigenGezaehltAsync(sql, parameter, ct), ct);
    }

    private static async Task<Zielbenutzer?> LiesZielAsync(SqlTransaktion transaktion, string abfrage, string kuerzel, CancellationToken ct)
    {
        var hatKuerzelform = Kuerzelregel.IstGueltig(kuerzel);
        if (!hatKuerzelform)
        {
            return null;
        }

        Abfrageparameter[] parameter = [new("@Kuerzel", kuerzel)];
        var ziele = await transaktion.LiesAsync(abfrage, parameter, LiesZiel, ct);
        return ziele.SingleOrDefault();
    }

    private static Zielbenutzer LiesZiel(SqlDataReader leser) =>
        new(leser.GetInt32(0), leser.GetString(1), leser.GetString(2), leser.GetBoolean(3));

    private static async Task<Benutzeranzeigen> LiesAnzeigenGezaehltAsync(SqlVerbindung sql, Abfrageparameter[] parameter, CancellationToken ct)
    {
        sql.ZaehleGelieferteZeilen();
        var zeilen = await sql.LiesAsync(LiesAnzeigenNachIds, parameter, LiesAnzeigezeile, ct);
        return new Benutzeranzeigen(zeilen, new Lesemass(sql.GelieferteAbfragen(), sql.GelieferteZeilen()));
    }

    private static (int BenutzerId, Benutzeranzeige Anzeige) LiesAnzeigezeile(SqlDataReader leser) =>
        (leser.GetInt32(0), new Benutzeranzeige(leser.GetString(1), leser.GetString(2)));
}
