using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Anwendungsregister.Kuerzelwechsel;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Boards.Anwendungen;

// Die Bindung eines Boards an eine Anwendung lösen (ADR-0083 Entscheidungen 2, 3, 5): dieselbe Sperrfolge wie beim Binden. Eine Anwendung, die es nicht gibt, ist ein Fehler; eine Anwendung,
// an die das Board nicht gebunden ist, keine Änderung (nichts geschrieben, kein Ereignis, kein Weckruf).
public sealed class AnwendungLoesen(Anwendungsbindungszugang zugang, TimeProvider uhr, IEreignisverteiler verteiler)
{
    private readonly BoardAnwendungRepository _bindungen = new();
    private readonly EreignisRepository _ereignisse = new();

    // Der Wettlaufhaken der Proben: läuft nach der Sperre der Anwendung und vor dem Schreiben, mitten in den Sperren.
    internal Func<string, CancellationToken, Task>? Haken { get; init; }

    public Task<Anwendungsbindungsergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Einstellungszugriff.Erlaubt vorpruefung, string kuerzel, CancellationToken ct) =>
        AusfuehrenAsync(benutzer, vorpruefung, kuerzel, null, ct);

    // erwarteterStand: der Stand der Anwendung, wie das Register ihn nannte (Kopf If-Match); null heißt, der Aufrufer bezieht die Handlung nicht auf eine bestimmte Anwendung.
    public async Task<Anwendungsbindungsergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Einstellungszugriff.Erlaubt vorpruefung, string kuerzel, string? erwarteterStand,
        CancellationToken ct)
    {
        var fehler = Anwendungskuerzel.Pruefe(kuerzel);
        if (fehler is not null)
        {
            return new Anwendungsbindungsergebnis.KuerzelUngueltig(fehler);
        }

        List<GeschriebenesEreignis> weckrufe = [];
        var ergebnis = await zugang.UnterSperreAsync(benutzer, vorpruefung.BoardId, tx => LoeseAsync(tx, benutzer, vorpruefung.BoardId, kuerzel, erwarteterStand, weckrufe, ct), null, ct);
        foreach (var weckruf in weckrufe)
        {
            await verteiler.MeldenAsync(weckruf);
        }

        return ergebnis;
    }

    private async Task<Anwendungsbindungsergebnis> LoeseAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int boardId, string kuerzel, string? erwarteterStand,
        List<GeschriebenesEreignis> weckrufe, CancellationToken ct)
    {
        var anwendungId = await _bindungen.SperreAnwendungAsync(tx, kuerzel, ct);
        if (anwendungId is not int id)
        {
            return new Anwendungsbindungsergebnis.AnwendungUnbekannt(boardId);
        }

        if (Haken is not null)
        {
            await Haken("nach-sperre-der-anwendung", ct);
        }

        // Unter der Sperre der Anwendungszeile: steht unter dem Kürzel nicht die Anwendung, die der Mensch gesehen hat, wird nichts geschrieben (kein Ereignis, kein Weckruf).
        var istAusgetauscht = erwarteterStand is not null && erwarteterStand != AnwendungskuerzelAendern.StandVon(id);
        if (istAusgetauscht)
        {
            return new Anwendungsbindungsergebnis.AnwendungAusgetauscht(boardId);
        }

        var istGebunden = await _bindungen.IstGebundenAsync(tx, boardId, id, ct);
        if (!istGebunden)
        {
            return new Anwendungsbindungsergebnis.Unveraendert(boardId, id, await _bindungen.LiesAsync(tx, boardId, ct));
        }

        var jetzt = uhr.GetUtcNow();
        await _bindungen.LoeseAsync(tx, boardId, id, ct);
        weckrufe.Add(await _ereignisse.AnwendungAnhaengenAsync(tx, boardId, benutzer, EreignisRepository.AnwendungGeloest, id, jetzt, ct));
        return new Anwendungsbindungsergebnis.Geloest(boardId, id, await _bindungen.LiesAsync(tx, boardId, ct));
    }
}
