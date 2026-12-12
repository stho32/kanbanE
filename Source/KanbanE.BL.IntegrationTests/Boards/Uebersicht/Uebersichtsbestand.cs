using Microsoft.Data.SqlClient;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Uebersicht;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards.Uebersicht;

internal static class Uebersichtsbestand
{
    public static Task AnlegenAsync(Boardwelt welt, int zahl = 1000) => Datenbank.FuehreAusAsync(welt.Verbindung, $"""
        DECLARE @mi INT = {welt.Mi.Id}, @jb INT = {welt.Jb.Id}, @jetzt DATETIMEOFFSET = '20261209';
        INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte)
             SELECT TOP ({zahl}) 'eigen', CONCAT('board-', RIGHT(CONCAT('00000', ROW_NUMBER() OVER (ORDER BY a.object_id, b.object_id)), 5)), 0
               FROM sys.all_objects a
         CROSS JOIN sys.all_objects b
           ORDER BY a.object_id, b.object_id;
        INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte)
             VALUES ('eigen', 'altsystem', 0), ('eigen', 'fremdarchiv', 0), ('eigen', 'weg-aktiv', 0), ('eigen', 'weg-alt', 0);
        INSERT INTO dbo.Board (Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId,
                               GeaendertAm, GeaendertVonBenutzerId)
             SELECT k.Kennung, k.Kennung, k.Id, @jetzt, @mi, @jetzt, @mi
               FROM dbo.Nummernkreis k
           ORDER BY k.Kennung;
        UPDATE dbo.Board
           SET Titel = CONCAT('Geheim-7Q-', RIGHT(Slug, 5))
         WHERE Slug LIKE 'board-%' AND Slug > 'board-00040';
        UPDATE dbo.Board SET Titel = 'Altsystem' WHERE Slug = 'altsystem';
        UPDATE dbo.Board SET Titel = 'Bau' WHERE Slug IN ('board-00003', 'board-00007');
        UPDATE dbo.Board SET Titel = 'Anlage' WHERE Slug = 'board-00002';
        UPDATE dbo.Board SET ArchiviertAm = @jetzt, ArchiviertVonBenutzerId = @mi
         WHERE Slug IN ('altsystem', 'fremdarchiv', 'weg-alt');
        UPDATE dbo.Board SET GeloeschtAm = @jetzt WHERE Slug LIKE 'weg-%';
        INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe, StufeSeit)
             SELECT Id, @mi,
                    CASE
                        WHEN Slug BETWEEN 'board-00034' AND 'board-00040'
                        THEN 1
                        WHEN Slug BETWEEN 'board-00004' AND 'board-00033'
                        THEN 2
                        ELSE 3
                    END, @jetzt
               FROM dbo.Board
              WHERE Slug BETWEEN 'board-00001' AND 'board-00040' OR Slug = 'altsystem' OR Slug LIKE 'weg-%';
        INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe, StufeSeit)
             SELECT Id, @jb, 1, @jetzt FROM dbo.Board WHERE Slug IN ('board-00003', 'altsystem');
        INSERT INTO dbo.BoardNutzung (BenutzerId, BoardId, ZuletztAm)
             SELECT @mi, Id, '2026-12-10T10:00:00' FROM dbo.Board WHERE Slug IN ('board-00003', 'weg-aktiv');
        INSERT INTO dbo.BoardNutzung (BenutzerId, BoardId, ZuletztAm)
             SELECT @jb, Id, '2026-12-11T09:00:00' FROM dbo.Board WHERE Slug IN ('board-00003','board-00007');
        """);

    public static Task KartenAsync(Boardwelt welt, string slug, int anzahl) => Datenbank.FuehreAusAsync(welt.Verbindung, $"""
        DECLARE @mi INT = {welt.Mi.Id}, @jetzt DATETIMEOFFSET = SYSDATETIMEOFFSET();
        DECLARE @board INT = (SELECT Id FROM dbo.Board WHERE Slug = '{slug}');
        INSERT INTO dbo.Spalte (BoardId, Name, Position, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             VALUES (@board, 'Test', 1, @jetzt, @mi, @jetzt, @mi);
        DECLARE @spalte INT = SCOPE_IDENTITY();
        DECLARE @karten TABLE (Id UNIQUEIDENTIFIER);
        INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
             OUTPUT inserted.Id INTO @karten
             SELECT TOP ({anzahl}) NEWID(), 'Test', @jetzt, @mi, @jetzt, @mi
               FROM sys.all_objects a
         CROSS JOIN sys.all_objects b;
        INSERT INTO dbo.Platz (BoardId, SpalteId, Position, AufgabeId)
             SELECT @board, @spalte, ROW_NUMBER() OVER (ORDER BY Id), Id FROM @karten;
        """);
    // Unabhängig vom Seitenfenster: direkte Rechte, skalare Zählung und keine Produktionsfilter.
    public static async Task<List<Boarduebersichtszeile>> OrakelAsync(Boardwelt welt, AngemeldeterBenutzer wer, string zustand)
    {
        await using var verbindung = new SqlConnection(welt.Verbindung);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = $"""
            SELECT b.Slug, b.Titel, r.Stufe, k.Kennung, b.ArchiviertAm,
                   (SELECT COUNT(*) FROM dbo.Platz WHERE BoardId = b.Id),
                   (SELECT ZuletztAm FROM dbo.BoardNutzung WHERE BoardId = b.Id AND BenutzerId = {wer.Id})
              FROM dbo.Board b
              JOIN dbo.Nummernkreis k ON k.Id = b.StandardNummernkreisId
         LEFT JOIN dbo.BoardRecht r ON r.BoardId = b.Id AND r.BenutzerId = {wer.Id}
             WHERE b.GeloeschtAm IS NULL
          ORDER BY b.Titel COLLATE Latin1_General_100_CI_AI_SC, b.Id;
        """;
        var erwartet = new List<Boarduebersichtszeile>();
        await using var leser = await befehl.ExecuteReaderAsync();
        while (await leser.ReadAsync())
        {
            var archiv = !leser.IsDBNull(4);
            var stufe = leser.IsDBNull(2) ? 0 : leser.GetByte(2);
            if (archiv != (zustand == "archiviert") || !wer.IstSuperadmin && stufe < (archiv ? 3 : 1))
            {
                continue;
            }
            var rolle = wer.IstSuperadmin ? "administrator" : new[] { "", "eingeladen", "bearbeiten", "administrator" }[stufe];
            erwartet.Add(new(leser.GetString(0), leser.GetString(1), rolle, wer.IstSuperadmin && stufe < 3,
                leser.GetInt32(5), leser.GetString(3), leser.IsDBNull(6) ? null : leser.GetDateTimeOffset(6),
                archiv ? leser.GetDateTimeOffset(4) : null, archiv ? new("mi", "Mi") : null));
        }
        return erwartet;
    }
}
