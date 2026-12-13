using System.Collections.Immutable;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Der ganze Fachstand der Test-Datenbank: je Tabelle Zeilenzahl und Prüfsumme. Ausgenommen sind nur die Tabellen, die jeder Aufruf bewusst schreibt
// (Sitzung, Nutzungsvermerk des Keys, eigene Nutzungsmarke des Boards); der Rest ist „unverändert“ im Sinn der Angriffsmatrix I0089.
internal sealed class Datenbankstand(IReadOnlyDictionary<string, string> tabellen)
{
    public static readonly ImmutableArray<string> Ausnahmen = ["Sitzung", "ApiKey", "BoardNutzung"];

    public IReadOnlyDictionary<string, string> Tabellen => tabellen;

    public static async Task<Datenbankstand> LiesAsync(string verbindungszeichenfolge)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        var namen = new List<string>();
        await using (var abfrage = verbindung.CreateCommand())
        {
            abfrage.CommandText = "SELECT name FROM sys.tables ORDER BY name;";
            await using var leser = await abfrage.ExecuteReaderAsync();
            while (await leser.ReadAsync())
            {
                namen.Add(leser.GetString(0));
            }
        }

        var stand = new Dictionary<string, string>();
        foreach (var name in namen.Where(name => !Ausnahmen.Contains(name)))
        {
            await using var befehl = verbindung.CreateCommand();
            befehl.CommandText = $"SELECT CONCAT(COUNT(*), '|', ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0)) FROM dbo.[{name}];";
            stand[name] = (string)(await befehl.ExecuteScalarAsync())!;
        }

        return new Datenbankstand(stand);
    }

    public IReadOnlyList<string> Abweichungen(Datenbankstand nachher) =>
        tabellen.Where(tabelle => !nachher.Tabellen.TryGetValue(tabelle.Key, out var wert) || wert != tabelle.Value).Select(tabelle => tabelle.Key).ToList();
}
