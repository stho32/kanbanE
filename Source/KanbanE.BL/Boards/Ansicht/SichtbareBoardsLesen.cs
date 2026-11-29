using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Nutzung;

namespace KanbanE.BL.Boards.Ansicht;

public sealed class SichtbareBoardsLesen(string verbindung)
{
    private readonly BoardnutzungRepository _nutzungen = new(verbindung);

    public async Task<Boardauswahlergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, string? sortierung, string? seite,
        string? proSeite, CancellationToken ct = default)
    {
        var form = Leseformpruefung.PruefeBoardauswahl(sortierung, seite, proSeite);
        if (form is LeseformUngueltig ungueltig)
        {
            return new Boardauswahlergebnis.FalscheLeseform(ungueltig.Grund);
        }

        var auswahlform = (Boardauswahlform)form;
        var seiteDerNutzung = await _nutzungen.ZuletztBenutzteAsync(benutzer, auswahlform.Seite, auswahlform.ProSeite, ct);
        var eintraege = seiteDerNutzung.Zeilen.Select(zeile => new Boardeintrag(zeile.Slug, zeile.Titel));
        var auswahl = new Boardauswahl(eintraege, seiteDerNutzung.HatWeitere);
        return new Boardauswahlergebnis.Gefunden(auswahl, auswahlform, seiteDerNutzung.GelieferteZeilen);
    }
}
