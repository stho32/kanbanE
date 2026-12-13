using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Boards.Termine;

// Einen Termin setzen (ADR-0084 Entscheidungen 2, 3, 5; Angriffsmatrix I0079 E1): erst die Form und die Werte ohne Sperre, dann unter der Sperre der Boardzeile Name vergeben → zu viele
// (höchstens 20 je Board) → schreiben. Abgewiesene Aufrufe schreiben nichts, auch keine verbrannte Identität: eingefügt wird erst nach allen Prüfungen.
public sealed class TerminAnlegen(Terminzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler)
{
    internal const int HoechstzahlJeBoard = 20;

    private readonly BoardTerminRepository _termine = new();
    private readonly EreignisRepository _ereignisse = new();

    // Der Wettlaufhaken der Proben: läuft nach allen Prüfungen und vor dem Schreiben, mitten in der Sperre.
    internal Func<string, CancellationToken, Task>? Haken { get; init; }

    public async Task<Terminergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Einstellungszugriff.Erlaubt vorpruefung, string? name, string? datum, string? farbe, string? linie,
        string? staerke, CancellationToken ct)
    {
        var geprueft = Termineingabepruefung.Pruefe(name, datum, farbe, linie, staerke);
        if (geprueft is not Termineingabeergebnis.Gueltig { Eingabe: var eingabe })
        {
            return Terminabweisung.Von(vorpruefung.BoardId, geprueft);
        }

        List<GeschriebenesEreignis> weckrufe = [];
        var ergebnis = await zugang.UnterSperreAsync(benutzer, vorpruefung.BoardId, tx => LegeAnAsync(tx, benutzer, vorpruefung.BoardId, eingabe, weckrufe, ct), ct);
        foreach (var weckruf in weckrufe)
        {
            await verteiler.MeldenAsync(weckruf);
        }

        return ergebnis;
    }

    private async Task<Terminergebnis> LegeAnAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int boardId, Termineingabe eingabe, List<GeschriebenesEreignis> weckrufe,
        CancellationToken ct)
    {
        var namen = await _termine.LiesNamenAsync(tx, boardId, ct);
        var istNameVergeben = namen.Any(vorhanden => Termineingabepruefung.SindNamenGleich(vorhanden.Name, eingabe.Name));
        if (istNameVergeben)
        {
            return new Terminergebnis.NameVergeben(boardId);
        }

        var sindZuViele = namen.Count >= HoechstzahlJeBoard;
        if (sindZuViele)
        {
            return new Terminergebnis.ZuViele(boardId);
        }

        if (Haken is not null)
        {
            await Haken("vor-schreiben", ct);
        }

        var jetzt = uhr.GetUtcNow();
        var id = await _termine.LegeAnAsync(tx, boardId, eingabe, benutzer.Id, jetzt, ct);
        weckrufe.Add(await _ereignisse.TerminAnhaengenAsync(tx, boardId, benutzer, EreignisRepository.TerminGesetzt, id, jetzt, ct));
        return new Terminergebnis.Angelegt(boardId, new Termin(id, eingabe.Name, eingabe.Datum, eingabe.Farbe, eingabe.Linie, eingabe.Staerke, 1));
    }
}
