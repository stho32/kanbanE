using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Boards.Termine;

// Einen Termin entfernen (ADR-0084 Entscheidungen 2, 3, 5): unter der Sperre der Boardzeile zuerst der Termin (immer mit BoardId gesucht), dann der Stand (Version) wie beim Ändern — wer einen
// älteren Stand sah, entfernt die inzwischen geänderte Zeile nicht (Befund Muss, Datenverlust). Ein zweites Entfernen findet nichts und schreibt nichts.
public sealed class TerminEntfernen(Terminzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler)
{
    private readonly BoardTerminRepository _termine = new();
    private readonly EreignisRepository _ereignisse = new();

    // Der Wettlaufhaken der Proben: läuft nach der Prüfung und vor dem Schreiben, mitten in der Sperre.
    internal Func<string, CancellationToken, Task>? Haken { get; init; }

    public async Task<Terminergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Einstellungszugriff.Erlaubt vorpruefung, int terminId, long? version, CancellationToken ct)
    {
        if (version is null)
        {
            return new Terminergebnis.AngabeFehlt(vorpruefung.BoardId);
        }

        var versionsfehler = Termineingabepruefung.PruefeVersion(version.Value);
        if (versionsfehler is not null)
        {
            return new Terminergebnis.WertAbgewiesen(vorpruefung.BoardId, versionsfehler);
        }

        List<GeschriebenesEreignis> weckrufe = [];
        var ergebnis = await zugang.UnterSperreAsync(benutzer, vorpruefung.BoardId, tx => EntferneAsync(tx, benutzer, vorpruefung.BoardId, terminId, (int)version.Value, weckrufe, ct), ct);
        foreach (var weckruf in weckrufe)
        {
            await verteiler.MeldenAsync(weckruf);
        }

        return ergebnis;
    }

    private async Task<Terminergebnis> EntferneAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int boardId, int terminId, int version, List<GeschriebenesEreignis> weckrufe,
        CancellationToken ct)
    {
        var gespeichert = await _termine.LiesAsync(tx, boardId, terminId, ct);
        if (gespeichert is null)
        {
            return new Terminergebnis.TerminUnbekannt(boardId);
        }

        if (gespeichert.Version != version)
        {
            return new Terminergebnis.Veraltet(boardId);
        }

        if (Haken is not null)
        {
            await Haken("vor-schreiben", ct);
        }

        var istEntfernt = await _termine.EntferneAsync(tx, boardId, terminId, version, ct);
        if (!istEntfernt)
        {
            return new Terminergebnis.Veraltet(boardId);
        }

        weckrufe.Add(await _ereignisse.TerminAnhaengenAsync(tx, boardId, benutzer, EreignisRepository.TerminEntfernt, terminId, uhr.GetUtcNow(), ct));
        return new Terminergebnis.Entfernt(boardId, terminId);
    }
}
