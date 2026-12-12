using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Klassenvorgabe;

namespace KanbanE.BL.Boardklassen;

// Die Quelle der Klassen eines Boards wählen (ADR-0082 Entscheidung 2, N1): eine Ressource, ein Ergebnis — der Zustand danach. Alles in einer Transaktion unter der Sperre der Boardzeile.
// Eine nicht leere eigene Liste wird nie überschrieben; die gleiche Quelle schreibt nichts (kein Ereignis, kein Weckruf). Karten ändern sich nie. Der Wechsel, der eine nicht leere eigene
// Liste verwirft, löscht nur, was der Mensch gesehen hat: nennt er die Schlüssel (erwartet) und die Liste ist inzwischen eine andere, schreibt der Weg nichts (ListeGeaendert).
public sealed class KlassenquelleSetzen
{
    private readonly Boardklassenzugang _zugang;
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Func<CancellationToken, Task>? _vorSperre;
    private readonly Func<string, CancellationToken, Task>? _haken;
    private readonly BoardKlassenRepository _klassen = new();
    private readonly EreignisRepository _ereignisse = new();

    public KlassenquelleSetzen(Boardklassenzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(zugang, uhr, verteiler, null, null) { }

    // Haken der Wettlaufproben: vorSperre läuft vor der Sperre der Boardzeile, der Haken mit dem Namen des Schritts nach jedem Schreibschritt des Wechsels.
    internal KlassenquelleSetzen(Boardklassenzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler, Func<CancellationToken, Task>? vorSperre,
        Func<string, CancellationToken, Task>? haken)
    {
        _zugang = zugang;
        _uhr = uhr;
        _verteiler = verteiler;
        _vorSperre = vorSperre;
        _haken = haken;
    }

    public async Task<Boardklassenergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Einstellungszugriff.Erlaubt vorpruefung, string? rohquelle,
        IReadOnlyCollection<string>? erwartet, CancellationToken ct)
    {
        List<GeschriebenesEreignis> weckrufe = [];
        var ergebnis = await _zugang.UnterSperreAsync(benutzer, vorpruefung.BoardId,
            tx => SetzeAsync(tx, benutzer, vorpruefung.BoardId, rohquelle, erwartet, weckrufe, ct), _vorSperre, ct);
        foreach (var weckruf in weckrufe)
        {
            await _verteiler.MeldenAsync(weckruf);
        }

        return ergebnis;
    }

    private async Task<Boardklassenergebnis> SetzeAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int boardId, string? rohquelle,
        IReadOnlyCollection<string>? erwartet, List<GeschriebenesEreignis> weckrufe, CancellationToken ct)
    {
        var gewollt = Klassenquellen.Lies(rohquelle);
        if (gewollt is not Klassenquelle nach)
        {
            return new Boardklassenergebnis.QuelleAbgewiesen(boardId);
        }

        var von = await _klassen.LiesQuelleAsync(tx, boardId, ct);
        if (von == nach)
        {
            return new Boardklassenergebnis.QuelleUnveraendert(boardId, nach, await _klassen.LiesListeAsync(tx, boardId, ct));
        }

        var vorLoeschen = await HatSichDieListeGeaendertAsync(tx, boardId, von, nach, erwartet, ct);
        if (vorLoeschen)
        {
            return new Boardklassenergebnis.ListeGeaendert(boardId);
        }

        var jetzt = _uhr.GetUtcNow();
        await WechsleAsync(tx, boardId, von, nach, benutzer.Id, jetzt, ct);
        var weckruf = await _ereignisse.KlassenAnhaengenAsync(tx, boardId, benutzer, EreignisRepository.KlassenQuelleGesetzt,
            new { quelle = Klassenquellen.Wort(von) }, new { quelle = Klassenquellen.Wort(nach) }, jetzt, ct);
        weckrufe.Add(weckruf);
        return new Boardklassenergebnis.QuelleGesetzt(boardId, nach, await _klassen.LiesListeAsync(tx, boardId, ct));
    }

    // Nur wer etwas verliert (eigene, nicht leer → vorgabe oder keine) und angibt, welche Schlüssel er gesehen hat, muss den Stand getroffen haben; als Menge, die Reihenfolge der Liste zählt nicht.
    private async Task<bool> HatSichDieListeGeaendertAsync(SqlTransaktion tx, int boardId, Klassenquelle von, Klassenquelle nach, IReadOnlyCollection<string>? erwartet, CancellationToken ct)
    {
        var verliertZeilen = von == Klassenquelle.Eigene && nach != Klassenquelle.Eigene;
        if (!verliertZeilen || erwartet is null)
        {
            return false;
        }

        var aktuell = (await _klassen.LiesListeAsync(tx, boardId, ct)).Select(klasse => klasse.Schluessel).ToHashSet(StringComparer.Ordinal);
        var gesehen = erwartet.ToHashSet(StringComparer.Ordinal);
        return aktuell.Count > 0 && !aktuell.SetEquals(gesehen);
    }

    // Die Wechsel (von ≠ nach); die Reihenfolge der Schritte hält den zusammengesetzten Fremdschlüssel ein: Zeilen gibt es nur unter der Wahl `eigene`.
    private async Task WechsleAsync(SqlTransaktion tx, int boardId, Klassenquelle von, Klassenquelle nach, int benutzerId, DateTimeOffset jetzt, CancellationToken ct)
    {
        if (nach == Klassenquelle.Vorgabe)
        {
            await _klassen.LoescheZeilenAsync(tx, boardId, ct);
            await HakenAsync("nach-dem-loeschen-der-zeilen", ct);
            await _klassen.LoescheWahlAsync(tx, boardId, ct);
            return;
        }

        if (von == Klassenquelle.Vorgabe)
        {
            await _klassen.LegeWahlAnAsync(tx, boardId, nach, benutzerId, jetzt, ct);
            await HakenAsync("nach-dem-anlegen-der-wahl", ct);
            if (nach == Klassenquelle.Eigene)
            {
                await _klassen.KopiereVorgabeAsync(tx, boardId, benutzerId, jetzt, ct);
            }

            return;
        }

        if (nach == Klassenquelle.Keine)
        {
            await _klassen.LoescheZeilenAsync(tx, boardId, ct);
            await HakenAsync("nach-dem-loeschen-der-zeilen", ct);
            await _klassen.SetzeQuelleAsync(tx, boardId, Klassenquelle.Keine, benutzerId, jetzt, ct);
            return;
        }

        await _klassen.SetzeQuelleAsync(tx, boardId, Klassenquelle.Eigene, benutzerId, jetzt, ct);
        await HakenAsync("nach-dem-setzen-der-quelle", ct);
        await _klassen.KopiereVorgabeAsync(tx, boardId, benutzerId, jetzt, ct);
    }

    private async Task HakenAsync(string schritt, CancellationToken ct)
    {
        if (_haken is not null)
        {
            await _haken(schritt, ct);
        }
    }
}
