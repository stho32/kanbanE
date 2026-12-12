using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Klassenvorgabe;

namespace KanbanE.BL.Boardklassen;

// Eine eigene Klasse entfernen (ADR-0082 Entscheidung 4): die Zeile geht, nichts sonst. Karten mit dieser Klasse behalten den Schlüssel (fremde Klasse ist Bestand), ihr Verlauf bleibt;
// die letzte Klasse zu entfernen lässt die Quelle `eigene` mit leerer Liste, nie still `keine` (N1). Nennt der Aufrufer, was er gesehen hat (Bezeichnung, Farbe), und stimmt die Zeile nicht
// mehr damit überein, bleibt sie (KlasseGeaendert).
public sealed class BoardklasseEntfernen
{
    private readonly Boardklassenzugang _zugang;
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Func<CancellationToken, Task>? _vorSperre;
    private readonly BoardKlassenRepository _klassen = new();
    private readonly EreignisRepository _ereignisse = new();

    public BoardklasseEntfernen(Boardklassenzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler) : this(zugang, uhr, verteiler, null) { }

    internal BoardklasseEntfernen(Boardklassenzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler, Func<CancellationToken, Task>? vorSperre)
    {
        _zugang = zugang;
        _uhr = uhr;
        _verteiler = verteiler;
        _vorSperre = vorSperre;
    }

    public async Task<Boardklassenergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Einstellungszugriff.Erlaubt vorpruefung, string schluessel, Klassenerwartung? erwartet, CancellationToken ct)
    {
        var schluesselfehler = Klassenschluessel.Pruefe(schluessel);
        if (schluesselfehler is not null)
        {
            return new Boardklassenergebnis.SchluesselAbgewiesen(vorpruefung.BoardId, schluesselfehler);
        }

        List<GeschriebenesEreignis> weckrufe = [];
        var ergebnis = await _zugang.UnterSperreAsync(benutzer, vorpruefung.BoardId, tx => EntferneAsync(tx, benutzer, vorpruefung.BoardId, schluessel, erwartet, weckrufe, ct), _vorSperre, ct);
        foreach (var weckruf in weckrufe)
        {
            await _verteiler.MeldenAsync(weckruf);
        }

        return ergebnis;
    }

    private async Task<Boardklassenergebnis> EntferneAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int boardId, string schluessel, Klassenerwartung? erwartet, List<GeschriebenesEreignis> weckrufe,
        CancellationToken ct)
    {
        var quelle = await _klassen.LiesQuelleAsync(tx, boardId, ct);
        if (quelle == Klassenquelle.Vorgabe)
        {
            return new Boardklassenergebnis.VorgabeGilt(boardId);
        }

        var zeile = await _klassen.LiesZeileAsync(tx, boardId, schluessel, ct);
        if (zeile is null)
        {
            return new Boardklassenergebnis.KlasseUnbekannt(boardId);
        }

        if (erwartet is not null && !erwartet.Trifft(zeile))
        {
            return new Boardklassenergebnis.KlasseGeaendert(boardId);
        }

        var jetzt = _uhr.GetUtcNow();
        await _klassen.EntferneZeileAsync(tx, boardId, zeile.KlasseId, ct);
        weckrufe.Add(await _ereignisse.KlassenAnhaengenAsync(tx, boardId, benutzer, EreignisRepository.KlasseEntfernt,
            new { klasseId = zeile.KlasseId, bezeichnung = zeile.Bezeichnung, farbe = zeile.Farbe }, null, jetzt, ct));
        return new Boardklassenergebnis.Entfernt(boardId, schluessel);
    }
}
