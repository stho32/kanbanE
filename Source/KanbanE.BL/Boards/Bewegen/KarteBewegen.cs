using System.Text.Json;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Boards.Bewegen;

public sealed class KarteBewegen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
{
    private readonly RechteRepository _rechte = new(verbindung);
    private readonly SqlZugriff _sql = new();
    private readonly PlatzRepository _plaetze = new();
    private readonly EreignisRepository _ereignisse = new();

    public Task<Bewegungsergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, string slug, JsonElement roh, CancellationToken ct = default) =>
        AusfuehrenAsync(benutzer, slug, roh, null, ct);

    // Das Board, das der Benutzer unter dieser Adresse sieht: Das Protokoll nennt jede Abweisung mit seiner Id, nie mit der Adresse.
    public async Task<int?> LiesBoardIdAsync(AngemeldeterBenutzer benutzer, string slug, CancellationToken ct = default)
    {
        var board = await _rechte.FindeSichtbaresAsync(benutzer, slug, ct);
        return board?.Id;
    }

    internal async Task<Bewegungsergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, string slug, JsonElement roh,
        Bewegungsschritte? schritte, CancellationToken ct = default)
    {
        var board = await _rechte.FindeSichtbaresAsync(benutzer, slug, ct);
        var (anfrage, grund) = Bewegungsform.Pruefe(roh);
        if (anfrage is null)
        {
            return new Bewegungsergebnis.UngueltigeForm(grund!, board?.Id);
        }

        if (board is null)
        {
            return new Bewegungsergebnis.ZugOhneSichtbaresBoard();
        }

        var darfBearbeiten = RechteRepository.Darf(benutzer, board, Boardstufe.Bearbeiten);
        if (!darfBearbeiten)
        {
            return new Bewegungsergebnis.ZugOhneBearbeitungsrecht(board.Id, anfrage.Aufgabe);
        }

        var gespeichert = await _sql.MitVerbindungAsync(verbindung, sql => sql.InTransaktionAsync(
            tx => SpeichereAsync(tx, benutzer, board.Id, anfrage, schritte, ct), ct), ct);
        if (gespeichert.Ereignis is not null)
        {
            await verteiler.MeldenAsync(gespeichert.Ereignis);
        }

        return gespeichert.Ergebnis;
    }

    private async Task<GespeicherterZug> SpeichereAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int board,
        Bewegungsanfrage anfrage, Bewegungsschritte? schritte, CancellationToken ct)
    {
        var hatBoard = await _plaetze.SperreBoardAsync(tx, board, ct);
        if (!hatBoard)
        {
            return new(new Bewegungsergebnis.ZugOhneSichtbaresBoard(), null);
        }

        var ziel = await _plaetze.LiesZielspalteAsync(tx, board, anfrage.Spalte, ct);
        if (ziel is null)
        {
            return new(new Bewegungsergebnis.ZugInUnzulaessigeSpalte(board, anfrage.Aufgabe), null);
        }

        var ort = await _plaetze.LiesOrtAsync(tx, board, anfrage.Aufgabe, ziel, ct);
        if (ort is null)
        {
            return new(new Bewegungsergebnis.AufgabeNichtGefunden(board, anfrage.Aufgabe), null);
        }

        if (schritte is not null)
        {
            await schritte.NachDemLesen(tx);
        }

        return await VerlegeMitEreignisAsync(tx, benutzer, board, anfrage, ort, schritte, ct);
    }

    private async Task<GespeicherterZug> VerlegeMitEreignisAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int board,
        Bewegungsanfrage anfrage, Bewegungsort ort, Bewegungsschritte? schritte, CancellationToken ct)
    {
        var platzieren = new Platzieren(_plaetze);
        var wurdeVerlegt = await platzieren.AnAsync(tx, board, anfrage.Aufgabe, ort, anfrage.Index, ct);
        var ergebnis = new Bewegungsergebnis.Bewegt(board, anfrage.Aufgabe, new(ort.Von.Id, ort.Von.Name),
            new(ort.Nach.Id, ort.Nach.Name), wurdeVerlegt);
        if (!wurdeVerlegt)
        {
            return new(ergebnis, null);
        }

        if (schritte is not null)
        {
            await schritte.NachDemVerlegen(tx);
        }

        var wechsel = new Wechsel(anfrage.Aufgabe, board, ort.Von.Id, ort.Nach.Id, benutzer.Id, benutzer.HandelndePersonId, uhr.GetUtcNow());
        var ereignis = await HaengeWechselAnOderMeldeUmsortierenAsync(tx, wechsel, ct);
        return new(ergebnis, ereignis);
    }

    private Task<GeschriebenesEreignis> HaengeWechselAnOderMeldeUmsortierenAsync(SqlTransaktion tx, Wechsel wechsel, CancellationToken ct)
    {
        var wechseltDieSpalte = wechsel.Von != wechsel.Nach;
        if (wechseltDieSpalte)
        {
            return _ereignisse.WechselAnhaengenAsync(tx, wechsel, ct);
        }

        return _ereignisse.UmgeordnetMeldenAsync(tx, wechsel, ct);
    }

    private sealed record GespeicherterZug(Bewegungsergebnis Ergebnis, GeschriebenesEreignis? Ereignis);
}

internal sealed record Bewegungsschritte(Func<SqlTransaktion, Task> NachDemLesen, Func<SqlTransaktion, Task> NachDemVerlegen);
