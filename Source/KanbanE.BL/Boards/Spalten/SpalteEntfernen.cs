using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Boards.Spalten;

public sealed class SpalteEntfernen
{
    private readonly Spaltenzugang _zugang;
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly IReadOnlyList<Spaltenverweis> _verweise;
    private readonly Func<CancellationToken, Task>? _vorSperre;
    private readonly Func<CancellationToken, Task>? _nachZaehlung;
    private readonly SpaltenRepository _spalten = new();
    private readonly EreignisRepository _ereignisse = new();

    public SpalteEntfernen(Spaltenzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(zugang, uhr, verteiler, Spaltenverweise.Bestand, null, null) { }

    internal SpalteEntfernen(Spaltenzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler, IReadOnlyList<Spaltenverweis> verweise,
        Func<CancellationToken, Task>? vorSperre, Func<CancellationToken, Task>? nachZaehlung)
    {
        _zugang = zugang;
        _uhr = uhr;
        _verteiler = verteiler;
        _verweise = verweise;
        _vorSperre = vorSperre;
        _nachZaehlung = nachZaehlung;
    }

    public async Task<Spaltenergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Spaltenzugriff.Erlaubt vorpruefung, int spalteId, CancellationToken ct)
    {
        List<GeschriebenesEreignis> weckrufe = [];
        var ergebnis = await _zugang.UnterSperreAsync(benutzer, vorpruefung.BoardId,
            tx => EntferneAsync(tx, benutzer, vorpruefung.BoardId, spalteId, weckrufe, ct), _vorSperre, ct);
        foreach (var weckruf in weckrufe)
        {
            await _verteiler.MeldenAsync(weckruf);
        }

        return ergebnis;
    }

    // Sperrfolge: Boardzeile (UPDLOCK, im Zugang) → Spaltenzeile (XLOCK) → Zählung der Verweise (READCOMMITTEDLOCK) → Markierung.
    // Die Boardzeile wird nie geschrieben.
    private async Task<Spaltenergebnis> EntferneAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int boardId, int spalteId,
        List<GeschriebenesEreignis> weckrufe, CancellationToken ct)
    {
        var name = await _spalten.SperreZumEntfernenAsync(tx, boardId, spalteId, ct);
        if (name is null)
        {
            return new Spaltenergebnis.SpalteUnbekannt(boardId);
        }

        var abweisung = await PruefeVerweiseAsync(tx, boardId, spalteId, ct);
        if (_nachZaehlung is not null)
        {
            await _nachZaehlung(ct);
        }

        if (abweisung is not null)
        {
            return abweisung;
        }

        var aktive = await _spalten.LiesAktiveAsync(tx, boardId, ct);
        var istLetzte = aktive.Count <= 1;
        if (istLetzte)
        {
            return new Spaltenergebnis.Letzte(boardId);
        }

        var jetzt = _uhr.GetUtcNow();
        var vorher = new Spaltenfolge([.. aktive.Select(aktiv => aktiv.Id)]);
        await _spalten.MarkiereEntferntAsync(tx, boardId, spalteId, benutzer.Id, jetzt, ct);
        await _spalten.SetzeFolgeAsync(tx, boardId, vorher.Ohne(spalteId), spalteId, benutzer.Id, jetzt, ct);
        var weckruf = await _ereignisse.SpalteAnhaengenAsync(tx, boardId, benutzer, EreignisRepository.SpalteEntfernt, spalteId,
            new { spalteId, name }, new { spalteId }, jetzt, ct);
        weckrufe.Add(weckruf);
        return new Spaltenergebnis.Entfernt(boardId, spalteId);
    }

    private async Task<Spaltenergebnis?> PruefeVerweiseAsync(SqlTransaktion tx, int boardId, int spalteId, CancellationToken ct)
    {
        Spaltenergebnis? abweisung = null;
        foreach (var verweis in _verweise)
        {
            var zahl = await _spalten.ZaehleAsync(tx, verweis, spalteId, ct);
            if (zahl == 0 || abweisung is Spaltenergebnis.NichtLeer)
            {
                continue;
            }

            abweisung = verweis.Art == Verweisart.Karten
                ? new Spaltenergebnis.NichtLeer(boardId, zahl)
                : new Spaltenergebnis.InVerwendung(boardId);
        }

        return abweisung;
    }
}
