using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Personen;

namespace KanbanE.BL.Aufgaben.Zustaendige;

// Eine Transaktion je Zuständigem: Aufgabe mit UPDLOCK vor dem ersten Lesen, dann Sichtbarkeit vor Recht vor Auflösen des Kürzels vor
// „getragen“ vor „stillgelegt“ vor Obergrenze vor Schreiben (Angriffsmatrix I0106 E1, E5, R7). Alle Schreiber einer Aufgabe warten auf
// ihre Sperre, darum zählen Obergrenze und „unverändert“ ohne Wettlauf (S2–S5); die Auflösung hält ihre Person bis zum Commit (S6).
internal sealed class ZustaendigeTransaktion(string verbindung, Zustaendigenhaken haken)
{
    public const int HoechstensZustaendige = 20;
    private const string Meldungsart = "aufgabe.geaendert";

    private readonly SqlZugriff _sql = new();
    private readonly AufgabenRepository _aufgaben = new();
    private readonly PersonenRepository _personen = new();
    private readonly PlatzRepository _plaetze = new();
    private readonly EreignisRepository _ereignisse = new();

    public Task<Zustaendigenschreibung> SchreibeAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, string kuerzel,
        Zustaendigenrichtung richtung, DateTimeOffset jetzt, CancellationToken ct) =>
        _sql.MitVerbindungAsync(verbindung,
            sql => sql.InTransaktionAsync(tx => SchreibeUnterSperreAsync(tx, benutzer, kennung, kuerzel, richtung, jetzt, ct), ct), ct);

    private async Task<Zustaendigenschreibung> SchreibeUnterSperreAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Aufgabenkennung kennung,
        string kuerzel, Zustaendigenrichtung richtung, DateTimeOffset jetzt, CancellationToken ct)
    {
        var gespeichert = await _aufgaben.SperreStandAsync(tx, kennung.Wert, ct);
        await RufeHakenAsync(haken.NachDerSperre, ct);
        var plaetze = await _plaetze.LiesSichtbareDerAufgabeAsync(tx, benutzer, kennung.Wert, ct);
        var siehtKeinBoardDerAufgabe = plaetze.Platzanzahl == 0 && !benutzer.IstSuperadmin;
        if (gespeichert is null || siehtKeinBoardDerAufgabe)
        {
            return Zustaendigenschreibung.Ohne(Zustaendigenausgang.NichtGefunden);
        }

        var darfBearbeiten = Bearbeitungsrecht.Gilt(benutzer, plaetze);
        if (!darfBearbeiten)
        {
            return Zustaendigenschreibung.Ohne(Zustaendigenausgang.OhneBearbeitungsrecht);
        }

        var aufloesung = await _personen.LoeseKuerzelAufAsync(tx, [kuerzel], ct);
        var istUnbekannt = aufloesung.PersonIds.Count == 0;
        if (istUnbekannt)
        {
            return Zustaendigenschreibung.Ohne(Zustaendigenausgang.PersonUnbekannt);
        }

        var personId = aufloesung.PersonIds[0];
        var istStillgelegt = aufloesung.Stillgelegte.Count > 0;
        await RufeHakenAsync(haken.NachDerAufloesung, ct);
        var ausgang = await AendereAsync(tx, kennung, personId, istStillgelegt, richtung, ct);
        if (ausgang != Zustaendigenausgang.Geschrieben)
        {
            return Zustaendigenschreibung.Ohne(ausgang, personId);
        }

        await _aufgaben.ErhoeheStandAsync(tx, kennung.Wert, gespeichert.Version, benutzer.Id, jetzt, ct);
        var gesetzt = richtung == Zustaendigenrichtung.Setzen;
        var nummer = await _ereignisse.AufgabeZustaendigeAnhaengenAsync(tx, kennung.Wert, benutzer, personId, gesetzt, jetzt, ct);
        var boards = await _plaetze.LiesBoardsDerAufgabeAsync(tx, kennung.Wert, ct);
        var meldungen = boards.Select(board => new GeschriebenesEreignis(nummer, board, Meldungsart, jetzt, kennung.Wert));
        return new Zustaendigenschreibung(Zustaendigenausgang.Geschrieben, personId, new Aenderungsmeldungen(meldungen));
    }

    private async Task<Zustaendigenausgang> AendereAsync(SqlTransaktion tx, Aufgabenkennung kennung, int personId, bool istStillgelegt,
        Zustaendigenrichtung richtung, CancellationToken ct)
    {
        if (richtung == Zustaendigenrichtung.Entfernen)
        {
            await RufeHakenAsync(haken.VorDemSchreiben, ct);
            var entfernt = await _aufgaben.EntferneZustaendigeAsync(tx, kennung.Wert, personId, ct);
            return Ausgang(entfernt);
        }

        var bestand = await _aufgaben.ZaehleZustaendigeAsync(tx, kennung.Wert, personId, ct);
        if (bestand.IstGetragen)
        {
            return Zustaendigenausgang.Unveraendert;
        }

        if (istStillgelegt)
        {
            return Zustaendigenausgang.PersonStillgelegt;
        }

        var istVoll = bestand.Anzahl >= HoechstensZustaendige;
        if (istVoll)
        {
            return Zustaendigenausgang.ZuViele;
        }

        await RufeHakenAsync(haken.VorDemSchreiben, ct);
        await _aufgaben.FuegeZustaendigeEinAsync(tx, kennung.Wert, personId, ct);
        return Zustaendigenausgang.Geschrieben;
    }

    private static Zustaendigenausgang Ausgang(bool entfernt)
    {
        if (entfernt)
        {
            return Zustaendigenausgang.Geschrieben;
        }

        return Zustaendigenausgang.Unveraendert;
    }

    private static async Task RufeHakenAsync(Func<CancellationToken, Task>? haken, CancellationToken ct)
    {
        if (haken is not null)
        {
            await haken(ct);
        }
    }
}
