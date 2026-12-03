using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Aufgabensignale;

// Eine Transaktion je Signal: Aufgabe mit UPDLOCK vor dem ersten Lesen, dann Sichtbarkeit vor Recht vor „getragen“ vor Obergrenze vor
// Schreiben (Angriffsmatrix I0110 E1). Alle Schreiber einer Aufgabe warten auf ihre Sperre, darum zählen Obergrenze und „unverändert“
// ohne Wettlauf (S2, S4, S5).
internal sealed class AufgabensignalTransaktion(string verbindung, Aufgabensignalhaken haken)
{
    public const int HoechstensSignale = 50;
    private const string Meldungsart = "aufgabe.geaendert";

    private readonly SqlZugriff _sql = new();
    private readonly AufgabenRepository _aufgaben = new();
    private readonly AufgabensignalRepository _signale = new();
    private readonly PlatzRepository _plaetze = new();
    private readonly EreignisRepository _ereignisse = new();

    public Task<Signalschreibung> SchreibeAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, int? signalId,
        Aufgabensignalrichtung richtung, DateTimeOffset jetzt, CancellationToken ct) =>
        _sql.MitVerbindungAsync(verbindung,
            sql => sql.InTransaktionAsync(tx => SchreibeUnterSperreAsync(tx, benutzer, kennung, signalId, richtung, jetzt, ct), ct), ct);

    private async Task<Signalschreibung> SchreibeUnterSperreAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Aufgabenkennung kennung,
        int? signalId, Aufgabensignalrichtung richtung, DateTimeOffset jetzt, CancellationToken ct)
    {
        var gespeichert = await _aufgaben.SperreStandAsync(tx, kennung.Wert, ct);
        var plaetze = await _plaetze.LiesSichtbareDerAufgabeAsync(tx, benutzer, kennung.Wert, ct);
        var siehtKeinBoardDerAufgabe = plaetze.Platzanzahl == 0 && !benutzer.IstSuperadmin;
        if (gespeichert is null || siehtKeinBoardDerAufgabe)
        {
            return Signalschreibung.Ohne(Signalausgang.NichtGefunden);
        }

        var darfBearbeiten = Bearbeitungsrecht.Gilt(benutzer, plaetze);
        if (!darfBearbeiten)
        {
            return Signalschreibung.Ohne(Signalausgang.OhneBearbeitungsrecht);
        }

        if (signalId is not int id)
        {
            return Signalschreibung.Ohne(Signalausgang.Unveraendert);
        }

        var ausgang = await AendereSignalAsync(tx, kennung, id, richtung, ct);
        if (ausgang != Signalausgang.Geschrieben)
        {
            return Signalschreibung.Ohne(ausgang);
        }

        await _aufgaben.ErhoeheStandAsync(tx, kennung.Wert, gespeichert.Version, benutzer.Id, jetzt, ct);
        var gesetzt = richtung == Aufgabensignalrichtung.Setzen;
        var nummer = await _ereignisse.AufgabeSignalAnhaengenAsync(tx, kennung.Wert, benutzer, id, gesetzt, jetzt, ct);
        var boards = await _plaetze.LiesBoardsDerAufgabeAsync(tx, kennung.Wert, ct);
        var meldungen = boards.Select(board => new GeschriebenesEreignis(nummer, board, Meldungsart, jetzt, kennung.Wert));
        return new Signalschreibung(Signalausgang.Geschrieben, new Aenderungsmeldungen(meldungen));
    }

    private async Task<Signalausgang> AendereSignalAsync(SqlTransaktion tx, Aufgabenkennung kennung, int signalId,
        Aufgabensignalrichtung richtung, CancellationToken ct)
    {
        if (richtung == Aufgabensignalrichtung.Zuruecknehmen)
        {
            await RufeHakenAsync(haken.VorDemSchreiben, ct);
            var entfernt = await _signale.EntferneAsync(tx, kennung.Wert, signalId, ct);
            return Ausgang(entfernt);
        }

        var bestand = await _signale.ZaehleAsync(tx, kennung.Wert, signalId, ct);
        if (bestand.IstGetragen)
        {
            return Signalausgang.Unveraendert;
        }

        var istVoll = bestand.Anzahl >= HoechstensSignale;
        if (istVoll)
        {
            return Signalausgang.ZuViele;
        }

        await RufeHakenAsync(haken.VorDemSchreiben, ct);
        await _signale.FuegeEinAsync(tx, kennung.Wert, signalId, ct);
        return Signalausgang.Geschrieben;
    }

    private static Signalausgang Ausgang(bool entfernt)
    {
        if (entfernt)
        {
            return Signalausgang.Geschrieben;
        }

        return Signalausgang.Unveraendert;
    }

    private static async Task RufeHakenAsync(Func<CancellationToken, Task>? haken, CancellationToken ct)
    {
        if (haken is not null)
        {
            await haken(ct);
        }
    }
}
