using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Aendern;

// Interactor der Interaction I0103 (A00099): erst die Form, dann in einer Transaktion Sichtbarkeit, Recht, Stand, Gleichheit und
// Schreiben; gemeldet wird erst nach dem Commit, je nicht gelöschtem Board der Aufgabe einmal und nur mit ihrer Kennung.
public sealed class AufgabeAendern(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
{
    private readonly AufgabenaenderungRepository _aenderungen = new(verbindung);
    private readonly AufgabeLesen _lesen = new(verbindung);

    public async Task<Aenderungsergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, Aenderungsanfrage anfrage,
        CancellationToken ct = default)
    {
        Beschreibung? beschreibung = null;
        if (anfrage.Beschreibung is string rohtext)
        {
            var pruefung = Aufgabenbeschreibungspruefung.Pruefe(rohtext);
            if (pruefung is Beschreibungsergebnis.Ungueltig ungueltig)
            {
                return new Aenderungsergebnis.Ungueltig(ungueltig.Grund);
            }

            beschreibung = ((Beschreibungsergebnis.Gueltig)pruefung).Beschreibung;
        }

        var schreibung = await _aenderungen.SchreibeAsync(benutzer, kennung, beschreibung, anfrage.Version, uhr.GetUtcNow(), ct);
        await MeldeAsync(schreibung);
        return await BeantworteAsync(benutzer, kennung, schreibung, beschreibung, ct);
    }

    private async Task MeldeAsync(Aufgabenschreibung schreibung)
    {
        foreach (var meldung in schreibung.Meldungen)
        {
            await verteiler.MeldenAsync(meldung);
        }
    }

    private async Task<Aenderungsergebnis> BeantworteAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, Aufgabenschreibung schreibung,
        Beschreibung? beschreibung, CancellationToken ct)
    {
        switch (schreibung.Ausgang)
        {
            case Schreibausgang.NichtGefunden:
                return new Aenderungsergebnis.NichtGefunden(kennung);
            case Schreibausgang.OhneBearbeitungsrecht:
                return new Aenderungsergebnis.OhneBearbeitungsrecht(kennung);
            case Schreibausgang.Veraltet:
                return new Aenderungsergebnis.Veraltet(kennung);
            case Schreibausgang.Unveraendert:
            case Schreibausgang.Geschrieben:
                break;
            default:
                throw new InvalidOperationException("Unbekannter Ausgang beim Schreiben einer Aufgabe.");
        }

        var gelesen = await _lesen.AusfuehrenAsync(benutzer, kennung.Text, ct);
        if (gelesen is not Aufgabenleseergebnis.AufgabeGelesen bild)
        {
            return new Aenderungsergebnis.NichtGefunden(kennung);
        }

        if (schreibung.Ausgang == Schreibausgang.Unveraendert)
        {
            return new Aenderungsergebnis.Unveraendert(bild.Aufgabe);
        }

        return new Aenderungsergebnis.Geaendert(bild.Aufgabe, beschreibung!.Laenge);
    }
}
