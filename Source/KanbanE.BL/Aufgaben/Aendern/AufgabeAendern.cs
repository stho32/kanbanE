using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Aendern;

// Interactor der Interactions I0103 und I0101 (A00099): erst die Form, dann in einer Transaktion Sichtbarkeit, Recht, Stand, Klasse, Gleichheit
// und Schreiben; gemeldet wird erst nach dem Commit, je nicht gelöschtem Board der Aufgabe einmal und nur mit ihrer Kennung.
public sealed class AufgabeAendern
{
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly AufgabenaenderungTransaktion _aenderungen;
    private readonly AufgabeLesen _lesen;

    public AufgabeAendern(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler) : this(verbindung, uhr, verteiler, Aenderungshaken.Keine) { }

    internal AufgabeAendern(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler, Aenderungshaken haken)
    {
        _uhr = uhr;
        _verteiler = verteiler;
        _aenderungen = new AufgabenaenderungTransaktion(verbindung, haken);
        _lesen = new AufgabeLesen(verbindung, uhr);
    }

    public async Task<Aenderungsergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, Aenderungsanfrage anfrage,
        CancellationToken ct = default)
    {
        var form = Formpruefung.Pruefe(anfrage);
        if (form is Formergebnis.Formfehler abgewiesen)
        {
            return abgewiesen.Ergebnis;
        }

        var aenderung = ((Formergebnis.FormGeprueft)form).Aenderung;
        var schreibung = await _aenderungen.SchreibeAsync(benutzer, kennung, aenderung, anfrage.Version, _uhr.GetUtcNow(), ct);
        await MeldeAsync(schreibung);
        return await BeantworteAsync(benutzer, kennung, schreibung, ct);
    }

    private async Task MeldeAsync(Aufgabenschreibung schreibung)
    {
        foreach (var meldung in schreibung.Meldungen)
        {
            await _verteiler.MeldenAsync(meldung);
        }
    }

    private async Task<Aenderungsergebnis> BeantworteAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, Aufgabenschreibung schreibung,
        CancellationToken ct)
    {
        switch (schreibung.Ausgang)
        {
            case Schreibausgang.NichtGefunden:
                return new Aenderungsergebnis.AenderungOhneSichtbareAufgabe(kennung);
            case Schreibausgang.OhneBearbeitungsrecht:
                return new Aenderungsergebnis.OhneBearbeitungsrecht(kennung);
            case Schreibausgang.Veraltet:
                return new Aenderungsergebnis.StandVeraltet(kennung);
            case Schreibausgang.KlasseUnbekannt:
                return new Aenderungsergebnis.KlasseUnbekannt(kennung);
            case Schreibausgang.Unveraendert:
            case Schreibausgang.Geschrieben:
                break;
            default:
                throw new InvalidOperationException("Unbekannter Ausgang beim Schreiben einer Aufgabe.");
        }

        var gelesen = await _lesen.AusfuehrenAsync(benutzer, kennung.Text, ct);
        if (gelesen is not Aufgabenleseergebnis.AufgabeGelesen bild)
        {
            return new Aenderungsergebnis.AenderungOhneSichtbareAufgabe(kennung);
        }

        if (schreibung.Aenderungen is not { } aenderungen)
        {
            return new Aenderungsergebnis.AufgabeUnveraendert(bild.Aufgabe);
        }

        return new Aenderungsergebnis.AufgabeGeaendert(bild.Aufgabe, Aenderungsmessung.Miss(aenderungen));
    }
}
