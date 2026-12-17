using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte;

namespace KanbanE.BL.Boards.Ansicht;

// „Jetzt“ für die Frist der Reservierungen an den Karten kommt aus dem TimeProvider (ADR-0119); ohne Angabe die Systemuhr.
public sealed class BoardAnsehen(string verbindung, TimeProvider? uhr = null)
{
    private readonly RechteRepository _rechte = new(verbindung);
    private readonly BoardleseRepository _boards = new(verbindung, uhr);

    public async Task<Boardleseergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, string slug, Abfragewert kartenProSpalte,
        CancellationToken ct = default)
    {
        var form = Leseformpruefung.PruefeBoardlesen(kartenProSpalte);
        if (form is LeseformUngueltig ungueltig)
        {
            return new Boardleseergebnis.FalscheLeseform(ungueltig.Grund);
        }

        var board = await _rechte.FindeSichtbaresAsync(benutzer, slug, ct);
        if (board is null)
        {
            return new Boardleseergebnis.NichtGefunden();
        }

        var leseform = (Boardleseform)form;
        var (spalten, gelieferteZeilen, abfragen) = await _boards.LiesSpaltenAsync(benutzer, board.Id, leseform, ct);
        var sicht = new Boardsicht(board.Id, board.Slug, board.Titel, board.Recht, board.Nummernkreis, spalten);
        return new Boardleseergebnis.Gefunden(sicht, leseform, gelieferteZeilen, abfragen);
    }
}
