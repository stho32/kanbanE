using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Commits;

// Eine Transaktion je Aufruf (A00147, Angriffsmatrix I0122 R11, T1–T10): Sperre der Aufgabe, Sichtbarkeit (404, dieselbe Frage wie die Leseantwort), Recht (403),
// Sperre der Anwendungen in aufsteigender Id, Bestand, Auswahl, Obergrenze, eine Einfügung, eine Historienzeile. Kein Versionssprung: die Aufgabe selbst bleibt
// unberührt. Alles wird geprüft, bevor etwas geschrieben wird; jede Abweisung hinterlässt keine Spur.
internal sealed class CommitsTransaktion(string verbindung, Commitshaken haken)
{
    private const string Meldungsart = "aufgabe.geaendert";

    private readonly SqlZugriff _sql = new();
    private readonly AufgabenRepository _aufgaben = new();
    private readonly PlatzRepository _plaetze = new();
    private readonly AufgabeCommitRepository _commits = new();
    private readonly EreignisRepository _ereignisse = new();

    public Task<Commitsschreibung> SchreibeAsync(AngemeldeterBenutzer benutzer, Aufgabenkennung kennung, IReadOnlyList<Commitzeile> aufruf,
        DateTimeOffset jetzt, CancellationToken ct) =>
        _sql.MitVerbindungAsync(verbindung, sql => sql.InTransaktionAsync(tx => SchreibeUnterSperreAsync(tx, benutzer, kennung, aufruf, jetzt, ct), ct), ct);

    private async Task<Commitsschreibung> SchreibeUnterSperreAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, Aufgabenkennung kennung,
        IReadOnlyList<Commitzeile> aufruf, DateTimeOffset jetzt, CancellationToken ct)
    {
        var gespeichert = await _aufgaben.SperreStandAsync(tx, kennung.Wert, ct);
        var plaetze = await _plaetze.LiesSichtbareDerAufgabeAsync(tx, benutzer, kennung.Wert, ct);
        var siehtDieAufgabe = gespeichert is not null && await SiehtDieAufgabeAsync(tx, benutzer, plaetze, kennung, ct);
        if (!siehtDieAufgabe)
        {
            return Commitsschreibung.Ohne(Commitsausgang.NichtGefunden);
        }

        var darfBearbeiten = Bearbeitungsrecht.Gilt(benutzer, plaetze);
        if (!darfBearbeiten)
        {
            return Commitsschreibung.Ohne(Commitsausgang.OhneBearbeitungsrecht);
        }

        var bestehenAlleAnwendungen = await SperreAnwendungenAufsteigendAsync(tx, aufruf, ct);
        if (!bestehenAlleAnwendungen)
        {
            return Commitsschreibung.Ohne(Commitsausgang.AnwendungUnbekannt);
        }

        var bestand = await _commits.LiesBestandAsync(tx, kennung.Wert, ct);
        await RufeHakenAsync(haken.NachDemLesenDesBestands, ct);
        var auswahl = Commitauswahl.Waehle(bestand.Zeilen, aufruf);
        if (auswahl.IstZuVoll)
        {
            return Commitsschreibung.Ohne(Commitsausgang.ZuVieleAnDerAufgabe);
        }

        if (auswahl.Neue.Count == 0)
        {
            return new Commitsschreibung(Commitsausgang.Unveraendert, 0, auswahl.Uebersprungen, new Aenderungsmeldungen([]));
        }

        await _commits.FuegeEinAsync(tx, kennung.Wert, bestand.HoechsteNr, auswahl.Neue, ct);
        await RufeHakenAsync(haken.VorDerHistorie, ct);
        var nummer = await _ereignisse.AufgabeCommitsAnhaengenAsync(tx, kennung.Wert, benutzer, auswahl.Neue, jetzt, ct);
        var boards = await _plaetze.LiesBoardsDerAufgabeAsync(tx, kennung.Wert, ct);
        var meldungen = boards.Select(board => new GeschriebenesEreignis(nummer, board, Meldungsart, jetzt, kennung.Wert));
        return new Commitsschreibung(Commitsausgang.Hinterlegt, auswahl.Neue.Count, auswahl.Uebersprungen, new Aenderungsmeldungen(meldungen));
    }

    // Dieselbe Frage wie AufgabeLesen: der Superadmin sieht eine Aufgabe ohne eigenen Platz, nur nicht auf einem archivierten Board (R00108).
    private async Task<bool> SiehtDieAufgabeAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, SichtbarePlaetze plaetze, Aufgabenkennung kennung,
        CancellationToken ct)
    {
        if (plaetze.Platzanzahl > 0)
        {
            return true;
        }

        if (!benutzer.IstSuperadmin)
        {
            return false;
        }

        var liegtVerborgen = await _plaetze.LiegtAufArchiviertemBoardAsync(tx, kennung.Wert, ct);
        return !liegtVerborgen;
    }

    // Feste Folge aufsteigend nach Id, unabhängig von der Reihenfolge der Elemente: zwei Aufrufe mit denselben Anwendungen warten nie kreuzweise (T7).
    private async Task<bool> SperreAnwendungenAufsteigendAsync(SqlTransaktion tx, IReadOnlyList<Commitzeile> aufruf, CancellationToken ct)
    {
        var ids = aufruf.Select(zeile => zeile.AnwendungId).Distinct().Order().ToList();
        var istErste = true;
        foreach (var id in ids)
        {
            var besteht = await AnwendungRepository.SperreAsync(tx, id, ct);
            if (!besteht)
            {
                return false;
            }

            if (istErste)
            {
                await RufeHakenAsync(haken.NachDerErstenAnwendungssperre, ct);
                istErste = false;
            }
        }

        return true;
    }

    private static async Task RufeHakenAsync(Func<CancellationToken, Task>? haken, CancellationToken ct)
    {
        if (haken is not null)
        {
            await haken(ct);
        }
    }
}
