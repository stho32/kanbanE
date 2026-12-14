using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Aufgabenherkunft;

// Interactor der Interaction I0108 (A00099): erst Form und Register — beides hängt nicht von der Aufgabe ab, verrät also nichts —, dann in
// einer Transaktion Sichtbarkeit, Recht, „vorhanden“, Obergrenze und Schreiben; gemeldet wird erst nach dem Commit, je nicht gelöschtem
// Board der Aufgabe einmal und nur mit ihrer Kennung.
public sealed class AufgabenherkunftAendern
{
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Aufgabenherkunftshaken _haken;
    private readonly Anwendungsauskunft _register;
    private readonly AufgabenherkunftTransaktion _transaktion;
    private readonly AufgabeLesen _lesen;

    public AufgabenherkunftAendern(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(verbindung, uhr, verteiler, Aufgabenherkunftshaken.Keine) { }

    internal AufgabenherkunftAendern(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler, Aufgabenherkunftshaken haken)
    {
        _uhr = uhr;
        _verteiler = verteiler;
        _haken = haken;
        _register = new Anwendungsauskunft(new AnwendungRepository(verbindung));
        _transaktion = new AufgabenherkunftTransaktion(verbindung, haken);
        _lesen = new AufgabeLesen(verbindung, uhr);
    }

    public async Task<Aufgabenherkunftsergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, string element,
        Aufgabenherkunftsrichtung richtung, CancellationToken ct = default)
    {
        var angabe = Aufgabenherkunftspruefung.Pruefe(element);
        if (angabe is null)
        {
            return new Aufgabenherkunftsergebnis.HerkunftUngueltig();
        }

        var anwendungId = await _register.IdFuerKuerzelAsync(angabe.Kuerzel, ct);
        if (anwendungId is not int id)
        {
            return new Aufgabenherkunftsergebnis.AnwendungUnbekannt();
        }

        if (_haken.NachDerAufloesung is not null)
        {
            await _haken.NachDerAufloesung(ct);
        }

        var schreibung = await _transaktion.SchreibeAsync(benutzer, kennung, id, angabe.Verweis, richtung, _uhr.GetUtcNow(), ct);
        foreach (var meldung in schreibung.Meldungen)
        {
            await _verteiler.MeldenAsync(meldung);
        }

        return await BeantworteAsync(benutzer, kennung, schreibung.Ausgang, id, angabe.Verweis, ct);
    }

    private async Task<Aufgabenherkunftsergebnis> BeantworteAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, Herkunftsausgang ausgang,
        int anwendungId, string verweis, CancellationToken ct)
    {
        switch (ausgang)
        {
            case Herkunftsausgang.NichtGefunden:
                return new Aufgabenherkunftsergebnis.HerkunftOhneSichtbareAufgabe(kennung);
            case Herkunftsausgang.OhneBearbeitungsrecht:
                return new Aufgabenherkunftsergebnis.OhneBearbeitungsrecht(kennung);
            case Herkunftsausgang.AnwendungUnbekannt:
                return new Aufgabenherkunftsergebnis.AnwendungUnbekannt();
            case Herkunftsausgang.ZuViele:
                return new Aufgabenherkunftsergebnis.ZuVieleHerkuenfte(kennung);
            case Herkunftsausgang.Unveraendert:
            case Herkunftsausgang.Geschrieben:
                break;
            default:
                throw new InvalidOperationException("Unbekannter Ausgang beim Schreiben einer Herkunft.");
        }

        var gelesen = await _lesen.AusfuehrenAsync(benutzer, kennung.Text, ct);
        if (gelesen is not Aufgabenleseergebnis.AufgabeGelesen bild)
        {
            return new Aufgabenherkunftsergebnis.HerkunftOhneSichtbareAufgabe(kennung);
        }

        if (ausgang == Herkunftsausgang.Unveraendert)
        {
            return new Aufgabenherkunftsergebnis.HerkunftUnveraendert(bild.Aufgabe);
        }

        return new Aufgabenherkunftsergebnis.HerkunftGeaendert(bild.Aufgabe, anwendungId, verweis.EnumerateRunes().Count());
    }
}
