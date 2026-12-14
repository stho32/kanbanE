using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Personen;

namespace KanbanE.BL.Aufgaben.Zustaendige;

// Interactor der Interaction I0106 (A00099): erst die Form des Kürzels — sie hängt nicht von der Aufgabe ab, verrät also nichts —, dann in
// einer Transaktion Sichtbarkeit, Recht, Auflösen, Regeln und Schreiben; gemeldet wird erst nach dem Commit, je nicht gelöschtem Board der
// Aufgabe einmal und nur mit ihrer Kennung.
public sealed class AufgabeZustaendigeAendern
{
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly ZustaendigeTransaktion _transaktion;
    private readonly AufgabeLesen _lesen;

    public AufgabeZustaendigeAendern(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(verbindung, uhr, verteiler, Zustaendigenhaken.Keine) { }

    internal AufgabeZustaendigeAendern(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler, Zustaendigenhaken haken)
    {
        _uhr = uhr;
        _verteiler = verteiler;
        _transaktion = new ZustaendigeTransaktion(verbindung, haken);
        _lesen = new AufgabeLesen(verbindung, uhr);
    }

    public async Task<Zustaendigenergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, string kuerzel,
        Zustaendigenrichtung richtung, CancellationToken ct = default)
    {
        var hatKeineKuerzelform = !Kuerzelregel.IstGueltig(kuerzel);
        if (hatKeineKuerzelform)
        {
            return new Zustaendigenergebnis.KuerzelUngueltig();
        }

        var schreibung = await _transaktion.SchreibeAsync(benutzer, kennung, kuerzel, richtung, _uhr.GetUtcNow(), ct);
        foreach (var meldung in schreibung.Meldungen)
        {
            await _verteiler.MeldenAsync(meldung);
        }

        return await BeantworteAsync(benutzer, kennung, schreibung, ct);
    }

    private async Task<Zustaendigenergebnis> BeantworteAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, Zustaendigenschreibung schreibung,
        CancellationToken ct)
    {
        switch (schreibung.Ausgang)
        {
            case Zustaendigenausgang.NichtGefunden:
                return new Zustaendigenergebnis.ZustaendigeOhneSichtbareAufgabe(kennung);
            case Zustaendigenausgang.OhneBearbeitungsrecht:
                return new Zustaendigenergebnis.OhneBearbeitungsrecht(kennung);
            case Zustaendigenausgang.PersonUnbekannt:
                return new Zustaendigenergebnis.PersonUnbekannt(kennung);
            case Zustaendigenausgang.PersonStillgelegt:
                return new Zustaendigenergebnis.PersonStillgelegt(kennung);
            case Zustaendigenausgang.ZuViele:
                return new Zustaendigenergebnis.ZuVieleZustaendige(kennung);
            case Zustaendigenausgang.Unveraendert:
            case Zustaendigenausgang.Geschrieben:
                break;
            default:
                throw new InvalidOperationException("Unbekannter Ausgang beim Ändern der Zuständigen.");
        }

        var gelesen = await _lesen.AusfuehrenAsync(benutzer, kennung.Text, ct);
        if (gelesen is not Aufgabenleseergebnis.AufgabeGelesen bild)
        {
            return new Zustaendigenergebnis.ZustaendigeOhneSichtbareAufgabe(kennung);
        }

        if (schreibung.Ausgang == Zustaendigenausgang.Geschrieben && schreibung.PersonId is int personId)
        {
            return new Zustaendigenergebnis.ZustaendigeGeaendert(bild.Aufgabe, personId);
        }

        return new Zustaendigenergebnis.ZustaendigeUnveraendert(bild.Aufgabe);
    }
}
