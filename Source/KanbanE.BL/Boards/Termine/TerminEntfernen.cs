using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Boards.Termine;

// Einen Termin entfernen (ADR-0084 Entscheidungen 2, 3): unter der Sperre der Boardzeile, der Termin immer mit BoardId gesucht; ein zweites Entfernen findet nichts und schreibt nichts.
public sealed class TerminEntfernen(Terminzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler)
{
    private readonly BoardTerminRepository _termine = new();
    private readonly EreignisRepository _ereignisse = new();

    // Der Wettlaufhaken der Proben: läuft nach der Prüfung und vor dem Schreiben, mitten in der Sperre.
    internal Func<string, CancellationToken, Task>? Haken { get; init; }

    public async Task<Terminergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Einstellungszugriff.Erlaubt vorpruefung, int terminId, CancellationToken ct)
    {
        List<GeschriebenesEreignis> weckrufe = [];
        var ergebnis = await zugang.UnterSperreAsync(benutzer, vorpruefung.BoardId, tx => EntferneAsync(tx, benutzer, vorpruefung.BoardId, terminId, weckrufe, ct), ct);
        foreach (var weckruf in weckrufe)
        {
            await verteiler.MeldenAsync(weckruf);
        }

        return ergebnis;
    }

    private async Task<Terminergebnis> EntferneAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int boardId, int terminId, List<GeschriebenesEreignis> weckrufe,
        CancellationToken ct)
    {
        var gespeichert = await _termine.LiesAsync(tx, boardId, terminId, ct);
        if (gespeichert is null)
        {
            return new Terminergebnis.TerminUnbekannt(boardId);
        }

        if (Haken is not null)
        {
            await Haken("vor-schreiben", ct);
        }

        await _termine.EntferneAsync(tx, boardId, terminId, ct);
        weckrufe.Add(await _ereignisse.TerminAnhaengenAsync(tx, boardId, benutzer, EreignisRepository.TerminEntfernt, terminId, uhr.GetUtcNow(), ct));
        return new Terminergebnis.Entfernt(boardId, terminId);
    }
}
