using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.Boards.Rechte;

namespace KanbanE.BL.Aufgaben.Reservierung;

// Interactor der Liste der Reservierungen eines Boards (R00165 F0151, ADR-0119, A00177): Leseform (400) vor Sicht (404 wie für ein unbekanntes Board) vor der Liste; ein reiner Leser,
// kein Ereignis, keine Historie, keine Sperre. Wer das Board sieht, sieht alle seine lebenden Reservierungen (Mensch wie Agent, eingeladen eingeschlossen); die Kennung der Instanz ist
// Anzeige, nie Berechtigung. „Jetzt“ kommt nur aus dem TimeProvider.
public sealed class BoardReservierungenLesen(string verbindung, TimeProvider uhr)
{
    private readonly RechteRepository _rechte = new(verbindung);
    private readonly BoardReservierungenRepository _reservierungen = new(verbindung);

    public async Task<Boardreservierungsergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, string slug, Abfragewert nach, Abfragewert limit,
        CancellationToken ct = default)
    {
        var form = Leseformpruefung.PruefeReservierungen(nach, limit);
        if (form is LeseformUngueltig ungueltig)
        {
            return new Boardreservierungsergebnis.FalscheLeseform(ungueltig.Grund);
        }

        var board = await _rechte.FindeSichtbaresAsync(benutzer, slug, ct);
        if (board is null)
        {
            return new Boardreservierungsergebnis.NichtGefunden();
        }

        var leseform = (Reservierungsleseform)form;
        var (anzahl, zeilen, weiter, gelieferteZeilen) = await _reservierungen.LiesAsync(benutzer, board.Id, leseform, uhr.GetUtcNow(), ct);
        return new Boardreservierungsergebnis.Gefunden(board.Id, leseform, anzahl, zeilen, weiter, gelieferteZeilen);
    }
}
