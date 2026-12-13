using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Transkripterfassung;

// „Transkripte erfassen“ eines Boards zurück auf die Vorgabe der Instanz (ADR-0087 Entscheidungen 1, 3, 6): die Zeile des Boards wird gelöscht, nie durch den heutigen Vorgabewert ersetzt —
// so folgt das Board jedem späteren Wechsel der Vorgabe. Ohne eigenen Wert geschieht nichts. Die Handlung hat keinen Körper; Sperre, Zugang und Ergebnis sind die des Wählens.
public sealed class BoardTranskriptZuruecksetzen
{
    private readonly Transkriptzugang _zugang;
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Func<CancellationToken, Task>? _vorSperre;
    private readonly Func<string, CancellationToken, Task>? _haken;
    private readonly TranskripterfassungRepository _zeilen;
    private readonly EreignisRepository _ereignisse = new();

    public BoardTranskriptZuruecksetzen(string verbindung, Transkriptzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(verbindung, zugang, uhr, verteiler, null, null) { }

    // Haken der Wettlaufproben wie beim Wählen.
    internal BoardTranskriptZuruecksetzen(string verbindung, Transkriptzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler,
        Func<CancellationToken, Task>? vorSperre, Func<string, CancellationToken, Task>? haken)
    {
        _zeilen = new TranskripterfassungRepository(verbindung);
        _zugang = zugang;
        _uhr = uhr;
        _verteiler = verteiler;
        _vorSperre = vorSperre;
        _haken = haken;
    }

    public async Task<Transkriptergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Einstellungszugriff.Erlaubt vorpruefung, CancellationToken ct)
    {
        List<GeschriebenesEreignis> weckrufe = [];
        var ergebnis = await _zugang.UnterSperreAsync(benutzer, vorpruefung.BoardId, tx => SetzeZurueckAsync(tx, benutzer, vorpruefung.BoardId, weckrufe, ct), _vorSperre, ct);
        foreach (var weckruf in weckrufe)
        {
            await _verteiler.MeldenAsync(weckruf);
        }

        return ergebnis;
    }

    private async Task<Transkriptergebnis> SetzeZurueckAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int boardId, List<GeschriebenesEreignis> weckrufe, CancellationToken ct)
    {
        var bisher = await _zeilen.LiesBoardwertUnterSperreAsync(tx, boardId, ct);
        if (_haken is not null)
        {
            await _haken("nach-dem-lesen-der-zeile", ct);
        }

        var vorgabe = await _zeilen.LiesVorgabewertAsync(tx, ct);
        if (bisher is null)
        {
            return new Transkriptergebnis.Unveraendert(boardId, Transkriptregel.Wirksam(vorgabe, null));
        }

        await _zeilen.LoescheBoardwertAsync(tx, boardId, ct);
        var alt = Transkriptwahl.Wort(bisher);
        var neu = Transkriptwahl.Wort(null);
        weckrufe.Add(await _ereignisse.TranskripteAnhaengenAsync(tx, boardId, benutzer, alt, neu, _uhr.GetUtcNow(), ct));
        return new Transkriptergebnis.Gesetzt(boardId, Transkriptregel.Wirksam(vorgabe, null), alt, neu);
    }
}
