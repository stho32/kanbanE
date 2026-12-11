using System.Text.Json;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Ereignisse.Nachtragen;

namespace KanbanE.BL.Boards.Bewegen;

public sealed class KarteBewegen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
{
    private readonly RechteRepository _rechte = new(verbindung);
    private readonly SqlZugriff _sql = new();
    private readonly PlatzRepository _plaetze = new();
    private readonly EreignisRepository _ereignisse = new();
    private readonly VerlaufsgrenzeRepository _verlauf = new();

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

        // Nachtragsrecht vor jeder Zustandsprüfung (ADR-0074): ein Nichtadministrator erfährt über Uhr und Verlauf nichts.
        // Die Uhr liest erst SpeichereAsync unter der Boardsperre: sonst überholt ein später gestarteter Zug den früheren und schreibt mit älterem Zeitpunkt (Muss B1).
        var darfAdministrieren = RechteRepository.Darf(benutzer, board, Boardstufe.Administrator);
        var fehltDasNachtragsrecht = anfrage.Nachtrag is not null && !darfAdministrieren;
        if (fehltDasNachtragsrecht)
        {
            return new Bewegungsergebnis.ZugOhneNachtragsrecht(board.Id, anfrage.Aufgabe);
        }

        if (schritte?.VorDerBoardsperre is not null)
        {
            await schritte.VorDerBoardsperre();
        }

        var gespeichert = await _sql.MitVerbindungAsync(verbindung, sql => sql.InTransaktionAsync(
            tx => SpeichereAsync(tx, benutzer, board.Id, anfrage, schritte, ct), ct), ct);
        if (gespeichert.Ereignis is not null)
        {
            await verteiler.MeldenAsync(gespeichert.Ereignis);
        }

        return gespeichert.Ergebnis;
    }

    private static Bewegungsergebnis WeiseNachtragAb(Nachtragsergebnis entscheidung, int board, Guid aufgabe) => entscheidung switch
    {
        Nachtragsergebnis.OhneRecht => new Bewegungsergebnis.ZugOhneNachtragsrecht(board, aufgabe),
        Nachtragsergebnis.Zukunft => new Bewegungsergebnis.ZugMitAbgewiesenemZeitpunkt(Nachtragscodes.Zukunft, board, aufgabe),
        Nachtragsergebnis.ZuFrueh => new Bewegungsergebnis.ZugMitAbgewiesenemZeitpunkt(Nachtragscodes.ZuFrueh, board, aufgabe),
        _ => throw new InvalidOperationException("Der Ausgang der Nachtragsentscheidung ist unbekannt.")
    };

    private async Task<GespeicherterZug> SpeichereAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int board,
        Bewegungsanfrage anfrage, Bewegungsschritte? schritte, CancellationToken ct)
    {
        var hatBoard = await _plaetze.SperreBoardAsync(tx, board, ct);
        if (!hatBoard)
        {
            return new(new Bewegungsergebnis.ZugOhneSichtbaresBoard(), null);
        }

        // Schreibzeit und Zeitpunkt entstehen unter der Sperre, in der Reihenfolge der Schreibung; der Toleranzfall (bis 60 s vor der Schreibzeit gilt als Schreibzeit) auch.
        var entscheidung = Nachtragsentscheidung.Treffe(anfrage.Nachtrag, uhr.GetUtcNow(), darfAdministrieren: true);
        if (entscheidung is not Nachtragsergebnis.Entschieden entschieden)
        {
            return new(WeiseNachtragAb(entscheidung, board, anfrage.Aufgabe), null);
        }

        var zeit = entschieden.Zeitangabe;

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

        // Gelesen unter der Boardsperre: ein gleichzeitiger Nachtrag derselben Aufgabe ist damit schon geschrieben oder wartet.
        var liegtVorDemVerlauf = zeit.Nachgetragen && await _verlauf.LiegtVorVerlaufAsync(tx, anfrage.Aufgabe, board, zeit.Zeitpunkt, ct);
        if (liegtVorDemVerlauf)
        {
            return new(new Bewegungsergebnis.ZugVorDemVerlauf(board, anfrage.Aufgabe), null);
        }

        return await VerlegeMitEreignisAsync(tx, benutzer, board, anfrage, ort, zeit, schritte, ct);
    }

    private async Task<GespeicherterZug> VerlegeMitEreignisAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int board,
        Bewegungsanfrage anfrage, Bewegungsort ort, Zeitangabe zeit, Bewegungsschritte? schritte, CancellationToken ct)
    {
        var platzieren = new Platzieren(_plaetze);
        var wurdeVerlegt = await platzieren.AnAsync(tx, board, anfrage.Aufgabe, ort, anfrage.Index, ct);
        var schreibtNachgetragenenWechsel = wurdeVerlegt && zeit.Nachgetragen && ort.Von.Id != ort.Nach.Id;
        var ergebnis = new Bewegungsergebnis.Bewegt(board, anfrage.Aufgabe, new(ort.Von.Id, ort.Von.Name),
            new(ort.Nach.Id, ort.Nach.Name), wurdeVerlegt, schreibtNachgetragenenWechsel);
        if (!wurdeVerlegt)
        {
            return new(ergebnis, null);
        }

        if (schritte is not null)
        {
            await schritte.NachDemVerlegen(tx);
        }

        var wechsel = new Wechsel(anfrage.Aufgabe, board, ort.Von.Id, ort.Nach.Id, benutzer.Id, benutzer.HandelndePersonId, zeit);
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

internal sealed record Bewegungsschritte(Func<SqlTransaktion, Task> NachDemLesen, Func<SqlTransaktion, Task> NachDemVerlegen, Func<Task>? VorDerBoardsperre = null);
