using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Reservierung;

// Interactor der Interaction I0037 (A00154, ADR-0099 Festlegung 6): sichtbar (404) vor Recht (403) vor der Entscheidung; die Zeile wird mit UPDLOCK gelesen,
// die Art der handelnden Person in derselben Abfrage, nie aus einem Kopf. Ohne lebendes Schloss ist Freigeben 204 ohne Wirkung.
public sealed class AufgabeFreigeben
{
    private const string Meldungsart = "aufgabe.geaendert";

    private readonly string _verbindung;
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Reservierungshaken _haken;
    private readonly SqlZugriff _sql = new();
    private readonly PlatzRepository _plaetze = new();
    private readonly EreignisRepository _ereignisse = new();
    private readonly ReservierungRepository _ablage;

    public AufgabeFreigeben(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(verbindung, uhr, verteiler, Reservierungshaken.Keine, new ReservierungRepository()) { }

    internal AufgabeFreigeben(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler, Reservierungshaken haken, ReservierungRepository ablage)
    {
        _verbindung = verbindung;
        _uhr = uhr;
        _verteiler = verteiler;
        _haken = haken;
        _ablage = ablage;
    }

    public async Task<Freigabeergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung aufgabe, Instanzkennung? kennung,
        DateTimeOffset? gesehenerBeginn = null, CancellationToken ct = default)
    {
        var jetzt = _uhr.GetUtcNow();
        var schreibung = await _sql.MitVerbindungAsync(_verbindung,
            sql => sql.InTransaktionAsync(tx => GibFreiWennErlaubtAsync(tx, benutzer, aufgabe.Wert, kennung, gesehenerBeginn, jetzt, ct), ct), ct);
        foreach (var meldung in schreibung.Meldungen)
        {
            await _verteiler.MeldenAsync(meldung);
        }

        return schreibung.Ergebnis;
    }

    private async Task<Schreibung> GibFreiWennErlaubtAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Guid aufgabeId, Instanzkennung? kennung,
        DateTimeOffset? gesehenerBeginn, DateTimeOffset jetzt, CancellationToken ct)
    {
        var plaetze = await _plaetze.LiesSichtbareDerAufgabeAsync(tx, benutzer, aufgabeId, ct);
        if (!plaetze.SiehtDieAufgabe)
        {
            return Schreibung.Ohne(new Freigabeergebnis.NichtGefunden());
        }

        var darfBearbeiten = Bearbeitungsrecht.Gilt(benutzer, plaetze);
        if (!darfBearbeiten)
        {
            return Schreibung.Ohne(new Freigabeergebnis.OhneBearbeitungsrecht());
        }

        var lage = await _ablage.LiesGesperrtAsync(tx, aufgabeId, benutzer.HandelndePersonIdPflicht, ct);
        if (_haken.NachDemGesperrtenLesen is not null)
        {
            await _haken.NachDemGesperrtenLesen(ct);
        }

        var aufrufer = BildeAufrufer(benutzer, kennung);
        var entscheidung = Reservierungsentscheidung.Entscheide(lage.Zeile, jetzt, aufrufer, lage.HandelndeArt);
        switch (entscheidung)
        {
            case Freigabeentscheidung.OhneSchloss:
                return Schreibung.Ohne(new Freigabeergebnis.OhneSchloss());
            case Freigabeentscheidung.Vergeben:
                return Schreibung.Ohne(new Freigabeergebnis.Vergeben());
            case Freigabeentscheidung.Loesen when HatSichGeaendert(lage.Zeile!, gesehenerBeginn):
                return Schreibung.Ohne(new Freigabeergebnis.Geaendert());
            case Freigabeentscheidung.Loesen:
                return await LoeseAsync(tx, benutzer, aufgabeId, lage.Zeile!, jetzt, ct);
            default:
                throw new InvalidOperationException("Unbekannte Entscheidung beim Freigeben einer Reservierung.");
        }
    }

    private async Task<Schreibung> LoeseAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Guid aufgabeId, Reservierungszeile zeile, DateTimeOffset jetzt,
        CancellationToken ct)
    {
        await _ablage.LoeseAsync(tx, aufgabeId, ct);
        var nummer = await _ereignisse.AufgabeFreigegebenAnhaengenAsync(tx, aufgabeId, benutzer, zeile.Halter.Instanz, zeile.PersonId, jetzt, ct);
        var boards = await _plaetze.LiesBoardsDerAufgabeAsync(tx, aufgabeId, ct);
        var meldungen = boards.Select(board => new GeschriebenesEreignis(nummer, board, Meldungsart, jetzt, aufgabeId));
        if (_haken.VorDemCommit is not null)
        {
            await _haken.VorDemCommit(ct);
        }

        return new Schreibung(new Freigabeergebnis.Freigegeben(), new Aenderungsmeldungen(meldungen));
    }

    // Erst nach der Entscheidung (ein Fremder bekommt nie „geändert“) und innerhalb der Sperre: der Beginn ist die Identität der Reservierung (A00154), verglichen als Zeitpunkt.
    private static bool HatSichGeaendert(Reservierungszeile zeile, DateTimeOffset? gesehenerBeginn) =>
        gesehenerBeginn is not null && gesehenerBeginn.Value.UtcTicks != zeile.Beginn.UtcTicks;

    private static Reservierungshalter? BildeAufrufer(AngemeldeterBenutzer benutzer, Instanzkennung? kennung)
    {
        if (kennung is null)
        {
            return null;
        }

        return new Reservierungshalter(benutzer.Id, kennung.Text);
    }

    private sealed record Schreibung(Freigabeergebnis Ergebnis, Aenderungsmeldungen Meldungen)
    {
        public static Schreibung Ohne(Freigabeergebnis ergebnis) => new(ergebnis, new Aenderungsmeldungen([]));
    }
}
