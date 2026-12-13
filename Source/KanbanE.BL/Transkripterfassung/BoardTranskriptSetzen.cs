using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Transkripterfassung;

// „Transkripte erfassen“ eines Boards auf an oder aus stellen (ADR-0087 Entscheidungen 1, 3, 6): eine Handlung, ein Ergebnis — der Stand dieser Handlung. Die Wahl ist vor dem Aufruf
// gelesen (Transkriptwahl); hier läuft alles in einer Transaktion unter der Sperre der Boardzeile: Zeile mit UPDLOCK lesen, bei gleichem Wert nichts schreiben, sonst setzen und genau
// ein Ereignis. Auch ein Wert gleich der Vorgabe ist eine wirksame Wahl: er legt die Zeile an, und das Board folgt der Vorgabe danach nicht mehr.
public sealed class BoardTranskriptSetzen
{
    private readonly Transkriptzugang _zugang;
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Func<CancellationToken, Task>? _vorSperre;
    private readonly Func<string, CancellationToken, Task>? _haken;
    private readonly TranskripterfassungRepository _zeilen;
    private readonly EreignisRepository _ereignisse = new();

    public BoardTranskriptSetzen(string verbindung, Transkriptzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(verbindung, zugang, uhr, verteiler, null, null) { }

    // Haken der Wettlaufproben: vorSperre läuft vor der Sperre der Boardzeile, der Haken „nach-dem-lesen-der-zeile“ nach dem Lesen und vor dem Schreiben.
    internal BoardTranskriptSetzen(string verbindung, Transkriptzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler,
        Func<CancellationToken, Task>? vorSperre, Func<string, CancellationToken, Task>? haken)
    {
        _zeilen = new TranskripterfassungRepository(verbindung);
        _zugang = zugang;
        _uhr = uhr;
        _verteiler = verteiler;
        _vorSperre = vorSperre;
        _haken = haken;
    }

    public async Task<Transkriptergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Einstellungszugriff.Erlaubt vorpruefung, Transkriptwahl.An wahl, CancellationToken ct)
    {
        List<GeschriebenesEreignis> weckrufe = [];
        var ergebnis = await _zugang.UnterSperreAsync(benutzer, vorpruefung.BoardId, tx => SetzeAsync(tx, benutzer, vorpruefung.BoardId, wahl.Erfassen, weckrufe, ct), _vorSperre, ct);
        foreach (var weckruf in weckrufe)
        {
            await _verteiler.MeldenAsync(weckruf);
        }

        return ergebnis;
    }

    private async Task<Transkriptergebnis> SetzeAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int boardId, bool erfassen, List<GeschriebenesEreignis> weckrufe, CancellationToken ct)
    {
        var bisher = await _zeilen.LiesBoardwertUnterSperreAsync(tx, boardId, ct);
        if (_haken is not null)
        {
            await _haken("nach-dem-lesen-der-zeile", ct);
        }

        var vorgabe = await _zeilen.LiesVorgabewertAsync(tx, ct);
        if (bisher == erfassen)
        {
            return new Transkriptergebnis.Unveraendert(boardId, Transkriptregel.Wirksam(vorgabe, bisher));
        }

        var jetzt = _uhr.GetUtcNow();
        await _zeilen.SetzeBoardwertAsync(tx, boardId, erfassen, benutzer.Id, jetzt, ct);
        var alt = Transkriptwahl.Wort(bisher);
        var neu = Transkriptwahl.Wort(erfassen);
        weckrufe.Add(await _ereignisse.TranskripteAnhaengenAsync(tx, boardId, benutzer, alt, neu, jetzt, ct));
        return new Transkriptergebnis.Gesetzt(boardId, Transkriptregel.Wirksam(vorgabe, erfassen), alt, neu);
    }
}
