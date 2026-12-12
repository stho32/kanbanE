using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Ereignisse.Nachtragen;

namespace KanbanE.BL.Aufgaben.Kommentare;

// Interactor der Interaction I0105 (Anhängen) und I0241 (mit früherem Zeitpunkt): erst die Textregel — sie hängt nicht von der Aufgabe ab, verrät
// also nichts —, dann in einer Transaktion Sichtbarkeit, Recht und Anhängen; gemeldet wird erst nach dem Commit, je nicht gelöschtem Board der
// Aufgabe einmal und nur mit ihrer Kennung. Die Schreibzeit ist der eine Aufruf der Uhr; der Wunsch `zeitpunkt` kommt vom Leser des Weges.
public sealed class Kommentieren
{
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly KommentarTransaktion _transaktion;

    public Kommentieren(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(verbindung, uhr, verteiler, Kommentarhaken.Keine) { }

    internal Kommentieren(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler, Kommentarhaken haken)
    {
        _uhr = uhr;
        _verteiler = verteiler;
        _transaktion = new KommentarTransaktion(verbindung, haken);
    }

    public async Task<Kommentarergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, string rohtext,
        Nachtragswunsch? wunsch = null, CancellationToken ct = default)
    {
        var geprueft = Kommentarpruefung.Pruefe(rohtext);
        if (geprueft is Kommentarpruefergebnis.KommentarUngueltig ungueltig)
        {
            return new Kommentarergebnis.KommentarAbgewiesen(ungueltig.Grund);
        }

        var text = ((Kommentarpruefergebnis.KommentarGueltig)geprueft).Kommentar;
        var schreibung = await _transaktion.HaengeAnAsync(benutzer, kennung, text, wunsch, _uhr.GetUtcNow(), ct);
        foreach (var meldung in schreibung.Meldungen)
        {
            await _verteiler.MeldenAsync(meldung);
        }

        return Beantworte(kennung, schreibung, text.Laenge);
    }

    private static Kommentarergebnis Beantworte(Aufgabenkennung kennung, Kommentarschreibung schreibung, int laenge)
    {
        if (schreibung.Nachtragsabweisung is not null)
        {
            return schreibung.Nachtragsabweisung;
        }

        return BeantworteAusgang(kennung, schreibung, laenge);
    }

    private static Kommentarergebnis BeantworteAusgang(Aufgabenkennung kennung, Kommentarschreibung schreibung, int laenge) => schreibung.Ausgang switch
    {
        Schreibausgang.Geschrieben => new Kommentarergebnis.KommentarAngehaengt(kennung, schreibung.Kommentar!, laenge),
        Schreibausgang.NichtGefunden => new Kommentarergebnis.KommentarOhneSichtbareAufgabe(),
        Schreibausgang.OhneBearbeitungsrecht => new Kommentarergebnis.OhneBearbeitungsrecht(kennung),
        _ => throw new InvalidOperationException("Unbekannter Ausgang beim Anhängen eines Kommentars.")
    };
}
