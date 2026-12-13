using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Fever;

// Die eine Lesestelle der Fever-Einstellungen (ADR-0086 Entscheidung 4): wer wissen will, womit das Fever-Chart eines Boards rechnet — das Chart, das Portfolio, die Einrichtungsseite und der
// Lese-Weg —, fragt hier. Kein Bericht speichert eine Kopie der Werte. Eine einzige Anweisung: die Zeile (LEFT JOIN, fehlt sie, gelten die Vorgaben), die Vorgaben löst Feverstandard auf.
public sealed class Boardfever(string verbindung)
{
    private static readonly string LiesStand = $$"""
        SELECT f.Puffer, f.Perzentil, f.Wochentage, f.GelbVon, f.GelbBis, f.RotVon, f.RotBis, f.Aufloesung, f.Zieltermin
          FROM dbo.Board b
          LEFT JOIN dbo.BoardFever f ON f.BoardId = b.Id
         WHERE b.Id = @BoardId
           AND {{Boardzustand.Aktiv("b")}};
        """;

    private readonly SqlZugriff _sql = new();
    private readonly RechteRepository _rechte = new(verbindung);

    // null: das Board gibt es nicht. Das Recht, das Board zu sehen, prüft der Aufrufer.
    public async Task<Fevereinstellung?> LiesAsync(int boardId, CancellationToken ct = default)
    {
        var zeilen = await _sql.MitVerbindungAsync(verbindung, sql => sql.LiesAsync(LiesStand, [new("@BoardId", boardId)], BoardFeverRepository.LiesEineZeile, ct), ct);
        return Aufloesen(zeilen);
    }

    // Der Lese-Weg: sichtbar und aktiv genügt (eingeladen); ein archiviertes, gelöschtes oder nicht sichtbares Board ist dasselbe „unbekannt“.
    public async Task<Fevereinstellung?> LiesFuerAsync(AngemeldeterBenutzer benutzer, string slug, CancellationToken ct = default)
    {
        var board = await _rechte.FindeSichtbaresAsync(benutzer, slug, ct);
        var darfLesen = board is not null && RechteRepository.Darf(benutzer, board, Boardstufe.Eingeladen);
        if (!darfLesen || board is null)
        {
            return null;
        }

        return await LiesAsync(board.Id, ct);
    }

    internal static async Task<Fevereinstellung?> LiesAsync(SqlTransaktion tx, int boardId, CancellationToken ct)
    {
        var zeilen = await tx.LiesAsync(LiesStand, [new("@BoardId", boardId)], BoardFeverRepository.LiesEineZeile, ct);
        return Aufloesen(zeilen);
    }

    private static Fevereinstellung? Aufloesen(IReadOnlyList<Feverzeile> zeilen)
    {
        var zeile = zeilen.SingleOrDefault();
        if (zeile is null)
        {
            return null;
        }

        return Fevereinstellung.Aus(zeile);
    }
}
