using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Aufgabenherkunft;

// Eine Transaktion je Herkunft (Sperrreihenfolge Aufgabe → Anwendung, Angriffsmatrix I0108 E6): Sichtbarkeit vor Recht vor
// „vorhanden“ vor Obergrenze vor Schreiben (E1). Alle Schreiber einer Aufgabe warten auf ihre Sperre, darum zählen Obergrenze und
// „unverändert“ ohne Wettlauf (S2, S4, S5).
internal sealed class AufgabenherkunftTransaktion(string verbindung, Aufgabenherkunftshaken haken)
{
    public const int HoechstensHerkuenfte = 20;
    private const string Meldungsart = "aufgabe.geaendert";

    private readonly SqlZugriff _sql = new();
    private readonly AufgabenRepository _aufgaben = new();
    private readonly PlatzRepository _plaetze = new();
    private readonly EreignisRepository _ereignisse = new();

    public Task<Herkunftsschreibung> SchreibeAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, int anwendungId, string verweis,
        Aufgabenherkunftsrichtung richtung, DateTimeOffset jetzt, CancellationToken ct) =>
        _sql.MitVerbindungAsync(verbindung,
            sql => sql.InTransaktionAsync(tx => SchreibeUnterSperreAsync(tx, benutzer, kennung, anwendungId, verweis, richtung, jetzt, ct), ct), ct);

    private async Task<Herkunftsschreibung> SchreibeUnterSperreAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Aufgabenkennung kennung,
        int anwendungId, string verweis, Aufgabenherkunftsrichtung richtung, DateTimeOffset jetzt, CancellationToken ct)
    {
        var gespeichert = await _aufgaben.SperreStandAsync(tx, kennung.Wert, ct);
        var plaetze = await _plaetze.LiesSichtbareDerAufgabeAsync(tx, benutzer, kennung.Wert, ct);
        var siehtKeinBoardDerAufgabe = plaetze.Platzanzahl == 0 && !benutzer.IstSuperadmin;
        if (gespeichert is null || siehtKeinBoardDerAufgabe)
        {
            return Herkunftsschreibung.Ohne(Herkunftsausgang.NichtGefunden);
        }

        var darfBearbeiten = Bearbeitungsrecht.Gilt(benutzer, plaetze);
        if (!darfBearbeiten)
        {
            return Herkunftsschreibung.Ohne(Herkunftsausgang.OhneBearbeitungsrecht);
        }

        var ausgang = await AendereHerkunftAsync(tx, kennung, anwendungId, verweis, richtung, ct);
        if (ausgang != Herkunftsausgang.Geschrieben)
        {
            return Herkunftsschreibung.Ohne(ausgang);
        }

        await _aufgaben.ErhoeheStandAsync(tx, kennung.Wert, gespeichert.Version, benutzer.Id, jetzt, ct);
        var gesetzt = richtung == Aufgabenherkunftsrichtung.Setzen;
        var nummer = await _ereignisse.AufgabeHerkunftAnhaengenAsync(tx, kennung.Wert, benutzer, anwendungId, verweis, gesetzt, jetzt, ct);
        var boards = await _plaetze.LiesBoardsDerAufgabeAsync(tx, kennung.Wert, ct);
        var meldungen = boards.Select(board => new GeschriebenesEreignis(nummer, board, Meldungsart, jetzt, kennung.Wert));
        return new Herkunftsschreibung(Herkunftsausgang.Geschrieben, new Aenderungsmeldungen(meldungen));
    }

    private async Task<Herkunftsausgang> AendereHerkunftAsync(SqlTransaktion tx, Aufgabenkennung kennung, int anwendungId, string verweis,
        Aufgabenherkunftsrichtung richtung, CancellationToken ct)
    {
        if (richtung == Aufgabenherkunftsrichtung.Entfernen)
        {
            await RufeHakenAsync(haken.VorDemSchreiben, ct);
            var entfernt = await _aufgaben.EntferneHerkunftAsync(tx, kennung.Wert, anwendungId, verweis, ct);
            return Ausgang(entfernt);
        }

        var anwendungBesteht = await AnwendungRepository.SperreAsync(tx, anwendungId, ct);
        if (!anwendungBesteht)
        {
            return Herkunftsausgang.AnwendungUnbekannt;
        }

        var bestand = await _aufgaben.ZaehleHerkunftAsync(tx, kennung.Wert, anwendungId, verweis, ct);
        if (bestand.IstVorhanden)
        {
            return Herkunftsausgang.Unveraendert;
        }

        var istVoll = bestand.Anzahl >= HoechstensHerkuenfte;
        if (istVoll)
        {
            return Herkunftsausgang.ZuViele;
        }

        await RufeHakenAsync(haken.VorDemSchreiben, ct);
        await _aufgaben.FuegeHerkunftEinAsync(tx, kennung.Wert, anwendungId, verweis, ct);
        return Herkunftsausgang.Geschrieben;
    }

    private static Herkunftsausgang Ausgang(bool entfernt)
    {
        if (entfernt)
        {
            return Herkunftsausgang.Geschrieben;
        }

        return Herkunftsausgang.Unveraendert;
    }

    private static async Task RufeHakenAsync(Func<CancellationToken, Task>? haken, CancellationToken ct)
    {
        if (haken is not null)
        {
            await haken(ct);
        }
    }
}
