using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Boards.Termine;

// Einen Termin ändern (ADR-0084 Entscheidungen 2, 3, 5): Form und Werte ohne Sperre; unter der Sperre der Boardzeile zuerst der Termin (immer mit BoardId gesucht), dann der Stand
// (Version), dann der Name gegen die anderen Termine. Ein unveränderter Aufruf schreibt nichts: keine Version, kein Ereignis, kein Weckruf.
public sealed class TerminAendern(Terminzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler)
{
    private readonly BoardTerminRepository _termine = new();
    private readonly EreignisRepository _ereignisse = new();

    // Der Wettlaufhaken der Proben: läuft nach allen Prüfungen und vor dem Schreiben, mitten in der Sperre.
    internal Func<string, CancellationToken, Task>? Haken { get; init; }

    public async Task<Terminergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Einstellungszugriff.Erlaubt vorpruefung, int terminId, string? name, string? datum, string? farbe,
        string? linie, string? staerke, long? version, CancellationToken ct)
    {
        var geprueft = Termineingabepruefung.Pruefe(name, datum, farbe, linie, staerke);
        if (geprueft is Termineingabeergebnis.Fehlt || version is null)
        {
            return new Terminergebnis.AngabeFehlt(vorpruefung.BoardId);
        }

        if (geprueft is not Termineingabeergebnis.Gueltig { Eingabe: var eingabe })
        {
            return Terminabweisung.Von(vorpruefung.BoardId, geprueft);
        }

        var versionsfehler = Termineingabepruefung.PruefeVersion(version.Value);
        if (versionsfehler is not null)
        {
            return new Terminergebnis.WertAbgewiesen(vorpruefung.BoardId, versionsfehler);
        }

        List<GeschriebenesEreignis> weckrufe = [];
        var ergebnis = await zugang.UnterSperreAsync(benutzer, vorpruefung.BoardId,
            tx => AendereAsync(tx, benutzer, vorpruefung.BoardId, terminId, (int)version.Value, eingabe, weckrufe, ct), ct);
        foreach (var weckruf in weckrufe)
        {
            await verteiler.MeldenAsync(weckruf);
        }

        return ergebnis;
    }

    private async Task<Terminergebnis> AendereAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int boardId, int terminId, int version, Termineingabe eingabe,
        List<GeschriebenesEreignis> weckrufe, CancellationToken ct)
    {
        var gespeichert = await _termine.LiesAsync(tx, boardId, terminId, ct);
        if (gespeichert is null)
        {
            return new Terminergebnis.TerminUnbekannt(boardId);
        }

        // An der Obergrenze von INT gibt es keinen Folgestand: die definierte Antwort ist „veraltet“, nie ein Überlauf der Anweisung (Angriffsmatrix I0079 D14, E9).
        var istVeraltet = gespeichert.Version != version || gespeichert.Version == int.MaxValue;
        if (istVeraltet)
        {
            return new Terminergebnis.Veraltet(boardId);
        }

        var namen = await _termine.LiesNamenAsync(tx, boardId, ct);
        var istNameVergeben = namen.Any(vorhanden => vorhanden.Id != terminId && Termineingabepruefung.SindNamenGleich(vorhanden.Name, eingabe.Name));
        if (istNameVergeben)
        {
            return new Terminergebnis.NameVergeben(boardId);
        }

        var istUnveraendert = (gespeichert.Name, gespeichert.Datum, gespeichert.Farbe, gespeichert.Linie, gespeichert.Staerke)
            == (eingabe.Name, eingabe.Datum, eingabe.Farbe, eingabe.Linie, eingabe.Staerke);
        if (istUnveraendert)
        {
            return new Terminergebnis.Unveraendert(boardId, gespeichert);
        }

        if (Haken is not null)
        {
            await Haken("vor-schreiben", ct);
        }

        var jetzt = uhr.GetUtcNow();
        var istGeaendert = await _termine.AendereAsync(tx, boardId, terminId, version, eingabe, benutzer.Id, jetzt, ct);
        if (!istGeaendert)
        {
            return new Terminergebnis.Veraltet(boardId);
        }

        weckrufe.Add(await _ereignisse.TerminAnhaengenAsync(tx, boardId, benutzer, EreignisRepository.TerminGeaendert, terminId, jetzt, ct));
        return new Terminergebnis.Geaendert(boardId, new Termin(terminId, eingabe.Name, eingabe.Datum, eingabe.Farbe, eingabe.Linie, eingabe.Staerke, version + 1));
    }
}
