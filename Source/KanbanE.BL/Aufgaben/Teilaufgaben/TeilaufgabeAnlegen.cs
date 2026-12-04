using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Teilaufgaben;

// Interactor der Interaction I0104 (A00099): erst die Textregel — sie hängt nicht von der Aufgabe ab, verrät also nichts —, dann in einer
// Transaktion Sichtbarkeit, Recht, Wiederholung, Obergrenze und Schreiben; gemeldet wird erst nach dem Commit, je nicht gelöschtem Board der
// Aufgabe einmal und nur mit ihrer Kennung.
public sealed class TeilaufgabeAnlegen
{
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Func<Guid> _neueKennung;
    private readonly Teilaufgabentransaktion _transaktion;

    public TeilaufgabeAnlegen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(verbindung, uhr, verteiler, Guid.NewGuid, Teilaufgabenhaken.Keine) { }

    internal TeilaufgabeAnlegen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler, Func<Guid> neueKennung, Teilaufgabenhaken haken)
    {
        _uhr = uhr;
        _verteiler = verteiler;
        _neueKennung = neueKennung;
        _transaktion = new Teilaufgabentransaktion(verbindung, haken);
    }

    public async Task<Teilaufgabenergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, Teilaufgabenanlage anlage,
        CancellationToken ct = default)
    {
        var text = Teilaufgabentextregel.Pruefe(anlage.Text);
        if (text is null)
        {
            return new Teilaufgabenergebnis.TextUngueltig();
        }

        var istVomClient = anlage.Kennung is not null;
        var id = anlage.Kennung?.Wert ?? _neueKennung();
        var schreibung = await _transaktion.LegeAnAsync(benutzer, kennung, id, istVomClient, text, _uhr.GetUtcNow(), ct);
        foreach (var meldung in schreibung.Meldungen)
        {
            await _verteiler.MeldenAsync(meldung);
        }

        return Beantworte(kennung, schreibung, text);
    }

    private static Teilaufgabenergebnis Beantworte(Aufgabenkennung kennung, Teilaufgabenschreibung schreibung, string text) => schreibung.Ausgang switch
    {
        Teilaufgabenausgang.Angelegt => new Teilaufgabenergebnis.Angelegt(kennung, schreibung.Teilaufgabe!, Laenge(text)),
        Teilaufgabenausgang.Unveraendert => new Teilaufgabenergebnis.Unveraendert(schreibung.Teilaufgabe!),
        Teilaufgabenausgang.KennungVergeben => new Teilaufgabenergebnis.KennungVergeben(kennung),
        Teilaufgabenausgang.ZuViele => new Teilaufgabenergebnis.ZuVieleTeilaufgaben(kennung),
        Teilaufgabenausgang.AufgabeNichtGefunden => new Teilaufgabenergebnis.AufgabeNichtGefunden(),
        Teilaufgabenausgang.OhneBearbeitungsrecht => new Teilaufgabenergebnis.OhneBearbeitungsrecht(kennung),
        _ => throw new InvalidOperationException("Unbekannter Ausgang beim Anlegen einer Teilaufgabe.")
    };

    private static int Laenge(string text) => text.EnumerateRunes().Count();
}
