using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Ablage;

internal sealed class AblageRepository(string verbindungszeichenfolge)
{
    private readonly SqlZugriff _zugriff = new();

    internal async Task<string?> LiesAsync(CancellationToken ct)
    {
        const string sql = """
            SELECT Pfad
              FROM dbo.Ablage
             WHERE Id = 1
            """;
        var zeilen = await _zugriff.MitVerbindungAsync(verbindungszeichenfolge, verbindung =>
            verbindung.LiesAsync(sql, [], leser => leser.GetString(0), ct), ct);
        return zeilen.SingleOrDefault();
    }

    internal async Task<bool> VermerkeAsync(string pfad, int benutzerId, DateTimeOffset zeitpunkt, CancellationToken ct)
    {
        const string sql = """
            INSERT INTO dbo.Ablage (Id, Pfad, FestgelegtAm, FestgelegtVonBenutzerId)
                 VALUES (1, @Pfad, @FestgelegtAm, @BenutzerId)
            """;
        Abfrageparameter[] parameter = [new("@Pfad", pfad), new("@FestgelegtAm", zeitpunkt), new("@BenutzerId", benutzerId)];
        try
        {
            await _zugriff.MitVerbindungAsync(verbindungszeichenfolge, verbindung =>
                verbindung.FuehreAusAsync(sql, parameter, ct), ct);
            return true;
        }
        catch (SqlException fehler) when (fehler.Number == 2627 && fehler.Message.Contains("'PK_Ablage'", StringComparison.Ordinal))
        {
            return false;
        }
    }
}
