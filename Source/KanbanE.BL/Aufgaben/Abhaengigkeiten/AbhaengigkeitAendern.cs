using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Abhaengigkeiten;

// Interactor der vier Wege (A00179, I0109): braucht und verwandt, je setzen und entfernen. Reihenfolge nach ADR-0120 N2 Festlegung B: Selbstbezug (vor jeder Datenbank), dann die Leseprüfung ohne
// Schloss auf einer eigenen Verbindung, die vor dem Warten zurückgegeben wird (Aufgabe im Pfad sichtbar → Recht bearbeiten → Gegenstück sichtbar, alles 404 byte-gleich außer dem Recht),
// dann der Schreibplatz (voll oder Frist vorbei → Beschaeftigt), dann ein Stapel in einer Transaktion unter dem Schloss, danach — nach dem Commit — die Meldungen. Die Abweisungen vor dem Platz
// nehmen weder Platz noch Wächterzeile. Wer wartet, hält keine Datenbankverbindung. Es gibt genau EINEN Schreibplatz je Instanz: der Host legt genau einen Interactor an.
public sealed class AbhaengigkeitAendern
{
    private readonly string _verbindung;
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Schreibplatz _platz;
    private readonly AbhaengigkeitTransaktion _transaktion;
    private readonly AufgabeLesen _lesen;
    private readonly SqlZugriff _sql = new();
    private readonly PlatzRepository _plaetze = new();

    public AbhaengigkeitAendern(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(verbindung, uhr, verteiler, new Schreibplatz(uhr), new AbhaengigkeitRepository()) { }

    internal AbhaengigkeitAendern(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler, Schreibplatz platz, AbhaengigkeitRepository repository)
    {
        _verbindung = verbindung;
        _uhr = uhr;
        _verteiler = verteiler;
        _platz = platz;
        _transaktion = new AbhaengigkeitTransaktion(verbindung, repository);
        _lesen = new AufgabeLesen(verbindung, uhr);
    }

    public async Task<Abhaengigkeitsergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Abhaengigkeitsart art, Abhaengigkeitsrichtung richtung,
        Aufgabenkennung wartend, Aufgabenkennung gegenstueck, CancellationToken ct = default)
    {
        if (Selbstbezug.Ist(wartend, gegenstueck))
        {
            return new Abhaengigkeitsergebnis.SelbstVerweis();
        }

        var abweisung = await PruefeLesendAsync(benutzer, wartend, gegenstueck, ct);
        if (abweisung is not null)
        {
            return abweisung;
        }

        Abhaengigkeitsschreibung schreibung;
        using (var platz = await _platz.BetretenAsync(ct))
        {
            if (platz is null)
            {
                return new Abhaengigkeitsergebnis.Beschaeftigt();
            }

            try
            {
                schreibung = await _transaktion.SchreibeAsync(benutzer, art, richtung, wartend.Wert, gegenstueck.Wert, _uhr.GetUtcNow(), ct);
            }
            catch (AbhaengigkeitenBeschaeftigtException)
            {
                return new Abhaengigkeitsergebnis.Beschaeftigt();
            }
        }

        foreach (var meldung in schreibung.Meldungen)
        {
            await _verteiler.MeldenAsync(meldung);
        }

        return await BeantworteAsync(benutzer, wartend, schreibung.Ergebnis, ct);
    }

    // Auf einer eigenen Verbindung ohne Schloss: Aufgabe im Pfad sichtbar (404), Recht bearbeiten an ihr (403), Gegenstück sichtbar (404, byte-gleich). Das Recht gilt an der wartenden Aufgabe;
    // das Gegenstück muss der Aufrufer nur sehen (ADR-0120 Entscheidung 4).
    private async Task<Abhaengigkeitsergebnis?> PruefeLesendAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung wartend, Aufgabenkennung gegenstueck, CancellationToken ct) =>
        await _sql.MitVerbindungAsync(_verbindung, async sql =>
        {
            var plaetze = await _plaetze.LiesSichtbareDerAufgabeAsync(sql, benutzer, wartend.Wert, ct);
            var siehtDieWartendeNicht = !plaetze.SiehtDieAufgabe;
            if (siehtDieWartendeNicht)
            {
                return new Abhaengigkeitsergebnis.NichtGefunden();
            }

            var darfBearbeiten = Bearbeitungsrecht.Gilt(benutzer, plaetze);
            if (!darfBearbeiten)
            {
                return (Abhaengigkeitsergebnis)new Abhaengigkeitsergebnis.OhneBearbeitungsrecht(wartend);
            }

            var gegenplaetze = await _plaetze.LiesSichtbareDerAufgabeAsync(sql, benutzer, gegenstueck.Wert, ct);
            var siehtDasGegenstueckNicht = !gegenplaetze.SiehtDieAufgabe;
            if (siehtDasGegenstueckNicht)
            {
                return new Abhaengigkeitsergebnis.NichtGefunden();
            }

            return null;
        }, ct);

    private async Task<Abhaengigkeitsergebnis> BeantworteAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung wartend, Stapelergebnis ergebnis, CancellationToken ct)
    {
        switch (ergebnis.Ausgang)
        {
            case Stapelausgang.NichtGefunden:
                return new Abhaengigkeitsergebnis.NichtGefunden();
            case Stapelausgang.ZuViele:
                return new Abhaengigkeitsergebnis.ZuViele();
            case Stapelausgang.ZielVoll:
                return new Abhaengigkeitsergebnis.ZielVoll();
            case Stapelausgang.Kreis:
                return new Abhaengigkeitsergebnis.Kreis(ergebnis.Besucht);
            case Stapelausgang.ZuVerzweigt:
                return new Abhaengigkeitsergebnis.ZuVerzweigt(ergebnis.Besucht);
            case Stapelausgang.Unveraendert:
            case Stapelausgang.Gesetzt:
            case Stapelausgang.Entfernt:
                break;
            default:
                throw new InvalidOperationException("Unbekannter Ausgang beim Schreiben einer Abhängigkeit.");
        }

        var gelesen = await _lesen.AusfuehrenAsync(benutzer, wartend.Text, ct);
        if (gelesen is not Aufgabenleseergebnis.AufgabeGelesen bild)
        {
            return new Abhaengigkeitsergebnis.NichtGefunden();
        }

        return ergebnis.Ausgang switch
        {
            Stapelausgang.Gesetzt => new Abhaengigkeitsergebnis.Gesetzt(bild.Aufgabe, ergebnis.Besucht),
            Stapelausgang.Entfernt => new Abhaengigkeitsergebnis.Entfernt(bild.Aufgabe),
            _ => new Abhaengigkeitsergebnis.Unveraendert(bild.Aufgabe)
        };
    }
}
