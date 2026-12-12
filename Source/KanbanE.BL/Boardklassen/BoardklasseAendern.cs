using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Einstellungen;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.Klassenvorgabe;

namespace KanbanE.BL.Boardklassen;

// Bezeichnung und Farbe einer eigenen Klasse ändern (ADR-0082 Entscheidung 4): nur diese Zeile, nur diese beiden Spalten und das Audit; mit denselben Werten wird nichts geschrieben.
// Nennt der Aufrufer, was er vor sich hatte (gesehen), ändert sich nur, was er geändert hat, und nur wenn das Feld noch so ist (KlasseGeaendert sonst) — eine andere Sitzung verliert nichts.
// Unter „vorgabe“ gilt die Vorgabe (409), unter „keine“ gibt es nichts zu ändern (404).
public sealed class BoardklasseAendern
{
    private readonly Boardklassenzugang _zugang;
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Func<CancellationToken, Task>? _vorSperre;
    private readonly BoardKlassenRepository _klassen = new();
    private readonly EreignisRepository _ereignisse = new();

    // Die Themen der Kontrastprobe; nur die Proben setzen andere als die der Instanz (mit den echten Themen besteht jede Hexfarbe).
    internal Klassenthemen Themen { get; init; } = Klassenthemen.Instanz;

    public BoardklasseAendern(Boardklassenzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler) : this(zugang, uhr, verteiler, null) { }

    internal BoardklasseAendern(Boardklassenzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler, Func<CancellationToken, Task>? vorSperre)
    {
        _zugang = zugang;
        _uhr = uhr;
        _verteiler = verteiler;
        _vorSperre = vorSperre;
    }

    public async Task<Boardklassenergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Einstellungszugriff.Erlaubt vorpruefung, string schluessel, string? bezeichnung,
        string? farbe, Klassenerwartung? gesehen, CancellationToken ct)
    {
        var geprueft = Klassenangaben.Pruefe(vorpruefung.BoardId, schluessel, bezeichnung, farbe, Themen);
        if (geprueft.Klasse is not { } klasse)
        {
            return geprueft.Abweisung!;
        }

        List<GeschriebenesEreignis> weckrufe = [];
        var ergebnis = await _zugang.UnterSperreAsync(benutzer, vorpruefung.BoardId, tx => AendereAsync(tx, benutzer, vorpruefung.BoardId, klasse, gesehen, weckrufe, ct), _vorSperre, ct);
        foreach (var weckruf in weckrufe)
        {
            await _verteiler.MeldenAsync(weckruf);
        }

        return ergebnis;
    }

    private async Task<Boardklassenergebnis> AendereAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int boardId, Klasse gewollt, Klassenerwartung? gesehen, List<GeschriebenesEreignis> weckrufe,
        CancellationToken ct)
    {
        var quelle = await _klassen.LiesQuelleAsync(tx, boardId, ct);
        if (quelle == Klassenquelle.Vorgabe)
        {
            return new Boardklassenergebnis.VorgabeGilt(boardId);
        }

        var zeile = await _klassen.LiesZeileAsync(tx, boardId, gewollt.Schluessel, ct);
        if (zeile is null)
        {
            return new Boardklassenergebnis.KlasseUnbekannt(boardId);
        }

        // Hat der Mensch ein Feld nicht angefasst (es gleicht dem, was er gesehen hat), bleibt, was jetzt gespeichert ist; hat er eines geändert, das inzwischen ein anderer geändert hat, gilt keine
        // der beiden Änderungen blind: 409, nichts geschrieben.
        var bezeichnung = Zusammen(gewollt.Bezeichnung, gesehen?.Bezeichnung, zeile.Bezeichnung, StringComparison.Ordinal);
        var farbe = Zusammen(gewollt.Farbe, gesehen?.Farbe, zeile.Farbe, StringComparison.OrdinalIgnoreCase);
        if (bezeichnung is null || farbe is null)
        {
            return new Boardklassenergebnis.KlasseGeaendert(boardId);
        }

        var klasse = gewollt with { Bezeichnung = bezeichnung, Farbe = farbe };
        var hatBezeichnungEinerAnderen = await _klassen.HatBezeichnungAsync(tx, boardId, klasse.Bezeichnung, zeile.KlasseId, ct);
        if (hatBezeichnungEinerAnderen)
        {
            return new Boardklassenergebnis.BezeichnungVergeben(boardId);
        }

        var istUnveraendert = string.Equals(zeile.Bezeichnung, klasse.Bezeichnung, StringComparison.Ordinal) && string.Equals(zeile.Farbe, klasse.Farbe, StringComparison.Ordinal);
        if (istUnveraendert)
        {
            return new Boardklassenergebnis.Unveraendert(boardId, klasse);
        }

        var jetzt = _uhr.GetUtcNow();
        await _klassen.AendereZeileAsync(tx, boardId, zeile.KlasseId, klasse.Bezeichnung, klasse.Farbe, benutzer.Id, jetzt, ct);
        weckrufe.Add(await _ereignisse.KlassenAnhaengenAsync(tx, boardId, benutzer, EreignisRepository.KlasseGeaendert,
            new { klasseId = zeile.KlasseId, bezeichnung = zeile.Bezeichnung, farbe = zeile.Farbe },
            new { klasseId = zeile.KlasseId, bezeichnung = klasse.Bezeichnung, farbe = klasse.Farbe }, jetzt, ct));
        return new Boardklassenergebnis.Geaendert(boardId, klasse);
    }

    // Der Wert eines Felds nach dem Zusammenführen: null heißt Konflikt. Ohne „gesehen“ gilt der Wille des Aufrufers; sonst bleibt ein nicht angefasstes Feld, wie es gespeichert ist, und ein
    // angefasstes wird nur geschrieben, solange das Feld noch so ist, wie der Aufrufer es sah.
    private static string? Zusammen(string gewollt, string? gesehen, string gespeichert, StringComparison vergleich)
    {
        if (gesehen is null)
        {
            return gewollt;
        }

        var hatNichtsGeaendert = string.Equals(gewollt, gesehen, vergleich);
        if (hatNichtsGeaendert)
        {
            return gespeichert;
        }

        var istNochSoWieGesehen = string.Equals(gespeichert, gesehen, vergleich);
        return istNochSoWieGesehen ? gewollt : null;
    }
}
