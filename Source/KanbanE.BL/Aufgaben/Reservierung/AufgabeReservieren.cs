using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Reservierung;

// Interactor der Interaction I0037 (A00154, ADR-0099): in einer Transaktion sichtbar (404) vor Recht (403) vor „Kennung fehlt“ (400), dann der Versuch.
// Kein Versionssprung, kein Eingriff in die Aufgabe; gemeldet wird nach dem Commit, und nur beim Wechsel des Halters.
public sealed class AufgabeReservieren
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

    public AufgabeReservieren(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(verbindung, uhr, verteiler, Reservierungshaken.Keine, new ReservierungRepository()) { }

    internal AufgabeReservieren(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler, Reservierungshaken haken, ReservierungRepository ablage)
    {
        _verbindung = verbindung;
        _uhr = uhr;
        _verteiler = verteiler;
        _haken = haken;
        _ablage = ablage;
    }

    public async Task<Reservierungsergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung aufgabe, Instanzkennung? kennung,
        CancellationToken ct = default)
    {
        var jetzt = _uhr.GetUtcNow();
        var schreibung = await _sql.MitVerbindungAsync(_verbindung,
            sql => sql.InTransaktionAsync(tx => ReserviereWennErlaubtAsync(tx, benutzer, aufgabe.Wert, kennung, jetzt, ct), ct), ct);
        foreach (var meldung in schreibung.Meldungen)
        {
            await _verteiler.MeldenAsync(meldung);
        }

        return schreibung.Ergebnis;
    }

    private async Task<Schreibung> ReserviereWennErlaubtAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Guid aufgabeId, Instanzkennung? kennung,
        DateTimeOffset jetzt, CancellationToken ct)
    {
        var plaetze = await _plaetze.LiesSichtbareDerAufgabeAsync(tx, benutzer, aufgabeId, ct);
        if (!plaetze.SiehtDieAufgabe)
        {
            return Schreibung.Ohne(new Reservierungsergebnis.NichtGefunden());
        }

        var darfBearbeiten = Bearbeitungsrecht.Gilt(benutzer, plaetze);
        if (!darfBearbeiten)
        {
            return Schreibung.Ohne(new Reservierungsergebnis.OhneBearbeitungsrecht());
        }

        if (kennung is null)
        {
            return Schreibung.Ohne(new Reservierungsergebnis.InstanzFehlt());
        }

        var halter = new Reservierungshalter(benutzer.Id, kennung.Text);
        var personId = benutzer.HandelndePersonIdPflicht;
        var versuch = await _ablage.VersucheAsync(tx, aufgabeId, halter, personId, jetzt, ct);
        return await SchliesseAbAsync(tx, benutzer, aufgabeId, halter, personId, versuch, jetzt, ct);
    }

    private async Task<Schreibung> SchliesseAbAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Guid aufgabeId, Reservierungshalter halter, int personId,
        Versuchsergebnis versuch, DateTimeOffset jetzt, CancellationToken ct)
    {
        if (versuch is Versuchsergebnis.Vergeben)
        {
            return Schreibung.Ohne(new Reservierungsergebnis.Vergeben());
        }

        var bild = await _ablage.LiesBildAsync(tx, aufgabeId, ct);
        if (versuch is Versuchsergebnis.Verlaengert)
        {
            return Schreibung.Ohne(new Reservierungsergebnis.Reserviert(bild, Reservierungsart.Verlaengert));
        }

        (string Instanz, int PersonId)? abgelaufenerHalter = null;
        var art = Reservierungsart.Neu;
        if (versuch is Versuchsergebnis.Uebernommen uebernommen)
        {
            abgelaufenerHalter = (uebernommen.AlterHalter.Instanz, uebernommen.AltePersonId);
            art = Reservierungsart.Uebernommen;
        }

        var nummer = await _ereignisse.AufgabeReserviertAnhaengenAsync(tx, aufgabeId, benutzer, halter.Instanz, personId, abgelaufenerHalter, jetzt, ct);
        var boards = await _plaetze.LiesBoardsDerAufgabeAsync(tx, aufgabeId, ct);
        var meldungen = boards.Select(board => new GeschriebenesEreignis(nummer, board, Meldungsart, jetzt, aufgabeId));
        if (_haken.VorDemCommit is not null)
        {
            await _haken.VorDemCommit(ct);
        }

        return new Schreibung(new Reservierungsergebnis.Reserviert(bild, art), new Aenderungsmeldungen(meldungen));
    }

    private sealed record Schreibung(Reservierungsergebnis Ergebnis, Aenderungsmeldungen Meldungen)
    {
        public static Schreibung Ohne(Reservierungsergebnis ergebnis) => new(ergebnis, new Aenderungsmeldungen([]));
    }
}
