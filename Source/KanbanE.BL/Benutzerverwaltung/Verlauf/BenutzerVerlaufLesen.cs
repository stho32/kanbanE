using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Verzeichnis;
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

        var zeilen = await verlauf.LiesAsync(kuerzel, hoechstens.Value, ct);
        if (zeilen is null)
        {
            return new Verlaufsergebnis.Unbekannt();
        }

        return new Verlaufsergebnis.VerlaufGeliefert(BildeEintraege(zeilen));
    }

    private static Verlaufseintraege BildeEintraege(Benutzerverlaufszeilen zeilen)
    {
        var eintraege = new List<Verlaufseintrag>(zeilen.Zeilenanzahl);
        foreach (var zeile in zeilen)
        {
            eintraege.Add(BildeEintrag(zeile));
        }

        return new Verlaufseintraege(eintraege, new Lesemass(zeilen.Abfragen, zeilen.GelieferteZeilen));
    }

    // Der Wert eines Kürzelwechsels trägt nur Ids des Registers: sie erscheinen nie als Zahl, der Eintrag nennt das alte und das neue Kürzel.
    private static Verlaufseintrag BildeEintrag(Benutzerverlaufszeile zeile)
    {
        if (zeile.AltesKuerzel is string alt && zeile.NeuesKuerzel is string neu)
        {
            return new Verlaufseintrag(zeile.Zeitpunkt, zeile.Art, HandelnderAus(zeile), Verlaufszusatz.Keiner, new Verlaufskuerzelwechsel(alt, neu));
        }

        return new Verlaufseintrag(zeile.Zeitpunkt, zeile.Art, HandelnderAus(zeile), Verlaufszusatz.NurZahlenAus(zeile.NeuerWert));
    }

    private static Verlaufshandelnder? HandelnderAus(Benutzerverlaufszeile zeile)
    {
        if (zeile.HandelnderKuerzel is null || zeile.HandelnderName is null)
        {
            return null;
        }

        return new Verlaufshandelnder(zeile.HandelnderKuerzel, zeile.HandelnderName);
    }
}
