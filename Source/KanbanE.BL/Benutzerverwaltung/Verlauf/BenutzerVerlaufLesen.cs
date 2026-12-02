using KanbanE.BL.Benutzer;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Benutzerverwaltung.Verlauf;

public sealed class BenutzerVerlaufLesen(BenutzerverlaufRepository verlauf)
{
    public async Task<Verlaufsergebnis> LiesAsync(AngemeldeterBenutzer aufrufer, string pfadwert, Abfragewert limit, CancellationToken ct = default)
    {
        var darfBenutzerVerwalten = Instanzrecht.DarfBenutzerVerwalten(aufrufer);
        if (!darfBenutzerVerwalten)
        {
            return new Verlaufsergebnis.OhneVerwaltungsrecht();
        }

        var hoechstens = Verlaufsgrenze.Pruefe(limit);
        if (hoechstens is null)
        {
            return new Verlaufsergebnis.LimitUngueltig();
        }

        var kuerzel = Zielkuerzel.Aus(pfadwert);
        if (kuerzel is null)
        {
            return new Verlaufsergebnis.Unbekannt();
        }

        var eintraege = await verlauf.LiesAsync(kuerzel, hoechstens.Value, ct);
        if (eintraege is null)
        {
            return new Verlaufsergebnis.Unbekannt();
        }

        return new Verlaufsergebnis.Gelesen(eintraege);
    }
}
