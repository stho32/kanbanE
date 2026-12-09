using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Boards.Archivierung;

internal sealed class ArchivierteBoardsRepository(string verbindung)
{
    private static readonly string LiesArchivierteSeite = $$"""
        WITH lesefenster AS
        (
            SELECT b.Id, b.Slug, b.Titel, b.ArchiviertAm, b.ArchiviertVonBenutzerId
                   {{Sichtbarkeitsfilter.QuelleArchivierteVerwaltbar}}
             ORDER BY b.ArchiviertAm DESC, b.Id DESC
            OFFSET @Ueberspringe ROWS FETCH NEXT @Fenstergroesse ROWS ONLY
        ), nummeriert AS
        (
            SELECT l.Id, l.Slug, l.Titel, l.ArchiviertAm, l.ArchiviertVonBenutzerId,
                   ROW_NUMBER() OVER (ORDER BY l.ArchiviertAm DESC, l.Id DESC) AS Position,
                   COUNT(*) OVER () AS Fenstereintraege
              FROM lesefenster l
        )
        SELECT n.Slug, n.Titel, n.ArchiviertAm, p.Kuerzel, p.Name, k.Karten, n.Fenstereintraege
          FROM nummeriert n
          JOIN dbo.Benutzer auskunft ON auskunft.Id = n.ArchiviertVonBenutzerId
          JOIN dbo.Person p ON p.Id = auskunft.PersonId
         CROSS APPLY
               (
                   SELECT COUNT(*) AS Karten
                     FROM dbo.Platz platz
                    WHERE platz.BoardId = n.Id
               ) k
         WHERE n.Position <= @ProSeite
         ORDER BY n.Position;
        """;

    private readonly SqlZugriff _sql = new();

    public async Task<ArchivierteBoardseite> LiesSeiteAsync(AngemeldeterBenutzer benutzer, int seite, int proSeite, CancellationToken ct)
    {
        var ueberspringe = (long)(seite - 1) * proSeite;
        Abfrageparameter[] parameter = [.. Sichtbarkeitsfilter.ArchivierteParameter(benutzer),
            new("@Ueberspringe", ueberspringe), new("@Fenstergroesse", proSeite + 1), new("@ProSeite", proSeite)];
        var zeilen = await _sql.MitVerbindungAsync(verbindung, sql => sql.LiesAsync(LiesArchivierteSeite, parameter, LiesZeile, ct), ct);
        var hatWeitere = zeilen.Count > 0 && zeilen[0].Fenstereintraege > proSeite;
        return new ArchivierteBoardseite(zeilen.Select(zeile => zeile.Board), hatWeitere);
    }

    private static (ArchiviertesBoard Board, int Fenstereintraege) LiesZeile(SqlDataReader leser)
    {
        var archiviertVon = new ArchivierendePerson(leser.GetString(3), leser.GetString(4));
        var board = new ArchiviertesBoard(leser.GetString(0), leser.GetString(1), leser.GetDateTimeOffset(2), archiviertVon, leser.GetInt32(5));
        return (board, leser.GetInt32(6));
    }
}
