using System.Text.Json;
using KanbanE.BL.Boards.Rechte.Verwaltung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Personen.Verzeichnis;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.Benutzerverwaltung;

// Verwaist ist ein Board für die Liste, solange es das Löschen verwaist hat (Ereignis benutzer.geloescht) und noch immer keinen
// Administrator hat (ADR-0043); eine Abfrage je Seite, gleich wie viele Gelöschte darauf stehen.
public sealed class VerwaisteBoardsRepository(string verbindungszeichenfolge) : IVerwaisteBoardsLeser
{
    private static readonly string LiesNochVerwaiste = $$"""
        SELECT g.Id, b.Id, b.Slug, b.Titel
          FROM OPENJSON(@BenutzerIds) WITH (Id INT '$') g
         CROSS APPLY (SELECT TOP (1) e.NeuerWert
                        FROM dbo.BenutzerEreignis e
                       WHERE e.BetroffenerBenutzerId = g.Id
                         AND e.Art                   = 'benutzer.geloescht'
                       ORDER BY e.Nr DESC) letztes
         CROSS APPLY OPENJSON(letztes.NeuerWert, '$.verwaisteBoardIds') WITH (BoardId INT '$') v
          JOIN dbo.Board b ON b.Id = v.BoardId
         WHERE {{Boardzustand.NichtGeloescht("b")}}
           AND NOT EXISTS (SELECT 1
                             FROM dbo.BoardRecht r
                            WHERE r.BoardId = b.Id
                              AND r.Stufe   = @Administrator)
         ORDER BY g.Id, b.Titel, b.Id;
        """;

    private readonly SqlZugriff _sql = new();

    public Task<VerwaisteBoardsJeBenutzer> LiesAsync(IReadOnlyCollection<int> geloeschteBenutzerIds, CancellationToken ct)
    {
        Abfrageparameter[] parameter =
        [
            new("@BenutzerIds", JsonSerializer.Serialize(geloeschteBenutzerIds)), new("@Administrator", (byte)Boards.Rechte.Boardstufe.Administrator)
        ];
        return _sql.MitVerbindungAsync(verbindungszeichenfolge, async sql =>
        {
            sql.ZaehleGelieferteZeilen();
            var zeilen = await sql.LiesAsync(LiesNochVerwaiste, parameter, LiesZuordnung, ct);
            return new VerwaisteBoardsJeBenutzer(zeilen, new Lesezaehlung(sql.GelieferteAbfragen(), sql.GelieferteZeilen()));
        }, ct);
    }

    private static (int BenutzerId, VerwaistesBoard Board) LiesZuordnung(SqlDataReader leser) =>
        (leser.GetInt32(0), new VerwaistesBoard(leser.GetInt32(1), leser.GetString(2), leser.GetString(3)));
}
