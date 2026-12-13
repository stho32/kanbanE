using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Boards.Berichtsbasis;

// „Rechnen ab“ setzen oder zurücksetzen (ADR-0085 Entscheidungen 2, 5, 7): eine Ressource, ein Ergebnis — der Stand danach. Die Eingabe ist vor dem Aufruf geprüft (Berichtsbasiseingabe);
// hier läuft alles in einer Transaktion unter der Sperre der Boardzeile. Der gleiche Wert schreibt nichts (kein Ereignis, kein Weckruf); `null` auf einem Board ohne Zeile legt keine an.
public sealed class RechnenAbSetzen
{
    private readonly Berichtsbasiszugang _zugang;
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Func<CancellationToken, Task>? _vorSperre;
    private readonly Func<string, CancellationToken, Task>? _haken;
    private readonly BoardBerichtsbasisRepository _zeilen = new();
    private readonly EreignisRepository _ereignisse = new();

    public RechnenAbSetzen(Berichtsbasiszugang zugang, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(zugang, uhr, verteiler, null, null) { }

    // Haken der Wettlaufproben: vorSperre läuft vor der Sperre der Boardzeile, der Haken „nach-dem-lesen-der-zeile“ nach dem Lesen und vor dem Schreiben.
    internal RechnenAbSetzen(Berichtsbasiszugang zugang, TimeProvider uhr, IEreignisverteiler verteiler, Func<CancellationToken, Task>? vorSperre, Func<string, CancellationToken, Task>? haken)
    {
        _zugang = zugang;
        _uhr = uhr;
        _verteiler = verteiler;
        _vorSperre = vorSperre;
        _haken = haken;
    }

    public async Task<Berichtsbasisergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Einstellungszugriff.Erlaubt vorpruefung, DateOnly? datum, CancellationToken ct)
    {
        List<GeschriebenesEreignis> weckrufe = [];
        var ergebnis = await _zugang.UnterSperreAsync(benutzer, vorpruefung.BoardId, tx => SetzeAsync(tx, benutzer, vorpruefung.BoardId, datum, weckrufe, ct), _vorSperre, ct);
        foreach (var weckruf in weckrufe)
        {
            await _verteiler.MeldenAsync(weckruf);
        }

        return ergebnis;
    }

    private async Task<Berichtsbasisergebnis> SetzeAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int boardId, DateOnly? datum, List<GeschriebenesEreignis> weckrufe, CancellationToken ct)
    {
        var zeile = await _zeilen.LiesZeileAsync(tx, boardId, ct);
        if (_haken is not null)
        {
            await _haken("nach-dem-lesen-der-zeile", ct);
        }

        var bisher = zeile?.RechnenAb;
        if (bisher == datum)
        {
            return new Berichtsbasisergebnis.Unveraendert(boardId, await LiesStandAsync(tx, boardId, ct));
        }

        var jetzt = _uhr.GetUtcNow();
        await _zeilen.SchreibeRechnenAbAsync(tx, boardId, zeile is not null, datum, benutzer.Id, jetzt, ct);
        var weckruf = await _ereignisse.BerichtsbasisAnhaengenAsync(tx, boardId, benutzer, EreignisRepository.RechnenAbGesetzt, Text(bisher), Text(datum), jetzt, ct);
        weckrufe.Add(weckruf);
        return new Berichtsbasisergebnis.Gesetzt(boardId, await LiesStandAsync(tx, boardId, ct));
    }

    private static string? Text(DateOnly? datum) => datum?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    internal static async Task<Berichtsbasisstand> LiesStandAsync(SqlTransaktion tx, int boardId, CancellationToken ct) =>
        await Boardberichtsbasis.LiesAsync(tx, boardId, ct) ?? throw new InvalidOperationException("Das Board hat keine aktive Spalte.");
}
