using KanbanE.BL.Aufgaben.Reservierung;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards;
using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Aufgaben.Ziehen;

// Interactor der Interaction I0038 (A00166, ADR-0110): ein Aufruf ist eine Transaktion. Die Boardzeile wird zuerst gesperrt; erst danach werden Sicht (404) und Recht am Board des Slugs (403)
// gelesen, dann „Kennung fehlt“ (400), die Spalten (400), die Zusatzregeln des Agenten und die Auswahl. Der Baustein ruft nur die Besitzer der Tabellen und schreibt selbst keine
// (Datenhoheit, ADR-0110 Festlegung 10); gemeldet wird nach dem Commit, und nur für einen gelungenen Zug.
public sealed class AufgabeZiehen
{
    private readonly string _verbindung;
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Zughaken _haken;
    private readonly IZugregeln _regeln;
    private readonly SqlZugriff _sql = new();
    private readonly PlatzRepository _plaetze = new();
    private readonly RechteRepository _rechte;
    private readonly Zugauswahl _auswahl;
    private readonly Zug _zug;

    public AufgabeZiehen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(verbindung, uhr, verteiler, Zughaken.Keine, new KeineZugregeln(), new ReservierungRepository()) { }

    internal AufgabeZiehen(string verbindung, TimeProvider uhr, IEreignisverteiler verteiler, Zughaken haken, IZugregeln regeln, ReservierungRepository reservierungen)
    {
        _verbindung = verbindung;
        _uhr = uhr;
        _verteiler = verteiler;
        _haken = haken;
        _regeln = regeln;
        _rechte = new RechteRepository(verbindung);
        var aufgaben = new AufgabenRepository();
        _auswahl = new Zugauswahl(new Zugkandidaten(), aufgaben, reservierungen, haken);
        _zug = new Zug(aufgaben, reservierungen, _plaetze, new EreignisRepository(), haken);
    }

    public async Task<Ziehergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, string slug, Ziehanfrage anfrage, Instanzkennung? kennung,
        CancellationToken ct = default)
    {
        var gespeichert = await _sql.MitVerbindungAsync(_verbindung,
            sql => sql.InTransaktionAsync(tx => ZieheAsync(tx, benutzer, slug, anfrage, kennung, ct), ct), ct);
        foreach (var meldung in gespeichert.Meldungen)
        {
            await _verteiler.MeldenAsync(meldung);
        }

        return gespeichert.Ergebnis;
    }

    private async Task<Gespeichert> ZieheAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, string slug, Ziehanfrage anfrage, Instanzkennung? kennung, CancellationToken ct)
    {
        await Zughaken.RufeAsync(_haken.VorDerBoardsperre, ct);
        var hatBoard = await SperreBoardAsync(tx, slug, ct);
        if (!hatBoard)
        {
            return Gespeichert.Ohne(new Ziehergebnis.OhneSichtbaresBoard());
        }

        await Zughaken.RufeAsync(_haken.NachDerBoardsperre, ct);
        var board = await _rechte.FindeSichtbaresAsync(tx, benutzer, slug, ct);
        if (board is null)
        {
            return Gespeichert.Ohne(new Ziehergebnis.OhneSichtbaresBoard());
        }

        var darfBearbeiten = RechteRepository.Darf(benutzer, board, Boardstufe.Bearbeiten);
        if (!darfBearbeiten)
        {
            return Gespeichert.Ohne(new Ziehergebnis.OhneBearbeitungsrecht(board.Id));
        }

        if (kennung is null)
        {
            return Gespeichert.Ohne(new Ziehergebnis.InstanzFehlt(board.Id));
        }

        var spalten = await _plaetze.LiesSpaltenDesBoardsAsync(tx, board.Id, ct);
        return await ZieheAusAsync(tx, benutzer, board.Id, Folgespalte.Bestimme(spalten, anfrage.Von, anfrage.Nach), kennung, ct);
    }

    private async Task<bool> SperreBoardAsync(SqlTransaktion tx, string slug, CancellationToken ct)
    {
        var kannEinSlugSein = Boardslug.KannEinSlugSein(slug);
        if (!kannEinSlugSein)
        {
            return false;
        }

        var boardId = await _plaetze.LiesBoardIdZuSlugAsync(tx, slug, ct);
        return boardId is int id && await _plaetze.SperreBoardAsync(tx, id, ct);
    }

    private async Task<Gespeichert> ZieheAusAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int boardId, Spaltenwahl spalten, Instanzkennung kennung, CancellationToken ct)
    {
        if (spalten is Spaltenwahl.Ungueltig)
        {
            return Gespeichert.Ohne(new Ziehergebnis.UngueltigeSpalte(boardId));
        }

        if (spalten is Spaltenwahl.KeineFolge)
        {
            return Gespeichert.Ohne(new Ziehergebnis.KeineFolgespalte(boardId, 0));
        }

        var zug = (Spaltenwahl.Gewaehlt)spalten;
        var abweisung = await _regeln.PruefeAsync(tx, new Zugpruefung(benutzer, boardId, zug.Von, zug.Nach), ct);
        if (abweisung is not null)
        {
            return Gespeichert.Ohne(new Ziehergebnis.DurchRegelAbgewiesen(boardId, abweisung.Status, abweisung.Code));
        }

        var jetzt = _uhr.GetUtcNow();
        var halter = new Reservierungshalter(benutzer.Id, kennung.Text);
        var personId = benutzer.HandelndePersonIdPflicht;
        var wahl = await _auswahl.WaehleAsync(tx, boardId, zug.Von.Id, halter, personId, jetzt, ct);
        if (wahl is not Zugwahl.Gewaehlt gewaehlt)
        {
            return Gespeichert.Ohne(new Ziehergebnis.NichtsFrei(boardId, zug.Von.Id, ((Zugwahl.NichtsFrei)wahl).Kandidaten));
        }

        var bild = await _zug.FuehreAusAsync(tx, benutzer, boardId, gewaehlt, zug.Von, zug.Nach, halter, personId, jetzt, ct);
        var boards = await _plaetze.LiesBoardsDerAufgabeAsync(tx, bild.Aufgabe, ct);
        await Zughaken.RufeAsync(_haken.VorDemCommit, ct);
        var ergebnis = new Ziehergebnis.Gezogen(boardId, bild.Aufgabe, new(zug.Von.Id, zug.Von.Name), new(zug.Nach.Id, zug.Nach.Name), bild.Reservierung, bild.Art,
            gewaehlt.Kandidaten);
        return new Gespeichert(ergebnis, Zugmeldungen.Bilde(bild, boards, jetzt));
    }

    private sealed record Gespeichert(Ziehergebnis Ergebnis, IReadOnlyList<GeschriebenesEreignis> Meldungen)
    {
        public static Gespeichert Ohne(Ziehergebnis ergebnis) => new(ergebnis, []);
    }
}
