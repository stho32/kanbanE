using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Boards.Spalten;

// Die fünf Einstellungen einer Spalte setzen (ADR-0103 Entscheidungen 2, 6 und 8, A00158): eine Handlung, ein Ergebnis — der ganze Stand danach, nie der gesendete Wunsch. Die Änderung ist vor dem
// Aufruf gelesen und gegen die Wertregeln geprüft (Spalteneinstellungseingabe); hier läuft alles in einer Transaktion unter der Sperre der Boardzeile: die Spaltenzeile mit UPDLOCK lesen, mischen,
// nur die geänderten Felder schreiben, ein Ereignis. Eine Handlung, die den Stand nicht ändert, schreibt nichts und meldet nichts. Eine WIP-Grenze unter der heutigen Kartenzahl ist erlaubt.
public sealed class SpalteEinstellen
{
    private readonly Spaltenzugang _zugang;
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Func<CancellationToken, Task>? _vorSperre;
    private readonly Func<string, CancellationToken, Task>? _haken;
    private readonly SpaltenRepository _spalten = new();
    private readonly EreignisRepository _ereignisse = new();

    public SpalteEinstellen(Spaltenzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(zugang, uhr, verteiler, null, null) { }

    // Haken der Wettlaufproben: vorSperre läuft vor der Sperre der Boardzeile, der Haken „nach-dem-lesen-der-spalte“ nach dem Lesen der Spaltenzeile und vor dem Schreiben.
    internal SpalteEinstellen(Spaltenzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler, Func<CancellationToken, Task>? vorSperre, Func<string, CancellationToken, Task>? haken)
    {
        _zugang = zugang;
        _uhr = uhr;
        _verteiler = verteiler;
        _vorSperre = vorSperre;
        _haken = haken;
    }

    public async Task<Spaltenergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Spaltenzugriff.Erlaubt vorpruefung, int spalteId, Spalteneinstellungsaenderung aenderung,
        CancellationToken ct)
    {
        List<GeschriebenesEreignis> weckrufe = [];
        var ergebnis = await _zugang.UnterSperreAsync(benutzer, vorpruefung.BoardId,
            tx => StelleEinAsync(tx, benutzer, vorpruefung.BoardId, spalteId, aenderung, weckrufe, ct), _vorSperre, ct);
        foreach (var weckruf in weckrufe)
        {
            await _verteiler.MeldenAsync(weckruf);
        }

        return ergebnis;
    }

    private async Task<Spaltenergebnis> StelleEinAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int boardId, int spalteId, Spalteneinstellungsaenderung aenderung,
        List<GeschriebenesEreignis> weckrufe, CancellationToken ct)
    {
        var alt = await _spalten.LiesEinstellungGesperrtAsync(tx, boardId, spalteId, ct);
        if (alt is null)
        {
            return new Spaltenergebnis.SpalteUnbekannt(boardId);
        }

        if (_haken is not null)
        {
            await _haken("nach-dem-lesen-der-spalte", ct);
        }

        var mischung = Spalteneinstellungsmischung.Mische(alt, aenderung);
        if (mischung.IstUnveraendert)
        {
            return new Spaltenergebnis.EinstellungUnveraendert(spalteId, alt);
        }

        var jetzt = _uhr.GetUtcNow();
        await _spalten.SetzeEinstellungAsync(tx, boardId, spalteId, mischung.Neu, mischung.Wechsel, benutzer.Id, jetzt, ct);
        weckrufe.Add(await _ereignisse.SpalteEingestelltAnhaengenAsync(tx, boardId, benutzer, spalteId, mischung.Wechsel, jetzt, ct));
        return new Spaltenergebnis.Eingestellt(boardId, spalteId, mischung.Neu, mischung.Wechsel.Select(wechsel => wechsel.Feld).ToList());
    }
}
