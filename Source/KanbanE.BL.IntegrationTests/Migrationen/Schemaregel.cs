using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Migrationen;

// Architekturtest der Verweisregel (ADR-0049 Festlegung 4): in der Datenbank verweist nichts über ein Kürzel,
// einen Slug oder einen anderen fachlichen Schlüssel; Fremdschlüssel zeigen auf den Surrogat-Primärschlüssel.
internal static class Schemaregel
{
    // Befristet bis zur genannten Karte; fällt die Ausnahme dort nicht weg, wird die Regel rot (Ausnahme ohne Befund).
    private static readonly IReadOnlyList<string> Ausnahmen =
    [
        // #110 I0110 Signale setzen und zurücknehmen
        "pk-fachlich:Signal.Schluessel",
        // #101 I0101 Felder der Aufgabe bearbeiten
        "pk-fachlich:Klassenvorgabe.Schluessel"
    ];

    private const string LiesBefunde = """
        SELECT CONCAT('fk-nicht-auf-pk:', fk.name) AS Befund
          FROM sys.foreign_keys fk
          JOIN sys.indexes      ziel ON ziel.object_id = fk.referenced_object_id
                                    AND ziel.index_id = fk.key_index_id
         WHERE ziel.is_primary_key = 0

         UNION ALL

        SELECT CONCAT('fk-spalte-fachlich:', OBJECT_NAME(fkc.parent_object_id), '.', c.name)
          FROM sys.foreign_key_columns fkc
          JOIN sys.columns             c ON c.object_id = fkc.parent_object_id
                                        AND c.column_id = fkc.parent_column_id
         WHERE LOWER(c.name) LIKE N'%kuerzel%'
            OR LOWER(c.name) LIKE N'%slug%'
            OR LOWER(c.name) LIKE N'%schluessel%'
            OR LOWER(c.name) LIKE N'%kennung%'

         UNION ALL

        SELECT CONCAT('pk-fachlich:', OBJECT_NAME(i.object_id), '.', c.name)
          FROM sys.indexes       i
          JOIN sys.index_columns ic ON ic.object_id = i.object_id
                                   AND ic.index_id = i.index_id
          JOIN sys.columns       c ON c.object_id = ic.object_id
                                  AND c.column_id = ic.column_id
         WHERE i.is_primary_key = 1
           AND OBJECTPROPERTY(i.object_id, 'IsMSShipped') = 0
           AND (
                   LOWER(c.name) LIKE N'%kuerzel%'
                OR LOWER(c.name) LIKE N'%slug%'
                OR LOWER(c.name) LIKE N'%schluessel%'
               )

         UNION ALL

        SELECT DISTINCT CONCAT('fk-ziel-fachlich:', fk.name)
          FROM sys.foreign_keys        fk
          JOIN sys.indexes             ziel ON ziel.object_id = fk.referenced_object_id
                                           AND ziel.index_id = fk.key_index_id
          JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id
          JOIN sys.columns             c ON c.object_id = fkc.referenced_object_id
                                        AND c.column_id = fkc.referenced_column_id
         WHERE ziel.is_primary_key = 1
           AND TYPE_NAME(c.system_type_id) NOT IN ('tinyint', 'smallint', 'int', 'bigint', 'uniqueidentifier');
        """;

    public static async Task<List<string>> BefundeAsync(string verbindungszeichenfolge)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = LiesBefunde;
        await using var leser = await befehl.ExecuteReaderAsync();
        var befunde = new List<string>();
        while (await leser.ReadAsync())
        {
            befunde.Add(leser.GetString(0));
        }

        befunde.Sort(StringComparer.Ordinal);
        return befunde;
    }

    public static async Task<List<string>> VerstoesseAsync(string verbindungszeichenfolge)
    {
        var befunde = await BefundeAsync(verbindungszeichenfolge);
        return Bewerte(befunde);
    }

    private static List<string> Bewerte(List<string> befunde)
    {
        var verstoesse = new List<string>();
        foreach (var befund in befunde)
        {
            var istBefristeteAusnahme = Ausnahmen.Contains(befund, StringComparer.Ordinal);
            if (!istBefristeteAusnahme)
            {
                verstoesse.Add(befund);
            }
        }

        foreach (var ausnahme in Ausnahmen)
        {
            var hatAusnahmeNochIhrenBefund = befunde.Contains(ausnahme, StringComparer.Ordinal);
            if (!hatAusnahmeNochIhrenBefund)
            {
                verstoesse.Add("ausnahme-ohne-befund:" + ausnahme);
            }
        }

        return verstoesse;
    }
}
