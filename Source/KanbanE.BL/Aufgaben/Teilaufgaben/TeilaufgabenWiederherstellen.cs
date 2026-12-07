using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Teilaufgaben;

// Interactor der Interaction I0198 (A00103): Teilaufgaben aus dem Verlauf derselben Aufgabe zurückholen, unter derselben Kennung (R00089 K2, K3, K6).
// Recht und Sicht gelten bei jedem Aufruf neu; der Text kommt als Daten zurück und geht wieder durch die Textregel. Eine Kennung, die an der Aufgabe
// steht, bleibt unverändert.
public sealed class TeilaufgabenWiederherstellen
{
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Teilaufgabentransaktion _transaktion;

    public TeilaufgabenWiederherstellen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(verbindung, uhr, verteiler, Teilaufgabenhaken.Keine) { }

    internal TeilaufgabenWiederherstellen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler, Teilaufgabenhaken haken)
    {
        _uhr = uhr;
        _verteiler = verteiler;
        _transaktion = new Teilaufgabentransaktion(verbindung, haken);
    }

    public async Task<Teilaufgabenergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, IReadOnlyList<Teilaufgabenkennung> kennungen,
        CancellationToken ct = default)
    {
        var schreibung = await _transaktion.StelleWiederHerAsync(benutzer, kennung, kennungen, _uhr.GetUtcNow(), ct);
        foreach (var meldung in schreibung.Meldungen)
        {
            await _verteiler.MeldenAsync(meldung);
        }

        return Beantworte(kennung, schreibung);
    }

    private static Teilaufgabenergebnis Beantworte(Aufgabenkennung kennung, Mengenschreibung schreibung) => schreibung.Ausgang switch
    {
        Teilaufgabenausgang.Wiederhergestellt => new Teilaufgabenergebnis.Wiederhergestellt(kennung, schreibung.Teilaufgaben, schreibung.Geschriebene),
        Teilaufgabenausgang.Unveraendert => new Teilaufgabenergebnis.Wiederhergestellt(kennung, schreibung.Teilaufgaben, 0),
        Teilaufgabenausgang.KennungVergeben => new Teilaufgabenergebnis.KennungVergeben(kennung),
        Teilaufgabenausgang.TeilaufgabeNichtGefunden => new Teilaufgabenergebnis.TeilaufgabeNichtGefunden(kennung),
        Teilaufgabenausgang.Ausgegliedert => new Teilaufgabenergebnis.Ausgegliedert(kennung),
        Teilaufgabenausgang.TextUngueltig => new Teilaufgabenergebnis.TextUngueltig(),
        Teilaufgabenausgang.ZuViele => new Teilaufgabenergebnis.ZuVieleTeilaufgaben(kennung),
        Teilaufgabenausgang.AufgabeNichtGefunden => new Teilaufgabenergebnis.AufgabeNichtGefunden(),
        Teilaufgabenausgang.OhneBearbeitungsrecht => new Teilaufgabenergebnis.OhneBearbeitungsrecht(kennung),
        _ => throw new InvalidOperationException("Unbekannter Ausgang beim Wiederherstellen von Teilaufgaben.")
    };
}
