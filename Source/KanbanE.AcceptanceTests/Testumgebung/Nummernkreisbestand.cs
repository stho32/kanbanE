using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

// Liest den Bestand der Nummernkreise direkt aus der Datenbank, um zu belegen, dass eine Abweisung nichts geändert hat.
internal static class Nummernkreisbestand
{
    public static Task<string> ZustandAsync(string verbindung) => LiesAsync(verbindung, """
        SELECT CONCAT((SELECT STRING_AGG(CONCAT(Id, ':', Art, ':', Kennung, ':', Letzte), ',') WITHIN GROUP (ORDER BY Id) FROM dbo.Nummernkreis), '|',
                      (SELECT STRING_AGG(CONCAT(Slug, ':', StandardNummernkreisId), ',') WITHIN GROUP (ORDER BY Id) FROM dbo.Board), '|',
                      (SELECT COUNT(*) FROM dbo.BoardEreignis WHERE Art = 'board.nummernkreis-gesetzt'));
        """);

    public static Task<string> GlobaleAsync(string verbindung) => LiesAsync(verbindung, """
        SELECT ISNULL(STRING_AGG(Kennung, ',') WITHIN GROUP (ORDER BY Kennung), '')
          FROM dbo.Nummernkreis
         WHERE Art = 'global';
        """);

    public static Task<string> ZaehlerAsync(string verbindung, string praefix) => LiesAsync(verbindung,
        $"SELECT CAST(Letzte AS VARCHAR(20)) FROM dbo.Nummernkreis WHERE Art = 'global' AND Kennung = '{praefix}';");

    public static Task<string> EreignisseAsync(string verbindung, string slug) => LiesAsync(verbindung, $"""
        SELECT CAST(COUNT(*) AS VARCHAR(20))
          FROM dbo.BoardEreignis e
          JOIN dbo.Board b ON b.Id = e.BoardId
         WHERE b.Slug = '{slug}'
           AND e.Art = 'board.nummernkreis-gesetzt';
        """);

    // Weitere Boards ohne „ein“ oder „ver“ im Titel, damit die Suche nach „ein“ nur „Einkauf“ trifft (R00100 US-3).
    public static async Task LegeBoardsAnAsync(string verbindung, int anzahl)
    {
        await using var sqlVerbindung = new SqlConnection(verbindung);
        await sqlVerbindung.OpenAsync();
        await using var befehl = sqlVerbindung.CreateCommand();
        befehl.Parameters.AddWithValue("@Anzahl", anzahl);
        befehl.CommandText = """
            DECLARE @Benutzer INT = (SELECT TOP (1) Id FROM dbo.Benutzer WHERE IstSuperadmin = 1);
            DECLARE @Kreis INT;

            INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte)
                 VALUES ('eigen', 'fuellung', 0);
                SET @Kreis = SCOPE_IDENTITY();

            WITH zahlen AS
                 (
                     SELECT TOP (@Anzahl) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS i
                       FROM sys.all_objects a
                      CROSS JOIN sys.all_objects b
                 )
            INSERT INTO dbo.Board (Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT CONCAT('zeug-', RIGHT(CONCAT('0000', z.i), 4)), CONCAT(N'Zeug ', RIGHT(CONCAT('0000', z.i), 4)), @Kreis, SYSDATETIMEOFFSET(), @Benutzer, SYSDATETIMEOFFSET(), @Benutzer
                   FROM zahlen z;
            """;
        await befehl.ExecuteNonQueryAsync();
    }

    // Boards „Zeug 0001“ ff. gehören dem globalen Kreis `praefix`; sie stehen in der Liste nach „Einkauf“ und „Vertrieb“ (Sortierung nach Titel).
    public static async Task LegeBoardsImKreisAnAsync(string verbindung, string praefix, int anzahl)
    {
        await using var sqlVerbindung = new SqlConnection(verbindung);
        await sqlVerbindung.OpenAsync();
        await using var befehl = sqlVerbindung.CreateCommand();
        befehl.Parameters.AddWithValue("@Anzahl", anzahl);
        befehl.Parameters.AddWithValue("@Praefix", praefix);
        befehl.CommandText = """
            DECLARE @Benutzer INT = (SELECT TOP (1) Id FROM dbo.Benutzer WHERE IstSuperadmin = 1);
            DECLARE @Kreis INT = (SELECT Id FROM dbo.Nummernkreis WHERE Art = 'global' AND Kennung = @Praefix);

            DECLARE @zahlen TABLE (i INT);

            INSERT INTO @zahlen (i)
                 SELECT TOP (@Anzahl) ROW_NUMBER() OVER (ORDER BY (SELECT NULL))
                   FROM sys.all_objects a
                  CROSS JOIN sys.all_objects b;

            INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte)
                 SELECT 'eigen', CONCAT('zeug-', RIGHT(CONCAT('0000', z.i), 4)), 0
                   FROM @zahlen z;

            INSERT INTO dbo.Board (Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT CONCAT('zeug-', RIGHT(CONCAT('0000', z.i), 4)), CONCAT(N'Zeug ', RIGHT(CONCAT('0000', z.i), 4)), @Kreis, SYSDATETIMEOFFSET(), @Benutzer, SYSDATETIMEOFFSET(), @Benutzer
                   FROM @zahlen z;
            """;
        await befehl.ExecuteNonQueryAsync();
    }

    private static async Task<string> LiesAsync(string verbindung, string sql)
    {
        await using var sqlVerbindung = new SqlConnection(verbindung);
        await sqlVerbindung.OpenAsync();
        await using var befehl = sqlVerbindung.CreateCommand();
        befehl.CommandText = sql;
        return (string)(await befehl.ExecuteScalarAsync())!;
    }
}
