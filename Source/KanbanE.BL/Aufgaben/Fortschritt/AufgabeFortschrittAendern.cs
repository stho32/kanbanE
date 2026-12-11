using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Fortschritt;

internal sealed class AufgabeFortschrittAendern(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
{
    private readonly SqlZugriff _sql = new();
    private readonly PlatzRepository _plaetze = new();
    private readonly FortschrittRepository _fortschritt = new();
    private readonly Func<CancellationToken, Task>? _vorErstemEinfuegen;
    private readonly Func<CancellationToken, Task>? _vorCommit;

    internal AufgabeFortschrittAendern(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler,
        Func<CancellationToken, Task>? vorErstemEinfuegen, Func<CancellationToken, Task>? vorCommit)
        : this(verbindung, uhr, verteiler)
    {
        _vorErstemEinfuegen = vorErstemEinfuegen;
        _vorCommit = vorCommit;
    }

    public Task<Fortschrittsergebnis> SetzeAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung aufgabe,
        Fortschrittsanfrage anfrage, CancellationToken ct) => AendereAsync(benutzer, aufgabe, anfrage, ct);

    public Task<Fortschrittsergebnis> EntferneAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung aufgabe,
        CancellationToken ct) => AendereAsync(benutzer, aufgabe, null, ct);

    private async Task<Fortschrittsergebnis> AendereAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung aufgabe,
        Fortschrittsanfrage? anfrage, CancellationToken ct)
    {
        var schreibung = await _sql.MitVerbindungAsync(verbindung,
            sql => sql.InTransaktionAsync(tx => SchreibeWennErlaubtAsync(tx, benutzer, aufgabe.Wert, anfrage, ct), ct), ct);
        foreach (var meldung in schreibung.Meldungen)
        {
            await verteiler.MeldenAsync(meldung);
        }

        return schreibung.Ergebnis;
    }

    private async Task<Schreibung> SchreibeWennErlaubtAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer,
        Guid aufgabeId, Fortschrittsanfrage? anfrage, CancellationToken ct)
    {
        var plaetze = await _plaetze.LiesSichtbareDerAufgabeAsync(tx, benutzer, aufgabeId, ct);
        var istSichtbar = plaetze.Platzanzahl > 0;
        if (!istSichtbar && benutzer.IstSuperadmin)
        {
            istSichtbar = await AufgabeExistiertAsync(tx, aufgabeId, ct);
        }

        if (!istSichtbar)
        {
            return Schreibung.OhneMeldungen(new Fortschrittsergebnis.NichtGefunden());
        }

        var darfBearbeiten = Bearbeitungsrecht.Gilt(benutzer, plaetze);
        if (!darfBearbeiten)
        {
            return Schreibung.OhneMeldungen(new Fortschrittsergebnis.OhneBearbeitungsrecht());
        }

        var ergebnis = await SchreibeStandAsync(tx, aufgabeId, benutzer.Id, benutzer.HandelndePersonIdPflicht, anfrage, ct);
        if (ergebnis is Fortschrittsergebnis.Unveraendert)
        {
            return Schreibung.OhneMeldungen(ergebnis);
        }

        var meldungen = await BildeMeldungenAsync(tx, aufgabeId, ct);
        if (_vorCommit is not null)
        {
            await _vorCommit(ct);
        }

        return new Schreibung(ergebnis, meldungen);
    }

    private async Task<Fortschrittsergebnis> SchreibeStandAsync(SqlTransaktion tx, Guid aufgabeId, int benutzerId, int personId,
        Fortschrittsanfrage? anfrage, CancellationToken ct)
    {
        if (anfrage is null)
        {
            return await EntferneStandAsync(tx, aufgabeId, ct);
        }

        return await SetzeStandAsync(tx, aufgabeId, benutzerId, personId, anfrage, ct);
    }

    private async Task<Fortschrittsergebnis> EntferneStandAsync(SqlTransaktion tx, Guid aufgabeId, CancellationToken ct)
    {
        var entfernt = await _fortschritt.EntferneAsync(tx, aufgabeId, ct);
        if (entfernt)
        {
            return new Fortschrittsergebnis.Geloescht();
        }

        return new Fortschrittsergebnis.Unveraendert(null);
    }

    private async Task<Fortschrittsergebnis> SetzeStandAsync(SqlTransaktion tx, Guid aufgabeId, int benutzerId, int personId,
        Fortschrittsanfrage anfrage, CancellationToken ct)
    {
        var alterStand = await _fortschritt.SperreStandAsync(tx, aufgabeId, ct);
        var unveraendert = alterStand is not null && alterStand.Prozent == anfrage.Prozent && alterStand.Kurzstatus == anfrage.Kurzstatus;
        if (unveraendert)
        {
            return new Fortschrittsergebnis.Unveraendert(alterStand);
        }

        var fuegtErstmalsEin = alterStand is null;
        if (fuegtErstmalsEin && _vorErstemEinfuegen is not null)
        {
            await _vorErstemEinfuegen(ct);
        }

        await _fortschritt.SchreibeAsync(tx, aufgabeId, anfrage, uhr.GetUtcNow(), benutzerId, personId, alterStand is not null, ct);
        var bild = await _fortschritt.SperreStandAsync(tx, aufgabeId, ct);
        if (bild is null)
        {
            throw new InvalidOperationException("Der geschriebene Fortschritt fehlt.");
        }

        return new Fortschrittsergebnis.Gesetzt(bild);
    }

    private async Task<Aenderungsmeldungen> BildeMeldungenAsync(SqlTransaktion tx, Guid aufgabeId, CancellationToken ct)
    {
        var boards = await _plaetze.LiesBoardsDerAufgabeAsync(tx, aufgabeId, ct);
        var nummer = await EreignisRepository.NaechsteMeldungsnummerAsync(tx, ct);
        var jetzt = uhr.GetUtcNow();
        return new Aenderungsmeldungen(boards.Select(board => new GeschriebenesEreignis(nummer, board, "aufgabe.fortschritt", jetzt, aufgabeId)));
    }

    private static async Task<bool> AufgabeExistiertAsync(SqlTransaktion tx, Guid aufgabeId, CancellationToken ct)
    {
        var aufgaben = await tx.LiesAsync("SELECT Id FROM dbo.Aufgabe WHERE Id = @AufgabeId;", [new("@AufgabeId", aufgabeId)],
            leser => leser.GetGuid(0), ct);
        return aufgaben.Count == 1;
    }

    private sealed record Schreibung(Fortschrittsergebnis Ergebnis, Aenderungsmeldungen Meldungen)
    {
        public static Schreibung OhneMeldungen(Fortschrittsergebnis ergebnis) => new(ergebnis, new Aenderungsmeldungen([]));
    }
}
