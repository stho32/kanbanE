using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Teilaufgaben;

// Interactor der Interaction I0104: die Textregel zuerst (sie hängt nicht von der Aufgabe ab), dann eine Transaktion in der Reihenfolge
// Sichtbarkeit, Recht, Teilaufgabe der Aufgabe, Stand, Ziel, unverändert, Schreiben (Angriffsmatrix I0104 E1).
public sealed class TeilaufgabeAendern
{
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Teilaufgabentransaktion _transaktion;

    public TeilaufgabeAendern(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(verbindung, uhr, verteiler, Teilaufgabenhaken.Keine) { }

    internal TeilaufgabeAendern(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler, Teilaufgabenhaken haken)
    {
        _uhr = uhr;
        _verteiler = verteiler;
        _transaktion = new Teilaufgabentransaktion(verbindung, haken);
    }

    public async Task<Teilaufgabenergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, Teilaufgabenkennung teilaufgabe,
        Teilaufgabenaenderung aenderung, CancellationToken ct = default)
    {
        var geprueft = PruefeText(aenderung);
        if (geprueft is null)
        {
            return new Teilaufgabenergebnis.TextUngueltig();
        }

        var schreibung = await _transaktion.AendereAsync(benutzer, kennung, teilaufgabe, geprueft, _uhr.GetUtcNow(), ct);
        foreach (var meldung in schreibung.Meldungen)
        {
            await _verteiler.MeldenAsync(meldung);
        }

        return Beantworte(kennung, schreibung);
    }

    // Gesendeter Text wird geprüft und getrimmt; ein fehlender bleibt fehlend.
    private static Teilaufgabenaenderung? PruefeText(Teilaufgabenaenderung aenderung)
    {
        if (aenderung.Text is null)
        {
            return aenderung;
        }

        var text = Teilaufgabentextregel.Pruefe(aenderung.Text);
        if (text is null)
        {
            return null;
        }

        return aenderung with { Text = text };
    }

    private static Teilaufgabenergebnis Beantworte(Aufgabenkennung kennung, Teilaufgabenschreibung schreibung) => schreibung.Ausgang switch
    {
        Teilaufgabenausgang.Geaendert => new Teilaufgabenergebnis.Geaendert(kennung, schreibung.Teilaufgabe!, schreibung.Teilaufgabe!.Text.EnumerateRunes().Count()),
        Teilaufgabenausgang.Unveraendert => new Teilaufgabenergebnis.Unveraendert(schreibung.Teilaufgabe!),
        Teilaufgabenausgang.Veraltet => new Teilaufgabenergebnis.StandVeraltet(kennung),
        Teilaufgabenausgang.NachUnbekannt => new Teilaufgabenergebnis.NachUnbekannt(kennung),
        Teilaufgabenausgang.TeilaufgabeNichtGefunden => new Teilaufgabenergebnis.TeilaufgabeNichtGefunden(kennung),
        Teilaufgabenausgang.AufgabeNichtGefunden => new Teilaufgabenergebnis.AufgabeNichtGefunden(),
        Teilaufgabenausgang.OhneBearbeitungsrecht => new Teilaufgabenergebnis.OhneBearbeitungsrecht(kennung),
        _ => throw new InvalidOperationException("Unbekannter Ausgang beim Ändern einer Teilaufgabe.")
    };
}
