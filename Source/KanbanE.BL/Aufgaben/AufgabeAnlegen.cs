using KanbanE.BL.Aufgaben.Schluessel;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Ereignisse.Nachtragen;
using KanbanE.BL.Nummernkreise;
using KanbanE.BL.Personen;

namespace KanbanE.BL.Aufgaben;

// Interactor der Interaction I0094: Aufgabe, Zuständige, Platz oben, Historie und Nummer entstehen in einer Transaktion;
// die Nummer kommt zuletzt, damit die Sperre auf dem Zähler nur bis zum Commit über einer einzigen Anweisung liegt.
// Mit `key` (R00146, ADR-0100) sucht der Weg zuerst den Schlüssel auf dem Board: ein Treffer ist ein Lesen und schreibt nichts; ohne Treffer entscheidet
// UQ_AufgabeSchluessel_Schluessel gleichzeitige Anlagen (der Schlüssel entsteht nach dem Platz und vor der Nummer), der Verlierer rollt zurück und liest.
public sealed class AufgabeAnlegen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler, Func<Guid> neueKennung)
{
    private readonly SqlZugriff _sql = new();
    private readonly RechteRepository _rechte = new(verbindung);
    private readonly PlatzRepository _plaetze = new();
    private readonly PersonenRepository _personen = new();
    private readonly Aufgabenanlegeschritt _schritt = new();
    private readonly SchluesselRepository _schluessel = new();

    // Haltepunkt für Wettlaufproben: nach der Auflösung der Zuständigen, vor dem Schreiben ihrer Zuständigkeit (Angriffsmatrix I0134 W1).
    internal Func<Task> NachDerAufloesung { get; init; } = () => Task.CompletedTask;

    // Haltepunkt für Wettlaufproben: nach der Suche des Schlüssels ohne Treffer, vor dem Anlegen (Angriffsmatrix I0039 C6).
    internal Func<Task> NachDerSchluesselsuche { get; init; } = () => Task.CompletedTask;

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

        // Nachtragsrecht und Zeitinhalt vor dem Wert (ADR-0074): ein Nichtadministrator erfährt über Uhr und Grenzen nichts.
        var geschriebenAm = uhr.GetUtcNow();
        var darfAdministrieren = RechteRepository.Darf(benutzer, board, Boardstufe.Administrator);
        var entscheidung = Nachtragsentscheidung.Treffe(anfrage.Nachtrag, geschriebenAm, darfAdministrieren);
        if (entscheidung is not Nachtragsergebnis.Entschieden entschieden)
        {
            return WeiseNachtragAb(entscheidung, board.Id);
        }

        if (geprueft.Abweisung is not null)
        {
            return geprueft.Abweisung;
        }

        var wunsch = new Anlegewunsch(benutzer, board.Id, anfrage.Spalte, geprueft.Eingabe!, geprueft.Schluessel, entschieden.Zeitangabe);
        var gespeichert = await SpeichereMitWettlaufAsync(wunsch, ct);
        if (gespeichert.Ereignis is not null)
        {
            await verteiler.MeldenAsync(gespeichert.Ereignis);
        }

        return gespeichert.Ergebnis;
    }

    private static Aufgabenanlageergebnis WeiseNachtragAb(Nachtragsergebnis entscheidung, int boardId)
    {
        var abweisung = Nachtragsabweisung.Aus(entscheidung);
        if (abweisung.FehltDasRecht)
        {
            return new Aufgabenanlageergebnis.OhneNachtragsrecht(boardId);
        }

        return new Aufgabenanlageergebnis.ZeitpunktAbgewiesen(abweisung.Grund, boardId);
    }

    // Reihenfolge der Formurteile: Titel, Zuständige, Board, Schlüssel; `key` ohne `board` ist `board.fehlt` (Angriffsmatrix I0039 D17, D18).
    private static (Aufgabenanlageergebnis? Abweisung, Aufgabeneingabe? Eingabe, string? Schluessel) PruefeEingabe(Aufgabenanfrage anfrage)
    {
        var geprueft = Aufgabeneingabepruefung.Pruefe(anfrage.Titel, anfrage.Zustaendige);
        if (geprueft is Aufgabeneingabeergebnis.UngueltigerTitel)
        {
            return (new Aufgabenanlageergebnis.TitelAbgelehnt(), null, null);
        }

        if (geprueft is Aufgabeneingabeergebnis.UngueltigeZustaendige)
        {
            return (new Aufgabenanlageergebnis.ZustaendigeAbgelehnt(), null, null);
        }

        var fehltDasBoard = string.IsNullOrEmpty(anfrage.Board);
        if (fehltDasBoard)
        {
            return (new Aufgabenanlageergebnis.OhneBoard(), null, null);
        }

        var hatSchluessel = anfrage.Schluessel is not null;
        var schluessel = Schluesselregel.Pruefe(anfrage.Schluessel);
        if (hatSchluessel && schluessel is null)
        {
            return (new Aufgabenanlageergebnis.SchluesselAbgelehnt(), null, null);
        }

        return (null, ((Aufgabeneingabeergebnis.Gueltig)geprueft).Eingabe, schluessel);
    }

    // Der Verlierer eines gleichzeitigen Aufrufs ist zurückgerollt (nichts von ihm steht): er läuft ein einziges Mal neu, sucht zuerst und antwortet mit dem Treffer;
    // liegt keiner vor (die Karte ging inzwischen vom Board), legt dieser eine Lauf an. Scheitert auch er am Schlüssel, ist es ein Fehler (500), keine Schleife (X00007).
    private async Task<Gespeichert> SpeichereMitWettlaufAsync(Anlegewunsch wunsch, CancellationToken ct)
    {
        try
        {
            return await SpeichereInEinerTransaktionAsync(wunsch, false, ct);
        }
        catch (SchluesselWettlaufException)
        {
            return await WiederholeNachWettlaufEinmalAsync(wunsch, ct);
        }
    }

    private async Task<Gespeichert> WiederholeNachWettlaufEinmalAsync(Anlegewunsch wunsch, CancellationToken ct)
    {
        try
        {
            return await SpeichereInEinerTransaktionAsync(wunsch, true, ct);
        }
        catch (SchluesselWettlaufException)
        {
            throw new InvalidOperationException("Der Schlüssel der Karte blieb auch nach einer Wiederholung nicht eindeutig.");
        }
    }

    private Task<Gespeichert> SpeichereInEinerTransaktionAsync(Anlegewunsch wunsch, bool nachWettlauf, CancellationToken ct) =>
        _sql.MitVerbindungAsync(verbindung, sql => sql.InTransaktionAsync(tx => SpeichereAsync(tx, wunsch, nachWettlauf, ct), ct), ct);

    private async Task<Gespeichert> SpeichereAsync(SqlTransaktion tx, Anlegewunsch wunsch, bool nachWettlauf, CancellationToken ct)
    {
        var boardId = wunsch.BoardId;
        if (wunsch.Schluessel is not null)
        {
            // Ein Treffer geht der Prüfung von Spalte und Zuständigen voraus: der Inhalt der Wiederholung gilt nicht (ADR-0100 Entscheidung 3 A, Angriffsmatrix E2, E8).
            var vorweg = await SucheKarteAsync(tx, wunsch, nachWettlauf, ct);
            if (vorweg is not null)
            {
                return vorweg;
            }
        }

        var ort = await _plaetze.LiesAnlageortAsync(tx, boardId, wunsch.Spalte, ct);
        if (ort is null)
        {
            var istNochAktiv = await _plaetze.IstBoardAmAnlageortAktivAsync(tx, boardId, ct);
            if (!istNochAktiv)
            {
                return new Gespeichert(new Aufgabenanlageergebnis.OhneSichtbaresBoard(), null);
            }

            return new Gespeichert(new Aufgabenanlageergebnis.UnzulaessigeSpalte(boardId), null);
        }

        var eingabe = wunsch.Eingabe;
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
        var ereignis = await _schritt.LegeAnAsync(tx, ort, id, wunsch.Benutzer, eingabe.Titel, zustaendige.PersonIds, wunsch.Zeit, ct, wunsch.Schluessel);
        if (wunsch.Schluessel is not null)
        {
            await _schluessel.FuegeEinAsync(tx, boardId, id, wunsch.Schluessel, ct);
        }

        var nummer = await _schritt.NummeriereAsync(tx, ort, id, ct);
        var aufgabe = new AngelegteAufgabe(id, ort.Kreis, nummer, eingabe.Titel, ort.BoardId, ort.Slug, ort.SpalteId, ort.Spaltenname, eingabe.Zustaendige,
            ort.KreisArt, wunsch.Zeit.Nachgetragen, wunsch.Schluessel);
        return new Gespeichert(new Aufgabenanlageergebnis.AufgabeAngelegt(aufgabe), ereignis);
    }

    // Ist das Board am Anlageort noch aktiv? Dann sucht der Schlüssel; ein Treffer ist die Antwort, ohne einen Treffer läuft der Weg weiter (null).
    private async Task<Gespeichert?> SucheKarteAsync(SqlTransaktion tx, Anlegewunsch wunsch, bool nachWettlauf, CancellationToken ct)
    {
        var istNochAktiv = await _plaetze.IstBoardAmAnlageortAktivAsync(tx, wunsch.BoardId, ct);
        if (!istNochAktiv)
        {
            return new Gespeichert(new Aufgabenanlageergebnis.OhneSichtbaresBoard(), null);
        }

        var karte = await _schluessel.SucheAsync(tx, wunsch.BoardId, wunsch.Schluessel!, ct);
        if (karte is null)
        {
            await NachDerSchluesselsuche();
            return null;
        }

        return new Gespeichert(new Aufgabenanlageergebnis.SchluesselGetroffen(karte, nachWettlauf), null);
    }

    private sealed record Anlegewunsch(AngemeldeterBenutzer Benutzer, int BoardId, int? Spalte, Aufgabeneingabe Eingabe, string? Schluessel, Zeitangabe Zeit);

    private sealed record Gespeichert(Aufgabenanlageergebnis Ergebnis, GeschriebenesEreignis? Ereignis);
}
