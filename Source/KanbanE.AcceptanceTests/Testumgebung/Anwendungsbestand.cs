using System.Collections.Immutable;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal sealed record Registerzeile(string Kuerzel, int AnwendungId, bool IstAbgeloest);

// Liest Anwendungen, ihr Kürzelregister und die Tabellen der Invariante „nichts außer dem Kürzel ändert sich“ direkt aus der
// Test-Datenbank (Angriffsmatrix I0201, Abschnitt „Zustand unverändert“). Nur Testumgebung.
internal static class Anwendungsbestand
{
    public static readonly ImmutableArray<string> Tabellen =
    [
        "Anwendung", "Anwendungskuerzelregister", "Kuerzelregister", "AufgabeHerkunft", "AufgabeEreignis", "BenutzerEreignis", "BoardEreignis"
    ];

    public static readonly ImmutableArray<string> Historientabellen = ["AufgabeHerkunft", "AufgabeEreignis", "BenutzerEreignis", "BoardEreignis"];

    // Jede Zeile der Tabelle als JSON, nach den ersten drei Spalten geordnet: ein Vergleich vorher/nachher ist Zeichen für Zeichen.
    public static async Task<string> TabelleAsync(string verbindungszeichenfolge, string tabelle)
    {
        var wert = await LiesWertAsync(verbindungszeichenfolge,
            $"SELECT COALESCE((SELECT * FROM dbo.{tabelle} ORDER BY 1, 2, 3 FOR JSON PATH, INCLUDE_NULL_VALUES), N'[]');");
        return (string)wert!;
    }

    public static async Task<IReadOnlyDictionary<string, string>> StandAsync(string verbindungszeichenfolge)
    {
        var stand = new Dictionary<string, string>();
        foreach (var tabelle in Tabellen)
        {
            stand[tabelle] = await TabelleAsync(verbindungszeichenfolge, tabelle);
        }

        return stand;
    }

    public static async Task<IReadOnlyList<Registerzeile>> RegisterAsync(string verbindungszeichenfolge)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            SELECT Kuerzel, AnwendungId, CONVERT(BIT, CASE WHEN AbgeloestAm IS NULL THEN 0 ELSE 1 END)
              FROM dbo.Anwendungskuerzelregister
             ORDER BY Kuerzel;
            """;
        var zeilen = new List<Registerzeile>();
        await using var leser = await befehl.ExecuteReaderAsync();
        while (await leser.ReadAsync())
        {
            zeilen.Add(new Registerzeile(leser.GetString(0), leser.GetInt32(1), leser.GetBoolean(2)));
        }

        return zeilen;
    }

    public static async Task<int> AnwendungIdAsync(string verbindungszeichenfolge, string kuerzel) =>
        (int)(await LiesWertAsync(verbindungszeichenfolge, $"SELECT Id FROM dbo.Anwendung WHERE Kuerzel = '{kuerzel}';"))!;

    public static async Task<string> NameVonAsync(string verbindungszeichenfolge, int anwendungId) =>
        (string)(await LiesWertAsync(verbindungszeichenfolge, $"SELECT Name FROM dbo.Anwendung WHERE Id = {anwendungId};"))!;

    public static async Task SetzeDirektAsync(string verbindungszeichenfolge, string sql)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        await befehl.ExecuteNonQueryAsync();
    }

    private static async Task<object?> LiesWertAsync(string verbindungszeichenfolge, string sql)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        return await befehl.ExecuteScalarAsync();
    }
}
