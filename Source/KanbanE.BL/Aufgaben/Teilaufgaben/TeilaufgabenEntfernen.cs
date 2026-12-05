using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Teilaufgaben;

// Interactor der Interaction I0198 (A00103): eine Liste von Teilaufgaben mit ihren gelesenen Ständen entfernen, alles oder nichts in einer Transaktion
// (R00089 K1, K3, K4). Die Prüfreihenfolge steckt in der Transaktion: Aufgabe sichtbar, Recht, jede Kennung der Aufgabe, jeder Stand. Gemeldet wird erst nach
// dem Commit, je Board einmal und nur mit der Kennung der Aufgabe.
public sealed class TeilaufgabenEntfernen
{
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Teilaufgabentransaktion _transaktion;

    public TeilaufgabenEntfernen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(verbindung, uhr, verteiler, Teilaufgabenhaken.Keine) { }

    internal TeilaufgabenEntfernen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler, Teilaufgabenhaken haken)
    {
        _uhr = uhr;
        _verteiler = verteiler;
        _transaktion = new Teilaufgabentransaktion(verbindung, haken);
    }

    public async Task<Teilaufgabenergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, IReadOnlyList<Entfernungswunsch> wuensche,
        CancellationToken ct = default)
    {
        var schreibung = await _transaktion.EntferneAsync(benutzer, kennung, wuensche, _uhr.GetUtcNow(), ct);
        foreach (var meldung in schreibung.Meldungen)
        {
            await _verteiler.MeldenAsync(meldung);
        }

        return Beantworte(kennung, schreibung);
    }

    private static Teilaufgabenergebnis Beantworte(Aufgabenkennung kennung, Mengenschreibung schreibung) => schreibung.Ausgang switch
    {
        Teilaufgabenausgang.Entfernt => new Teilaufgabenergebnis.Entfernt(kennung, schreibung.Teilaufgaben),
        Teilaufgabenausgang.Veraltet => new Teilaufgabenergebnis.StandVeraltet(kennung),
        Teilaufgabenausgang.TeilaufgabeNichtGefunden => new Teilaufgabenergebnis.TeilaufgabeNichtGefunden(kennung),
        Teilaufgabenausgang.AufgabeNichtGefunden => new Teilaufgabenergebnis.AufgabeNichtGefunden(),
        Teilaufgabenausgang.OhneBearbeitungsrecht => new Teilaufgabenergebnis.OhneBearbeitungsrecht(kennung),
        _ => throw new InvalidOperationException("Unbekannter Ausgang beim Entfernen von Teilaufgaben.")
    };
}
