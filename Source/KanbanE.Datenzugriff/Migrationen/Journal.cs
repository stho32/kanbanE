using KanbanE.Datenzugriff.Migrationen;
using Microsoft.Data.SqlClient;

namespace KanbanE.Datenzugriff.Migrationen;

public sealed class Journal
{
    private const int FehlendeTabelle = 208;

    private const string Lies = """
        SELECT Id, Name, Pruefsumme, EingespieltAm
          FROM dbo.Schemamigration
         ORDER BY Id
        """;

    private const string FuegeEin = """
        INSERT INTO dbo.Schemamigration (Id, Name, Pruefsumme, EingespieltAm, DauerMs)
        VALUES (@Id, @Name, @Pruefsumme, @EingespieltAm, @DauerMs)
        """;

    public async Task<Journalzeilen> LiesAsync(SqlVerbindung verbindung, CancellationToken ct)
    {
        List<Journalzeile> zeilen;
        try
        {
            zeilen = await verbindung.LiesAsync(Lies, LiesZeile, ct);
        }
        catch (SqlException ausnahme) when (ausnahme.Number == FehlendeTabelle)
        {
            return new Journalzeilen([]);
        }

        return new Journalzeilen(zeilen);
    }

    public async Task FuegeEinAsync(SqlTransaktion transaktion, Migration migration, DateTimeOffset zeitpunkt, int dauerMs, CancellationToken ct)
    {
        var parameter = new List<Abfrageparameter>
        {
            new("@Id", migration.Nummer),
            new("@Name", migration.Name),
            new("@Pruefsumme", migration.Pruefsumme),
            new("@EingespieltAm", zeitpunkt),
            new("@DauerMs", dauerMs)
        };

        await transaktion.FuehreAusAsync(FuegeEin, parameter, ct);
    }

    private static Journalzeile LiesZeile(SqlDataReader leser)
    {
        return new Journalzeile(
            leser.GetInt32(0),
            leser.GetString(1),
            leser.GetString(2),
            leser.GetFieldValue<DateTimeOffset>(3));
    }
}
