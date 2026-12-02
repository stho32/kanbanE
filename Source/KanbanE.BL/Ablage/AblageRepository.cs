using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Ablage;

internal sealed class AblageRepository(string verbindungszeichenfolge)
{
    private const string AktuelleAblage = "UX_Ablage_Aktuell";
    private const string EindeutigerPfad = "UQ_Ablage_Pfad";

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

    internal async Task<int?> WechsleAsync(int bisher, Ablagezeile? fruehereZeile, string pfad, int benutzerId, DateTimeOffset zeitpunkt,
        CancellationToken ct)
    {
        try
        {
            return await _zugriff.MitVerbindungAsync(verbindungszeichenfolge, verbindung =>
                verbindung.InTransaktionAsync(transaktion => WechsleInTransaktionAsync(transaktion, bisher, fruehereZeile, pfad, benutzerId, zeitpunkt, ct), ct), ct);
        }
        catch (SqlException fehler) when (SqlEindeutigkeit.WurdeVerletzt(fehler, AktuelleAblage) || SqlEindeutigkeit.WurdeVerletzt(fehler, EindeutigerPfad))
        {
            return null;
        }
        catch (InzwischenGeaendertException)
        {
            return null;
        }
    }

    private static async Task<int> WechsleInTransaktionAsync(SqlTransaktion transaktion, int bisher, Ablagezeile? fruehereZeile, string pfad,
        int benutzerId, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        const string loeseAb = """
            UPDATE dbo.Ablage
               SET AbgeloestAm = @Zeitpunkt,
                   AbgeloestVonBenutzerId = @BenutzerId
             WHERE Id = @Bisher
               AND AbgeloestAm IS NULL
            """;
        Abfrageparameter[] abloesung = [new("@Zeitpunkt", zeitpunkt), new("@BenutzerId", benutzerId), new("@Bisher", bisher)];
        var abgeloest = await transaktion.FuehreAusAsync(loeseAb, abloesung, ct);
        if (abgeloest != 1)
        {
            throw new InzwischenGeaendertException();
        }

        if (fruehereZeile is not null)
        {
            return await ReaktiviereAsync(transaktion, fruehereZeile.Id, benutzerId, zeitpunkt, ct);
        }

        const string fuegeEin = """
            INSERT INTO dbo.Ablage (Pfad, FestgelegtAm, FestgelegtVonBenutzerId)
                 VALUES (@Pfad, @Zeitpunkt, @BenutzerId);
            SELECT CAST(SCOPE_IDENTITY() AS INT)
            """;
        Abfrageparameter[] neueZeile = [new("@Pfad", pfad), new("@Zeitpunkt", zeitpunkt), new("@BenutzerId", benutzerId)];
        var ids = await transaktion.LiesAsync(fuegeEin, neueZeile, leser => leser.GetInt32(0), ct);
        return ids.Single();
    }

    private static async Task<int> ReaktiviereAsync(SqlTransaktion transaktion, int id, int benutzerId, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        const string sql = """
            UPDATE dbo.Ablage
               SET AbgeloestAm = NULL,
                   AbgeloestVonBenutzerId = NULL,
                   FestgelegtAm = @Zeitpunkt,
                   FestgelegtVonBenutzerId = @BenutzerId
             WHERE Id = @Id
               AND AbgeloestAm IS NOT NULL
            """;
        Abfrageparameter[] parameter = [new("@Zeitpunkt", zeitpunkt), new("@BenutzerId", benutzerId), new("@Id", id)];
        var reaktiviert = await transaktion.FuehreAusAsync(sql, parameter, ct);
        if (reaktiviert != 1)
        {
            throw new InzwischenGeaendertException();
        }

        return id;
    }

    private sealed class InzwischenGeaendertException : Exception;
}
