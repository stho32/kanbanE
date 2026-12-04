using System.Collections.Immutable;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Tabellen, die ein Zustandswechsel berührt oder nie berühren darf: Zeilenzahl und Prüfsumme je Tabelle (Angriffsmatrix I0134, „Zustand unverändert“),
// dazu das Ereignis der Person als Text mit Ids und die Art jeder Person.
internal static class Zustandsbestand
{
    private static readonly ImmutableArray<string> Tabellen =
        ["Person", "PersonEreignis", "AufgabeZustaendige", "Aufgabe", "Nummernkreis", "Benutzer", "Kuerzelregister"];

    public static async Task<IReadOnlyDictionary<string, string>> LiesAsync(string verbindungszeichenfolge)
    {
        var stand = new Dictionary<string, string>();
        foreach (var tabelle in Tabellen)
        {
            stand[tabelle] = await LiesWertAsync(verbindungszeichenfolge,
                $"SELECT CONCAT(COUNT(*), '|', ISNULL(CHECKSUM_AGG(BINARY_CHECKSUM(*)), 0)) FROM dbo.{tabelle};");
        }

        return stand;
    }

    // Je Wechsel eine Zeile „Kürzel|Art des Wechsels|Kürzel des Handelnden“, nach Nr geordnet (nur für Proben; die Tabelle selbst trägt Ids).
    public static Task<string> EreignisseAsync(string verbindungszeichenfolge) => LiesWertAsync(verbindungszeichenfolge, """
        SELECT ISNULL(STRING_AGG(CONCAT(p.Kuerzel, '|', e.Art, '|', hp.Kuerzel), ';') WITHIN GROUP (ORDER BY e.Nr), '')
          FROM dbo.PersonEreignis e
          JOIN dbo.Person         p ON p.Id = e.PersonId
          JOIN dbo.Benutzer       b ON b.Id = e.BenutzerId
          JOIN dbo.Person        hp ON hp.Id = b.PersonId;
        """);

    public static Task<string> SpaltenDerEreignistabelleAsync(string verbindungszeichenfolge) => LiesWertAsync(verbindungszeichenfolge, """
        SELECT STRING_AGG(CONCAT(c.name, ':', ty.name), ',') WITHIN GROUP (ORDER BY c.column_id)
          FROM sys.columns c
          JOIN sys.types   ty ON ty.user_type_id = c.user_type_id
         WHERE c.object_id = OBJECT_ID(N'dbo.PersonEreignis');
        """);

    public static Task<string> ZustandDerPersonAsync(string verbindungszeichenfolge, string kuerzel) => LiesWertAsync(verbindungszeichenfolge, $"""
        SELECT CONCAT(Kuerzel, '|', Name, '|', Art, '|', CASE WHEN StillgelegtAm IS NULL THEN 'aktiv' ELSE 'stillgelegt' END)
          FROM dbo.Person
         WHERE Kuerzel = N'{kuerzel}';
        """);

    private static async Task<string> LiesWertAsync(string verbindungszeichenfolge, string sql)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        return (string)(await befehl.ExecuteScalarAsync())!;
    }
}
