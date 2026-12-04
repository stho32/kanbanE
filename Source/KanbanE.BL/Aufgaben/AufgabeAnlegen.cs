using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Nummernkreise;
using KanbanE.BL.Personen;

namespace KanbanE.BL.Aufgaben;

// Interactor der Interaction I0094: Aufgabe, Zuständige, Platz oben, Historie und Nummer entstehen in einer Transaktion;
// die Nummer kommt zuletzt, damit die Sperre auf dem Zähler nur bis zum Commit über einer einzigen Anweisung liegt.
public sealed class AufgabeAnlegen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler, Func<Guid> neueKennung)
{
    private readonly SqlZugriff _sql = new();
    private readonly RechteRepository _rechte = new(verbindung);
    private readonly PlatzRepository _plaetze = new();
    private readonly PersonenRepository _personen = new();
    private readonly AufgabenRepository _aufgaben = new();
    private readonly EreignisRepository _ereignisse = new();
    private readonly NummernkreisRepository _nummernkreise = new();

    // Haltepunkt für Wettlaufproben: nach der Auflösung der Zuständigen, vor dem Schreiben ihrer Zuständigkeit (Angriffsmatrix I0134 W1).
    internal Func<Task> NachDerAufloesung { get; init; } = () => Task.CompletedTask;

    public async Task<Aufgabenanlageergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Aufgabenanfrage anfrage, CancellationToken ct = default)
    {
        var geprueft = PruefeEingabe(anfrage);
        var hatBoard = !string.IsNullOrEmpty(anfrage.Board);
        if (!hatBoard)
        {
            return geprueft.Abweisung!;
        }

        // Recht vor Wert (Angriffsmatrix F0020 F3): wer das Board nicht sehen oder nicht bearbeiten darf, bekommt über den Titel kein Urteil.
        var board = await _rechte.FindeSichtbaresAsync(benutzer, anfrage.Board!, ct);
        if (board is null)
        {
            return new Aufgabenanlageergebnis.OhneSichtbaresBoard();
        }

        var darfBearbeiten = board.Recht >= Boardstufe.Bearbeiten;
        if (!darfBearbeiten)
        {
            return new Aufgabenanlageergebnis.OhneBearbeitungsrecht(board.Id);
        }

        if (geprueft.Abweisung is not null)
        {
            return geprueft.Abweisung;
        }

        var gespeichert = await _sql.MitVerbindungAsync(verbindung,
            sql => sql.InTransaktionAsync(tx => SpeichereAsync(tx, benutzer, board.Id, anfrage.Spalte, geprueft.Eingabe!, ct), ct), ct);
        if (gespeichert.Ereignis is not null)
        {
            await verteiler.MeldenAsync(gespeichert.Ereignis);
        }

        return gespeichert.Ergebnis;
    }

    private static (Aufgabenanlageergebnis? Abweisung, Aufgabeneingabe? Eingabe) PruefeEingabe(Aufgabenanfrage anfrage)
    {
        var geprueft = Aufgabeneingabepruefung.Pruefe(anfrage.Titel, anfrage.Zustaendige);
        if (geprueft is Aufgabeneingabeergebnis.UngueltigerTitel)
        {
            return (new Aufgabenanlageergebnis.TitelAbgelehnt(), null);
        }

        if (geprueft is Aufgabeneingabeergebnis.UngueltigeZustaendige)
        {
            return (new Aufgabenanlageergebnis.ZustaendigeAbgelehnt(), null);
        }

        var fehltDasBoard = string.IsNullOrEmpty(anfrage.Board);
        if (fehltDasBoard)
        {
            return (new Aufgabenanlageergebnis.OhneBoard(), null);
        }

        return (null, ((Aufgabeneingabeergebnis.Gueltig)geprueft).Eingabe);
    }

    private async Task<Gespeichert> SpeichereAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int boardId, int? spalteId,
        Aufgabeneingabe eingabe, CancellationToken ct)
    {
        var ort = await _plaetze.LiesAnlageortAsync(tx, boardId, spalteId, ct);
        if (ort is null)
        {
            return new Gespeichert(new Aufgabenanlageergebnis.UnzulaessigeSpalte(boardId), null);
        }

        var zustaendige = await _personen.LoeseKuerzelAufAsync(tx, eingabe.Zustaendige.AlsListe(), ct);
        await NachDerAufloesung();
        var sindUnbekannteDabei = zustaendige.Unbekannte.Count > 0;
        if (sindUnbekannteDabei)
        {
            return new Gespeichert(new Aufgabenanlageergebnis.UnbekannteZustaendige(boardId, new Kuerzelliste(zustaendige.Unbekannte)), null);
        }

        var sindStillgelegteDabei = zustaendige.Stillgelegte.Count > 0;
        if (sindStillgelegteDabei)
        {
            return new Gespeichert(new Aufgabenanlageergebnis.StillgelegteZustaendige(boardId, new Kuerzelliste(zustaendige.Stillgelegte)), null);
        }

        var id = neueKennung();
        var jetzt = uhr.GetUtcNow();
        var anlage = new Aufgabenanlage(id, ort.BoardId, ort.SpalteId, benutzer.Id, benutzer.PersonId, eingabe.Titel, zustaendige.PersonIds, jetzt);
        await _aufgaben.EinfuegenAsync(tx, id, eingabe.Titel, zustaendige.PersonIds, benutzer.Id, jetzt, ct);
        await _plaetze.PlatziereObenAsync(tx, ort, id, ct);
        var ereignis = await _ereignisse.AufgabeAngelegtAnhaengenAsync(tx, anlage, ct);
        await _ereignisse.ZugangAnhaengenAsync(tx, anlage, ct);
        var nummer = await _nummernkreise.NaechsteAsync(tx, ort.KreisId, ct);
        await _aufgaben.NummerEintragenAsync(tx, id, ort.KreisId, nummer, ct);
        var aufgabe = new AngelegteAufgabe(id, ort.Kreis, nummer, eingabe.Titel, ort.BoardId, ort.Slug, ort.SpalteId, ort.Spaltenname, eingabe.Zustaendige);
        return new Gespeichert(new Aufgabenanlageergebnis.AufgabeAngelegt(aufgabe), ereignis);
    }

    private sealed record Gespeichert(Aufgabenanlageergebnis Ergebnis, GeschriebenesEreignis? Ereignis);
}
