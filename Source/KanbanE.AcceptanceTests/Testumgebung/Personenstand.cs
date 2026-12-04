using System.Collections.Immutable;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Zustand der Tabellen, die ein Kürzelwechsel berührt oder nie berühren darf: Zeilenzahl und Prüfsumme je Tabelle (Angriffsmatrix I0199, „Zustand unverändert“).
internal static class Personenstand
{
    private static readonly ImmutableArray<string> Tabellen = ["Person", "Kuerzelregister", "BenutzerEreignis", "AufgabeZustaendige", "Benutzer"];

    public static async Task<IReadOnlyDictionary<string, string>> LiesAsync(string verbindungszeichenfolge)
    {
        var stand = new Dictionary<string, string>();
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        foreach (var tabelle in Tabellen)
        {
            await using var befehl = verbindung.CreateCommand();
            befehl.CommandText = $"SELECT CONCAT(COUNT(*), '|', ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0)) FROM dbo.{tabelle};";
            stand[tabelle] = (string)(await befehl.ExecuteScalarAsync())!;
        }

        return stand;
    }

    public static async Task<int> ZaehleAbgeloesteAsync(string verbindungszeichenfolge)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT COUNT(*) FROM dbo.Kuerzelregister WHERE AbgeloestAm IS NOT NULL;";
        return (int)(await befehl.ExecuteScalarAsync())!;
    }
}
