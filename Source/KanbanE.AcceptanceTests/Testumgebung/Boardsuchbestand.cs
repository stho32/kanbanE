using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal static class Boardsuchbestand
{
    public const int SichtbareBoards = 40;
    public const int AlleBoards = 1000;

    public static string Slug(int nummer) => $"suchbestand-{nummer:D4}";

    public static string Titel(int nummer)
    {
        if (nummer <= SichtbareBoards)
        {
            return $"Freigabe {nummer:D4}";
        }

        return $"Geschützt {nummer:D4}";
    }

    public static async Task LegeAnAsync(string testverbindung, int mi, int jb)
    {
        await using var verbindung = new SqlConnection(testverbindung);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.Parameters.AddWithValue("@Mi", mi);
        befehl.Parameters.AddWithValue("@Jb", jb);
        befehl.Parameters.AddWithValue("@SichtbareBoards", SichtbareBoards);
        befehl.CommandText = """
            DECLARE @Zeit DATETIMEOFFSET = {ts '2026-11-29 14:00:00'};
            DECLARE @Kreis INT;

            INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte)
                 VALUES ('eigen', 'suchbestand', 0);
                SET @Kreis = SCOPE_IDENTITY();

            DECLARE @Ziffern TABLE (Zahl INT);
            INSERT INTO @Ziffern (Zahl)
                 VALUES (0), (1), (2), (3), (4), (5), (6), (7), (8), (9);

            INSERT INTO dbo.Board
                   (Slug, Titel, StandardNummernkreisId, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT CONCAT('suchbestand-', kennung.Text),
                        CONCAT(
                            CASE
                                WHEN nummer.Zahl <= @SichtbareBoards
                                THEN N'Freigabe '
                                ELSE N'Geschützt '
                            END, kennung.Text),
                        @Kreis, @Zeit, @Mi, @Zeit, @Mi
                   FROM @Ziffern h
                  CROSS JOIN @Ziffern z
                  CROSS JOIN @Ziffern e
                  CROSS APPLY (VALUES (h.Zahl * 100 + z.Zahl * 10 + e.Zahl + 1)) nummer(Zahl)
                  CROSS APPLY (VALUES (RIGHT(CONCAT('000', nummer.Zahl), 4))) kennung(Text);

            INSERT INTO dbo.Spalte
                   (BoardId, Name, Position, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT b.Id, s.Name, s.Position, @Zeit, @Mi, @Zeit, @Mi
                   FROM dbo.Board b
                  CROSS JOIN (VALUES (N'Zu erledigen', 1), (N'In Arbeit', 2), (N'Erledigt', 3)) s(Name, Position)
                  WHERE b.StandardNummernkreisId = @Kreis;

            INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe, StufeSeit)
                 SELECT b.Id, @Mi, nummer.Zahl % 3 + 1, @Zeit
                   FROM dbo.Board b
                  CROSS APPLY (VALUES (CONVERT(INT, RIGHT(b.Slug, 4)))) nummer(Zahl)
                  WHERE b.StandardNummernkreisId = @Kreis
                    AND nummer.Zahl <= @SichtbareBoards;

            INSERT INTO dbo.BoardRecht (BoardId, BenutzerId, Stufe, StufeSeit)
                 SELECT b.Id, @Jb, 1, @Zeit
                   FROM dbo.Board b
                  WHERE b.Slug = 'suchbestand-0041';

            INSERT INTO dbo.BoardNutzung (BoardId, BenutzerId, ZuletztAm)
                 SELECT b.Id, @Mi, DATEADD(MINUTE, nummer.Zahl, @Zeit)
                   FROM dbo.Board b
                  CROSS APPLY (VALUES (CONVERT(INT, RIGHT(b.Slug, 4)))) nummer(Zahl)
                  WHERE b.StandardNummernkreisId = @Kreis
                    AND nummer.Zahl <= 12;
            """;
        await befehl.ExecuteNonQueryAsync();
    }
}
