using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal static class Loeschbestand
{
    public static async Task LassSitzungenAblaufenAsync(string verbindungszeichenfolge, string kuerzel)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            UPDATE s
               SET Ablauf = DATEADD(SECOND, -1, SYSDATETIMEOFFSET())
              FROM dbo.Sitzung s
              JOIN dbo.Benutzer b ON b.Id = s.BenutzerId
              JOIN dbo.Person p ON p.Id = b.PersonId
             WHERE p.Kuerzel = @Kuerzel;
            """;
        befehl.Parameters.AddWithValue("@Kuerzel", kuerzel);
        Assert.That(await befehl.ExecuteNonQueryAsync(), Is.EqualTo(1));
    }

    public static async Task<string> BestandOhneLoeschauditAsync(string verbindungszeichenfolge)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            SELECT CONCAT(
               (SELECT Id, Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId,
                       ArchiviertAm, ArchiviertVonBenutzerId
                  FROM dbo.Board
                 ORDER BY Id
                   FOR JSON PATH, INCLUDE_NULL_VALUES), '|',
               (SELECT BoardId, SpalteId, Position, AufgabeId
                  FROM dbo.Platz
                 ORDER BY BoardId, SpalteId, Position
                   FOR JSON PATH), '|',
               (SELECT BoardId, BenutzerId, Stufe, StufeSeit
                  FROM dbo.BoardRecht
                 ORDER BY BoardId, BenutzerId
                   FOR JSON PATH, INCLUDE_NULL_VALUES), '|',
               (SELECT Id, BoardId, Name, Position, AngelegtAm, AngelegtVonBenutzerId,
                       GeaendertAm, GeaendertVonBenutzerId, EntferntAm
                  FROM dbo.Spalte
                 ORDER BY Id
                   FOR JSON PATH, INCLUDE_NULL_VALUES), '|',
               (SELECT BoardId, Text, Version, GeaendertAm, GeaendertVonBenutzerId, GeaendertVonPersonId
                  FROM dbo.BoardInfo
                 ORDER BY BoardId
                   FOR JSON PATH, INCLUDE_NULL_VALUES), '|',
               (SELECT BenutzerId, BoardId, ZuletztAm
                  FROM dbo.BoardNutzung
                 ORDER BY BenutzerId, BoardId
                   FOR JSON PATH), '|',
               (SELECT Id, NummernkreisId, Nummer, Titel, AngelegtAm, AngelegtVonBenutzerId,
                       GeaendertAm, GeaendertVonBenutzerId, Version
                  FROM dbo.Aufgabe
                 ORDER BY Id
                   FOR JSON PATH, INCLUDE_NULL_VALUES), '|',
               (SELECT Id, Art, Kennung, Letzte
                  FROM dbo.Nummernkreis
                 ORDER BY Id
                   FOR JSON PATH));
            """;
        var bestand = await befehl.ExecuteScalarAsync();
        return (string)bestand!;
    }

    public static async Task<string[]> HistorieAsync(string verbindungszeichenfolge)
    {
        await using var verbindung = new SqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            SELECT CONCAT('Board:', Nr, '|', Art, '|', BoardId, '|', BenutzerId, '|', PersonId,
                          '|', Zeitpunkt, '|', GeschriebenAm, '|', Nachgetragen, '|', AlterWert, '|', NeuerWert)
              FROM dbo.BoardEreignis
             UNION ALL
            SELECT CONCAT('Aufgabe:', Nr, '|', Art, '|', AufgabeId, '|', BoardId, '|', BenutzerId, '|', PersonId,
                          '|', Zeitpunkt, '|', GeschriebenAm, '|', Nachgetragen, '|', AlterWert, '|', NeuerWert)
              FROM dbo.AufgabeEreignis
             UNION ALL
            SELECT CONCAT('Wechsel:', Nr, '|', AufgabeId, '|', BoardId, '|', BenutzerId, '|', PersonId,
                          '|', Zeitpunkt, '|', GeschriebenAm, '|', Nachgetragen, '|', VonSpalteId, '|', NachSpalteId)
              FROM dbo.Spaltenwechsel
             ORDER BY 1;
            """;
        await using var leser = await befehl.ExecuteReaderAsync();
        var historie = new List<string>();
        while (await leser.ReadAsync())
        {
            historie.Add(leser.GetString(0));
        }

        return [.. historie];
    }
}
