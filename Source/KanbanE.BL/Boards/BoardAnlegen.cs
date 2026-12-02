using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anzeige;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Boards;

public sealed class BoardAnlegen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
{
    private readonly SqlZugriff _sql = new();
    private readonly NummernkreisRepository _nummernkreise = new();
    private readonly BoardRepository _boards = new();
    private readonly RechteRepository _rechte = new(verbindung);
    private readonly EreignisRepository _ereignisse = new();
    private readonly BenutzeranzeigeRepository _benutzer = new(verbindung);

    public async Task<Boardanlageergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, string titel, CancellationToken ct = default)
    {
        var gepruefterTitel = Boardtitelpruefung.Pruefe(titel);
        if (gepruefterTitel is TitelUngueltig ungueltig)
        {
            return new Boardanlageergebnis.TitelAbgewiesen(ungueltig.Grund);
        }

        var boardtitel = (Boardtitel)gepruefterTitel;
        var jetzt = uhr.GetUtcNow();
        (Board Board, GeschriebenesEreignis Ereignis)? gespeichert;
        try
        {
            gespeichert = await _sql.MitVerbindungAsync(verbindung,
                sql => sql.InTransaktionAsync(tx => SpeichereBoardAsync(tx, boardtitel, benutzer, jetzt, ct), ct), ct);
        }
        catch (SchluesselBereitsVergebenException)
        {
            return new Boardanlageergebnis.SlugVergeben(boardtitel.Slug);
        }

        if (gespeichert is not { } angelegt)
        {
            return new Boardanlageergebnis.OhneZugang();
        }

        await verteiler.MeldenAsync(angelegt.Ereignis);
        return new Boardanlageergebnis.Angelegt(angelegt.Board);
    }

    // Liefert null, wenn der Anleger gelöscht wurde, während seine Anfrage lief: dann entsteht weder Board noch Recht (ADR-0043).
    private async Task<(Board Board, GeschriebenesEreignis Ereignis)?> SpeichereBoardAsync(SqlTransaktion tx,
        Boardtitel titel, AngemeldeterBenutzer benutzer, DateTimeOffset jetzt, CancellationToken ct)
    {
        var istAktiv = await _benutzer.SperreAktivenAsync(tx, benutzer.Id, ct);
        if (!istAktiv)
        {
            return null;
        }

        var kreis = await _nummernkreise.EigenenAnlegenAsync(tx, titel.Slug, ct);
        var boardId = await _boards.BoardEinfuegenAsync(tx, titel, kreis.Id, benutzer.Id, jetzt, ct);
        var spalten = await _boards.StandardspaltenEinfuegenAsync(tx, boardId, benutzer.Id, jetzt, ct);
        await _rechte.GewaehrenAsync(tx, boardId, benutzer, Boardstufe.Administrator, jetzt, ct);
        var ereignis = await _ereignisse.BoardAngelegtAnhaengenAsync(tx, boardId, benutzer.Id, benutzer.PersonId, titel.Slug, titel.Titel, jetzt, ct);
        return (new Board(boardId, titel.Slug, titel.Titel, spalten, kreis), ereignis);
    }
}
