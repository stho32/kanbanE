using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Boards.Berichtsbasis;

// „Erledigt heißt“ setzen oder zurücksetzen (ADR-0085 Entscheidungen 2, 3, 5, 7): die Spalte als Id, `null` folgt wieder der Abschlussspalte. Unter der Sperre der Boardzeile wird die Spalte
// mit der Id des Boards und als aktive gesucht — fremde, entfernte und erfundene Spalte sind derselbe Ausgang. Die Spalte, die gerade die Abschlussspalte ist, zu setzen ist eine Änderung
// (sie hält fest, auch wenn sich die Abschlussspalte später ändert). Die gleiche Wahl schreibt nichts.
public sealed class ErledigtHeisstSetzen
{
    private readonly Berichtsbasiszugang _zugang;
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Func<CancellationToken, Task>? _vorSperre;
    private readonly Func<string, CancellationToken, Task>? _haken;
    private readonly BoardBerichtsbasisRepository _zeilen = new();
    private readonly EreignisRepository _ereignisse = new();

    public ErledigtHeisstSetzen(Berichtsbasiszugang zugang, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(zugang, uhr, verteiler, null, null) { }

    // Haken der Wettlaufproben: vorSperre vor der Sperre der Boardzeile, „nach-dem-suchen-der-spalte“ nach der Suche und vor dem Schreiben.
    internal ErledigtHeisstSetzen(Berichtsbasiszugang zugang, TimeProvider uhr, IEreignisverteiler verteiler, Func<CancellationToken, Task>? vorSperre, Func<string, CancellationToken, Task>? haken)
    {
        _zugang = zugang;
        _uhr = uhr;
        _verteiler = verteiler;
        _vorSperre = vorSperre;
        _haken = haken;
    }

    public async Task<Berichtsbasisergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Einstellungszugriff.Erlaubt vorpruefung, int? spalteId, CancellationToken ct)
    {
        List<GeschriebenesEreignis> weckrufe = [];
        var ergebnis = await _zugang.UnterSperreAsync(benutzer, vorpruefung.BoardId, tx => SetzeAsync(tx, benutzer, vorpruefung.BoardId, spalteId, weckrufe, ct), _vorSperre, ct);
        foreach (var weckruf in weckrufe)
        {
            await _verteiler.MeldenAsync(weckruf);
        }

        return ergebnis;
    }

    private async Task<Berichtsbasisergebnis> SetzeAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int boardId, int? spalteId, List<GeschriebenesEreignis> weckrufe, CancellationToken ct)
    {
        if (spalteId is int gewollt)
        {
            var gibtEs = await _zeilen.GibtEsSpalteAsync(tx, boardId, gewollt, ct);
            if (!gibtEs)
            {
                return new Berichtsbasisergebnis.SpalteUnbekannt(boardId);
            }
        }

        var zeile = await _zeilen.LiesZeileAsync(tx, boardId, ct);
        if (_haken is not null)
        {
            await _haken("nach-dem-suchen-der-spalte", ct);
        }

        var bisher = zeile?.ErledigtSpalteId;
        if (bisher == spalteId)
        {
            return new Berichtsbasisergebnis.Unveraendert(boardId, await RechnenAbSetzen.LiesStandAsync(tx, boardId, ct));
        }

        var jetzt = _uhr.GetUtcNow();
        await _zeilen.SchreibeErledigtSpalteAsync(tx, boardId, zeile is not null, spalteId, benutzer.Id, jetzt, ct);
        var weckruf = await _ereignisse.BerichtsbasisAnhaengenAsync(tx, boardId, benutzer, EreignisRepository.ErledigtHeisstGesetzt, bisher, spalteId, jetzt, ct);
        weckrufe.Add(weckruf);
        return new Berichtsbasisergebnis.Gesetzt(boardId, await RechnenAbSetzen.LiesStandAsync(tx, boardId, ct));
    }
}
