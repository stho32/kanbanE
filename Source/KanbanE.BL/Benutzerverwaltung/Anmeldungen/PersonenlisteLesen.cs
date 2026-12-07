using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Personen.Verzeichnis;

namespace KanbanE.BL.Benutzerverwaltung.Anmeldungen;

// Lese-Integration der Seite „Benutzer“ (ADR-0043: Benutzerverwaltung kennt Personen, nicht umgekehrt): die Personenliste, bei Recht dazu die Anmeldungen der Seite.
public sealed class PersonenlisteLesen(PersonenLesen personen, IAnmeldungsverzeichnis anmeldungen, IVerwaisteBoardsLeser verwaiste)
{
    public async Task<Personenlistenergebnis> AusfuehrenAsync(AngemeldeterBenutzer aufrufer, Abfragewert q, Abfragewert art, Abfragewert filter,
        Abfragewert seite, Abfragewert proSeite, CancellationToken ct)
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
        var verwaisteBoards = await LiesVerwaisteDerGeloeschtenAsync(gelesen, ct);
        var jeZeile = seite.PersonIds.Select(personId => AnmeldungDerZeile(personId, gelesen, verwaisteBoards)).ToList();
        var lesezaehlung = new Lesezaehlung(seite.Lesezaehlung.Abfragen + gelesen.Lesezaehlung.Abfragen + verwaisteBoards.Lesezaehlung.Abfragen,
            seite.Lesezaehlung.GelieferteZeilen + gelesen.Lesezaehlung.GelieferteZeilen + verwaisteBoards.Lesezaehlung.GelieferteZeilen);
        return new Personenlistenergebnis.MitAnmeldungen(seite, personenseite.Form, jeZeile, lesezaehlung);
    }

    // Die Kennungen kommen aus derselben Abfrage wie der Zustand der Anmeldung; ohne Gelöschte auf der Seite gibt es nichts zu fragen.
    private async Task<VerwaisteBoardsJeBenutzer> LiesVerwaisteDerGeloeschtenAsync(Seitenanmeldungen anmeldungenDerSeite, CancellationToken ct)
    {
        var geloeschte = anmeldungenDerSeite.GeloeschteBenutzerIds;
        if (geloeschte.Count == 0)
        {
            return VerwaisteBoardsJeBenutzer.Keine;
        }

        return await verwaiste.LiesAsync(geloeschte, ct);
    }

    // Bei Gelöschten trägt die Anmeldung ihre verwaisten Boards (auch leer), bei allen anderen fehlen sie.
    private static Anmeldedaten? AnmeldungDerZeile(int personId, Seitenanmeldungen anmeldungenDerSeite, VerwaisteBoardsJeBenutzer verwaisteBoards)
    {
        var anmeldung = anmeldungenDerSeite.Von(personId);
        var benutzerId = anmeldungenDerSeite.GeloeschteBenutzerIdVon(personId);
        if (anmeldung is null || benutzerId is null)
        {
            return anmeldung;
        }

        return anmeldung with { VerwaisteBoards = verwaisteBoards.Von(benutzerId.Value) };
    }
}
