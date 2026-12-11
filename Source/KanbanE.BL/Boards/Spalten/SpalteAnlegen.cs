using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Boards.Spalten;

public sealed class SpalteAnlegen
{
    internal const int HoechstzahlAktiverSpalten = 50;

    private readonly Spaltenzugang _zugang;
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Func<CancellationToken, Task>? _vorSperre;
    private readonly SpaltenRepository _spalten = new();
    private readonly EreignisRepository _ereignisse = new();

    public SpalteAnlegen(Spaltenzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(zugang, uhr, verteiler, null) { }

    internal SpalteAnlegen(Spaltenzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler, Func<CancellationToken, Task>? vorSperre)
    {
        _zugang = zugang;
        _uhr = uhr;
        _verteiler = verteiler;
        _vorSperre = vorSperre;
    }

    // index == null heißt „ans Ende“; ein Index über der Zahl der Spalten ebenso (kein Überlauf).
    public async Task<Spaltenergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Spaltenzugriff.Erlaubt vorpruefung, string? rohname, int? index,
        CancellationToken ct)
    {
        List<GeschriebenesEreignis> weckrufe = [];
        var ergebnis = await _zugang.UnterSperreAsync(benutzer, vorpruefung.BoardId,
            tx => LegeAnAsync(tx, benutzer, vorpruefung.BoardId, rohname, index, weckrufe, ct), _vorSperre, ct);
        foreach (var weckruf in weckrufe)
        {
            await _verteiler.MeldenAsync(weckruf);
        }

        return ergebnis;
    }

    private async Task<Spaltenergebnis> LegeAnAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int boardId, string? rohname, int? index,
        List<GeschriebenesEreignis> weckrufe, CancellationToken ct)
    {
        var geprueft = Spaltennamenpruefung.Pruefe(rohname);
        if (geprueft is Spaltennamenergebnis.Abgewiesen abgewiesen)
        {
            return new Spaltenergebnis.NameAbgewiesen(boardId, abgewiesen.Grund);
        }

        var name = ((Spaltennamenergebnis.Gueltig)geprueft).Name.Wert;
        var aktive = await _spalten.LiesAktiveAsync(tx, boardId, ct);
        var istVergeben = aktive.Any(spalte => Spaltennamenpruefung.SindGleich(spalte.Name, name));
        if (istVergeben)
        {
            return new Spaltenergebnis.NameVergeben(boardId);
        }

        var istVoll = aktive.Count >= HoechstzahlAktiverSpalten;
        if (istVoll)
        {
            return new Spaltenergebnis.ZuViele(boardId);
        }

        var jetzt = _uhr.GetUtcNow();
        var vorher = new Spaltenfolge([.. aktive.Select(spalte => spalte.Id)]);
        var id = await _spalten.FuegeAmEndeEinAsync(tx, boardId, name, benutzer.Id, jetzt, ct);
        var nachher = vorher.Setze(id, index ?? int.MaxValue);
        await _spalten.SetzeFolgeAsync(tx, boardId, nachher, id, benutzer.Id, jetzt, ct);
        var stelle = nachher.Index(id);
        var weckruf = await _ereignisse.SpalteAnhaengenAsync(tx, boardId, benutzer, EreignisRepository.SpalteAngelegt, id, null,
            new { spalteId = id, name, stelle }, jetzt, ct);
        weckrufe.Add(weckruf);
        return new Spaltenergebnis.Angelegt(boardId, id, name, stelle);
    }
}
