using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte;

namespace KanbanE.BL.Boards.Ansicht;

public sealed class KartenSeiteLesen(string verbindung, TimeProvider? uhr = null)
{
    private readonly RechteRepository _rechte = new(verbindung);
    private readonly BoardleseRepository _boards = new(verbindung, uhr);

    public async Task<Kartenseitenergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, string slug, string spalte, Abfragewert nach,
        Abfragewert limit, CancellationToken ct = default)
    {
        var nummer = Spaltennummer.Lies(spalte);
        var istSpalteFormfehler = nummer is null;
        if (istSpalteFormfehler)
        {
            return new Kartenseitenergebnis.FalscheLeseform(Leseformgrund.Spalte);
        }

        var spalteId = nummer!.Value;
        var form = Leseformpruefung.PruefeKartenseite(spalteId, nach, limit);
        if (form is LeseformUngueltig ungueltig)
        {
            return new Kartenseitenergebnis.FalscheLeseform(ungueltig.Grund);
        }

        var board = await _rechte.FindeSichtbaresAsync(benutzer, slug, ct);
        if (board is null)
        {
            return new Kartenseitenergebnis.NichtGefunden();
        }

        var seitenform = (Kartenseitenform)form;
        var (seite, gelieferteZeilen, _) = await _boards.LiesSeiteAsync(benutzer, board.Id, spalteId, seitenform, ct);
        if (seite is null)
        {
            return new Kartenseitenergebnis.NichtGefunden();
        }

        return new Kartenseitenergebnis.Gefunden(board.Id, spalteId, seitenform, seite, gelieferteZeilen);
    }
}
