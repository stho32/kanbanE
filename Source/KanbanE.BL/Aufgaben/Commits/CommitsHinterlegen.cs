using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Commits;

// Interactor der Interaction I0122 (A00147): erst Körper, Form und Register — das hängt nicht von der Aufgabe ab, verrät also nichts —, dann in einer
// Transaktion Sichtbarkeit, Recht, Auswahl und Schreiben; gemeldet wird erst nach dem Commit, je nicht gelöschtem Board der Aufgabe einmal und nur mit
// ihrer Kennung. Antwort ist immer die Leseantwort, auch wenn nichts neu war.
public sealed class CommitsHinterlegen
{
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Commitshaken _haken;
    private readonly Anwendungsauskunft _register;
    private readonly CommitsTransaktion _transaktion;
    private readonly AufgabeLesen _lesen;

    public CommitsHinterlegen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(verbindung, uhr, verteiler, Commitshaken.Keine) { }

    internal CommitsHinterlegen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler, Commitshaken haken)
    {
        _uhr = uhr;
        _verteiler = verteiler;
        _haken = haken;
        _register = new Anwendungsauskunft(new AnwendungRepository(verbindung));
        _transaktion = new CommitsTransaktion(verbindung, haken);
        _lesen = new AufgabeLesen(verbindung, uhr);
    }

    public async Task<Commitsergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, byte[] koerper, CancellationToken ct = default)
    {
        var verweise = Commitanfrage.Lies(koerper);
        switch (verweise)
        {
            case Commitlesung.AnfrageUngueltig:
                return new Commitsergebnis.AnfrageUngueltig();
            case Commitlesung.CommitsUngueltig:
                return new Commitsergebnis.CommitsUngueltig();
            case Commitlesung.ZuViele:
                return new Commitsergebnis.ZuVieleImAufruf();
            case Commitlesung.Gelesen gelesen:
                return await HinterlegeAsync(benutzer, kennung, gelesen.Verweise, ct);
            default:
                throw new InvalidOperationException("Unbekannte Lesung beim Hinterlegen von Commit-Verweisen.");
        }
    }

    private async Task<Commitsergebnis> HinterlegeAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, IReadOnlyList<Commitverweis> verweise,
        CancellationToken ct)
    {
        var kuerzel = verweise.Select(verweis => verweis.Kuerzel).Distinct().ToList();
        var idJeKuerzel = await _register.IdsFuerKuerzelAsync(kuerzel, ct);
        var sindAlleKuerzelBekannt = kuerzel.All(idJeKuerzel.ContainsKey);
        if (!sindAlleKuerzelBekannt)
        {
            return new Commitsergebnis.AnwendungUnbekannt();
        }

        await RufeHakenAsync(_haken.NachDerAufloesung, ct);
        var aufruf = verweise.Select(verweis => new Commitzeile(idJeKuerzel[verweis.Kuerzel], verweis.Hash)).ToList();
        var schreibung = await _transaktion.SchreibeAsync(benutzer, kennung, aufruf, _uhr.GetUtcNow(), ct);
        foreach (var meldung in schreibung.Meldungen)
        {
            await _verteiler.MeldenAsync(meldung);
        }

        return await BeantworteAsync(benutzer, kennung, schreibung, aufruf.Count, ct);
    }

    private async Task<Commitsergebnis> BeantworteAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, Commitsschreibung schreibung, int angefragt,
        CancellationToken ct)
    {
        switch (schreibung.Ausgang)
        {
            case Commitsausgang.NichtGefunden:
                return new Commitsergebnis.NichtGefunden(kennung);
            case Commitsausgang.OhneBearbeitungsrecht:
                return new Commitsergebnis.OhneBearbeitungsrecht(kennung);
            case Commitsausgang.AnwendungUnbekannt:
                return new Commitsergebnis.AnwendungUnbekannt();
            case Commitsausgang.ZuVieleAnDerAufgabe:
                return new Commitsergebnis.ZuVieleAnDerAufgabe(kennung);
            case Commitsausgang.Hinterlegt:
            case Commitsausgang.Unveraendert:
                break;
            default:
                throw new InvalidOperationException("Unbekannter Ausgang beim Hinterlegen von Commit-Verweisen.");
        }

        var gelesen = await _lesen.AusfuehrenAsync(benutzer, kennung.Text, ct);
        if (gelesen is not Aufgabenleseergebnis.AufgabeGelesen bild)
        {
            return new Commitsergebnis.NichtGefunden(kennung);
        }

        if (schreibung.Ausgang == Commitsausgang.Unveraendert)
        {
            return new Commitsergebnis.Unveraendert(bild.Aufgabe);
        }

        return new Commitsergebnis.Hinterlegt(bild.Aufgabe, angefragt, schreibung.Neue, schreibung.Uebersprungen);
    }

    private static async Task RufeHakenAsync(Func<CancellationToken, Task>? haken, CancellationToken ct)
    {
        if (haken is not null)
        {
            await haken(ct);
        }
    }
}
