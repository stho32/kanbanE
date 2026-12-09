using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Nutzung;
using KanbanE.BL.Boards.Suche;

namespace KanbanE.BL.Boards.Ansicht;

public sealed class SichtbareBoardsLesen(string verbindung)
{
    private readonly BoardnutzungRepository _nutzungen = new(verbindung);
    private readonly BoardsSuchen _suche = new(verbindung);
    private readonly BoardarchivAnzahlRepository _archiv = new(verbindung);

    public async Task<Boardauswahlergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Abfragewert sortierung, Abfragewert seite,
        Abfragewert proSeite, Abfragewert q, CancellationToken ct = default)
    {
        var form = Leseformpruefung.PruefeBoardauswahl(sortierung, seite, proSeite, q);
        return form switch
        {
            LeseformUngueltig ungueltig => new Boardauswahlergebnis.FalscheLeseform(ungueltig.Grund),
            Suchform suchform => await SucheAsync(benutzer, suchform, ct),
            Boardauswahlform auswahlform => await LiesNutzungenAsync(benutzer, auswahlform, sortierung.Text == "zuletzt", ct),
            _ => throw new InvalidOperationException("Die Form der Boardauswahl ist unbekannt.")
        };
    }

    private async Task<Boardauswahlergebnis.Gefunden> SucheAsync(AngemeldeterBenutzer benutzer, Suchform form, CancellationToken ct)
    {
        var treffer = await _suche.AusfuehrenAsync(benutzer, form.Suchtext, form.Seite, form.ProSeite, ct);
        var eintraege = new List<Boardeintrag>();
        foreach (var board in treffer)
        {
            eintraege.Add(new Boardeintrag(board.Slug, board.Titel));
        }

        var auswahl = new Boardauswahl(eintraege, treffer.HatWeitere);
        return new Boardauswahlergebnis.Gefunden(auswahl, form, treffer.GelieferteZeilen);
    }

    private async Task<Boardauswahlergebnis.Gefunden> LiesNutzungenAsync(AngemeldeterBenutzer benutzer, Boardauswahlform form, bool nenntArchiv,
        CancellationToken ct)
    {
        var seiteDerNutzung = await _nutzungen.ZuletztBenutzteAsync(benutzer, form.Seite, form.ProSeite, ct);
        var eintraege = seiteDerNutzung.Zeilen.Select(zeile => new Boardeintrag(zeile.Slug, zeile.Titel));
        var auswahl = new Boardauswahl(eintraege, seiteDerNutzung.HatWeitere);
        int? archivierte = null;
        if (nenntArchiv)
        {
            archivierte = await ZaehleVerwaltbareArchivierteAsync(benutzer, ct);
        }

        return new Boardauswahlergebnis.Gefunden(auswahl, form, seiteDerNutzung.GelieferteZeilen, archivierte);
    }

    private Task<int> ZaehleVerwaltbareArchivierteAsync(AngemeldeterBenutzer benutzer, CancellationToken ct)
    {
        if (benutzer.Zugang != Zugangsart.Sitzung)
        {
            return Task.FromResult(0);
        }

        return _archiv.AnzahlAsync(benutzer, ct);
    }
}
