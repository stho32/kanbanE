using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Boards.Fever;

// Die Fever-Einstellungen ändern (ADR-0086 Entscheidungen 3, 5, 7): eine Handlung, ein Ergebnis — der ganze Stand danach. Die Änderung ist vor dem Aufruf gelesen und gegen die Wertregeln
// geprüft (Fevereingabe); hier läuft alles in einer Transaktion unter der Sperre der Boardzeile: Zeile mit UPDLOCK lesen, mischen, Zonen am gemischten Stand prüfen, nur die Spalten der
// geänderten Felder schreiben, ein Ereignis. Eine Handlung, die den Stand nicht ändert, schreibt nichts und meldet nichts; `null` auf einem Feld ohne Wert legt keine Zeile an.
public sealed class FeverSetzen
{
    private readonly Feverzugang _zugang;
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Func<CancellationToken, Task>? _vorSperre;
    private readonly Func<string, CancellationToken, Task>? _haken;
    private readonly BoardFeverRepository _zeilen = new();
    private readonly EreignisRepository _ereignisse = new();

    public FeverSetzen(Feverzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(zugang, uhr, verteiler, null, null) { }

    // Haken der Wettlaufproben: vorSperre läuft vor der Sperre der Boardzeile, der Haken „nach-dem-lesen-der-zeile“ nach dem Lesen und vor dem Schreiben.
    internal FeverSetzen(Feverzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler, Func<CancellationToken, Task>? vorSperre, Func<string, CancellationToken, Task>? haken)
    {
        _zugang = zugang;
        _uhr = uhr;
        _verteiler = verteiler;
        _vorSperre = vorSperre;
        _haken = haken;
    }

    public async Task<Feverergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Einstellungszugriff.Erlaubt vorpruefung, Feveraenderung aenderung, CancellationToken ct)
    {
        List<GeschriebenesEreignis> weckrufe = [];
        var ergebnis = await _zugang.UnterSperreAsync(benutzer, vorpruefung.BoardId, tx => SetzeAsync(tx, benutzer, vorpruefung.BoardId, aenderung, weckrufe, ct), _vorSperre, ct);
        foreach (var weckruf in weckrufe)
        {
            await _verteiler.MeldenAsync(weckruf);
        }

        return ergebnis;
    }

    private async Task<Feverergebnis> SetzeAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int boardId, Feveraenderung aenderung, List<GeschriebenesEreignis> weckrufe, CancellationToken ct)
    {
        var zeile = await _zeilen.LiesZeileAsync(tx, boardId, ct);
        if (_haken is not null)
        {
            await _haken("nach-dem-lesen-der-zeile", ct);
        }

        var mischung = Fevermischung.Mische(zeile ?? Feverzeile.Leer, aenderung);
        switch (mischung)
        {
            case Fevermischungsergebnis.ZonenUngueltig:
                return new Feverergebnis.WertUngueltig(boardId, Fevereingabe.ZonenUngueltig);
            case Fevermischungsergebnis.Unveraendert:
                return new Feverergebnis.Unveraendert(boardId, await LiesStandAsync(tx, boardId, ct));
            case Fevermischungsergebnis.Geaendert geaendert:
                var jetzt = _uhr.GetUtcNow();
                await _zeilen.SchreibeAsync(tx, boardId, zeile is not null, geaendert.Neu, geaendert.Wechsel.Select(wechsel => wechsel.Feld).ToList(), benutzer.Id, jetzt, ct);
                weckrufe.Add(await _ereignisse.FeverAnhaengenAsync(tx, boardId, benutzer, geaendert.Wechsel, jetzt, ct));
                return new Feverergebnis.Gesetzt(boardId, await LiesStandAsync(tx, boardId, ct), geaendert.Wechsel.Select(wechsel => wechsel.Feld).ToList());
            default:
                throw new InvalidOperationException("Das Ergebnis der Mischung ist unbekannt.");
        }
    }

    internal static async Task<Fevereinstellung> LiesStandAsync(SqlTransaktion tx, int boardId, CancellationToken ct) =>
        await Boardfever.LiesAsync(tx, boardId, ct) ?? throw new InvalidOperationException("Das Board ist unter der Sperre nicht mehr aktiv.");
}
