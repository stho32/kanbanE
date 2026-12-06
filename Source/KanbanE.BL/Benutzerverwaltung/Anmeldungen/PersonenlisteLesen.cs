using KanbanE.BL.Benutzer;
using KanbanE.BL.Personen.Verzeichnis;

namespace KanbanE.BL.Benutzerverwaltung.Anmeldungen;

// Lese-Integration der Seite „Benutzer“ (ADR-0043: Benutzerverwaltung kennt Personen, nicht umgekehrt): die Personenliste, bei Recht dazu die Anmeldungen der Seite.
public sealed class PersonenlisteLesen(PersonenLesen personen, IAnmeldungsverzeichnis anmeldungen)
{
    public async Task<Personenlistenergebnis> AusfuehrenAsync(AngemeldeterBenutzer aufrufer, Lesewert q, Lesewert art, Lesewert filter, Lesewert seite,
        Lesewert proSeite, CancellationToken ct)
    {
        // Eine Entscheidung je Aufruf: Suchbereich, Abfrage der Anmeldungen und Zuschnitt der Antwort folgen derselben.
        var darfAnmeldungenSehen = Instanzrecht.DarfAnmeldungenSehen(aufrufer);
        var gelesen = await personen.AusfuehrenAsync(q, art, filter, seite, proSeite, SuchbereichFuer(darfAnmeldungenSehen), ct);
        switch (gelesen)
        {
            case Personenleseergebnis.Abgewiesen abgewiesen:
                return new Personenlistenergebnis.Abgewiesen(abgewiesen.Grund);
            case Personenleseergebnis.Gelesen personenseite when !darfAnmeldungenSehen:
                return new Personenlistenergebnis.Oeffentlich(personenseite.Seite, personenseite.Form, personenseite.Seite.Lesezaehlung);
            case Personenleseergebnis.Gelesen personenseite:
                return await ErgaenzeUmAnmeldungenAsync(personenseite, ct);
            default:
                throw new InvalidOperationException("Der Ausgang des Lesens der Personen ist unbekannt.");
        }
    }

    private static Suchbereich SuchbereichFuer(bool darfAnmeldungenSehen)
    {
        if (darfAnmeldungenSehen)
        {
            return Suchbereich.NameKuerzelUndAnmeldename;
        }

        return Suchbereich.NameUndKuerzel;
    }

    private async Task<Personenlistenergebnis> ErgaenzeUmAnmeldungenAsync(Personenleseergebnis.Gelesen personenseite, CancellationToken ct)
    {
        var seite = personenseite.Seite;
        var hatZeilen = seite.Zeilenanzahl > 0;
        if (!hatZeilen)
        {
            return new Personenlistenergebnis.MitAnmeldungen(seite, personenseite.Form, [], seite.Lesezaehlung);
        }

        var gelesen = await anmeldungen.LiesAsync(seite.PersonIds, ct);
        var jeZeile = seite.PersonIds.Select(gelesen.Von).ToList();
        var lesezaehlung = new Lesezaehlung(seite.Lesezaehlung.Abfragen + gelesen.Lesezaehlung.Abfragen,
            seite.Lesezaehlung.GelieferteZeilen + gelesen.Lesezaehlung.GelieferteZeilen);
        return new Personenlistenergebnis.MitAnmeldungen(seite, personenseite.Form, jeZeile, lesezaehlung);
    }
}
