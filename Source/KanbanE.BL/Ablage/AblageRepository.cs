using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Ablage;

internal sealed class AblageRepository(string verbindungszeichenfolge)
{
    private const string AktuelleAblage = "UX_Ablage_Aktuell";

    private readonly SqlZugriff _zugriff = new();

    internal async Task<string?> LiesAsync(CancellationToken ct)
    {
        const string sql = """
            SELECT Pfad
              FROM dbo.Ablage
             WHERE AbgeloestAm IS NULL
            """;
        var zeilen = await _zugriff.MitVerbindungAsync(verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(sql, [], leser => leser.GetString(0), ct), ct);
        return zeilen.SingleOrDefault();
    }

    internal async Task<Ablagezeilen> LiesZeilenAsync(CancellationToken ct)
    {
        const string sql = """
            SELECT a.Id, a.Pfad, a.FestgelegtAm, a.FestgelegtVonBenutzerId, p.Kuerzel, a.AbgeloestAm
              FROM dbo.Ablage a
              JOIN dbo.Benutzer b ON b.Id = a.FestgelegtVonBenutzerId
              JOIN dbo.Person p ON p.Id = b.PersonId
            """;
        var zeilen = await _zugriff.MitVerbindungAsync(verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(sql, [], LiesZeile, ct), ct);
        return new Ablagezeilen(zeilen);
    }

    private static Ablagezeile LiesZeile(SqlDataReader leser)
    {
        DateTimeOffset? abgeloestAm = null;
        var istAbgeloest = !leser.IsDBNull(5);
        if (istAbgeloest)
        {
            abgeloestAm = leser.GetDateTimeOffset(5);
        }

        var festleger = new Ablagefestleger(leser.GetInt32(3), leser.GetString(4));
        return new Ablagezeile(leser.GetInt32(0), leser.GetString(1), leser.GetDateTimeOffset(2), festleger, abgeloestAm);
    }

    internal async Task<bool> VermerkeAsync(string pfad, int benutzerId, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        const string sql = """
            INSERT INTO dbo.Ablage (Pfad, FestgelegtAm, FestgelegtVonBenutzerId)
                 VALUES (@Pfad, @FestgelegtAm, @BenutzerId)
            """;
        Abfrageparameter[] parameter = [new("@Pfad", pfad), new("@FestgelegtAm", zeitpunkt), new("@BenutzerId", benutzerId)];
        try
        {
            await _zugriff.MitVerbindungAsync(verbindungszeichenfolge, verbindung =>
                verbindung.FuehreAusAsync(sql, parameter, ct), ct);
            return true;
        }
        catch (SqlException fehler) when (SqlEindeutigkeit.WurdeVerletzt(fehler, AktuelleAblage))
        {
            return false;
        }
    }
}
