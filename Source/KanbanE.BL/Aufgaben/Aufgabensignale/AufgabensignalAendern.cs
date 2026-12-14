using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Signale;

namespace KanbanE.BL.Aufgaben.Aufgabensignale;

// Interactor der Interaction I0110 (A00099): erst Form, „eingebaut“ und beim Setzen „eingerichtet“ — nichts davon hängt von der Aufgabe
// ab, verrät also nichts —, dann in einer Transaktion Sichtbarkeit, Recht, „getragen“, Obergrenze und Schreiben; gemeldet wird erst
// nach dem Commit, je nicht gelöschtem Board der Aufgabe einmal und nur mit ihrer Kennung.
public sealed class AufgabensignalAendern
{
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Aufgabensignalhaken _haken;
    private readonly SignalAuskunft _signale;
    private readonly AufgabensignalTransaktion _transaktion;
    private readonly AufgabeLesen _lesen;

    public AufgabensignalAendern(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(verbindung, uhr, verteiler, Aufgabensignalhaken.Keine) { }

    internal AufgabensignalAendern(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler, Aufgabensignalhaken haken)
    {
        _uhr = uhr;
        _verteiler = verteiler;
        _haken = haken;
        _signale = new SignalAuskunft(new SignalRepository(verbindung));
        _transaktion = new AufgabensignalTransaktion(verbindung, haken);
        _lesen = new AufgabeLesen(verbindung, uhr);
    }

    public async Task<Aufgabensignalergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, string element,
        Aufgabensignalrichtung richtung, CancellationToken ct = default)
    {
        var form = Aufgabensignalpruefung.Pruefe(element);
        switch (form)
        {
            case Signalelementform.Ungueltig:
                return new Aufgabensignalergebnis.SchluesselUngueltig();
            case Signalelementform.Eingebaut:
                return new Aufgabensignalergebnis.SignalEingebaut();
            case Signalelementform.Schluessel:
                break;
            default:
                throw new InvalidOperationException("Unbekannte Form eines Signalelements.");
        }

        var signalId = await LoeseAufAsync(element, richtung, ct);
        var istBeimSetzenNichtEingerichtet = richtung == Aufgabensignalrichtung.Setzen && signalId is null;
        if (istBeimSetzenNichtEingerichtet)
        {
            return new Aufgabensignalergebnis.SignalUnbekannt();
        }

        if (_haken.NachDerAufloesung is not null)
        {
            await _haken.NachDerAufloesung(ct);
        }

        var schreibung = await _transaktion.SchreibeAsync(benutzer, kennung, signalId, richtung, _uhr.GetUtcNow(), ct);
        foreach (var meldung in schreibung.Meldungen)
        {
            await _verteiler.MeldenAsync(meldung);
        }

        return await BeantworteAsync(benutzer, kennung, schreibung.Ausgang, signalId, ct);
    }

    // Setzen braucht ein eingerichtetes Signal (ein entferntes ist unbekannt, Angriffsmatrix E3, E4); Zurücknehmen nimmt jede Identität,
    // auch die eines entfernten — ohne Identität trägt keine Aufgabe das Signal.
    private Task<int?> LoeseAufAsync(string schluessel, Aufgabensignalrichtung richtung, CancellationToken ct) => richtung switch
    {
        Aufgabensignalrichtung.Setzen => _signale.EingerichteteIdAsync(schluessel, ct),
        Aufgabensignalrichtung.Zuruecknehmen => _signale.IdAsync(schluessel, ct),
        _ => throw new ArgumentOutOfRangeException(nameof(richtung), richtung, "Unbekannte Richtung.")
    };

    private async Task<Aufgabensignalergebnis> BeantworteAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, Signalausgang ausgang,
        int? signalId, CancellationToken ct)
    {
        switch (ausgang)
        {
            case Signalausgang.NichtGefunden:
                return new Aufgabensignalergebnis.SignalOhneSichtbareAufgabe(kennung);
            case Signalausgang.OhneBearbeitungsrecht:
                return new Aufgabensignalergebnis.OhneBearbeitungsrecht(kennung);
            case Signalausgang.ZuViele:
                return new Aufgabensignalergebnis.ZuVieleSignale(kennung);
            case Signalausgang.Unveraendert:
            case Signalausgang.Geschrieben:
                break;
            default:
                throw new InvalidOperationException("Unbekannter Ausgang beim Schreiben eines Signals.");
        }

        var gelesen = await _lesen.AusfuehrenAsync(benutzer, kennung.Text, ct);
        if (gelesen is not Aufgabenleseergebnis.AufgabeGelesen bild)
        {
            return new Aufgabensignalergebnis.SignalOhneSichtbareAufgabe(kennung);
        }

        var istGeaendert = ausgang == Signalausgang.Geschrieben && signalId is not null;
        if (!istGeaendert)
        {
            return new Aufgabensignalergebnis.SignalUnveraendert(bild.Aufgabe);
        }

        return new Aufgabensignalergebnis.SignalGeaendert(bild.Aufgabe, signalId!.Value);
    }
}
