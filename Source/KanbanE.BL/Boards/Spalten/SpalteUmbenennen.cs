using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Boards.Spalten;

public sealed class SpalteUmbenennen
{
    private readonly Spaltenzugang _zugang;
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Func<CancellationToken, Task>? _vorSperre;
    private readonly SpaltenRepository _spalten = new();
    private readonly EreignisRepository _ereignisse = new();

    public SpalteUmbenennen(Spaltenzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(zugang, uhr, verteiler, null) { }

    internal SpalteUmbenennen(Spaltenzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler, Func<CancellationToken, Task>? vorSperre)
    {
        _zugang = zugang;
        _uhr = uhr;
        _verteiler = verteiler;
        _vorSperre = vorSperre;
    }

    public async Task<Spaltenergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Spaltenzugriff.Erlaubt vorpruefung, int spalteId, string? rohname,
        CancellationToken ct)
    {
        List<GeschriebenesEreignis> weckrufe = [];
        var ergebnis = await _zugang.UnterSperreAsync(benutzer, vorpruefung.BoardId,
            tx => BenenneAsync(tx, benutzer, vorpruefung.BoardId, spalteId, rohname, weckrufe, ct), _vorSperre, ct);
        foreach (var weckruf in weckrufe)
        {
            await _verteiler.MeldenAsync(weckruf);
        }

        return ergebnis;
    }

    private async Task<Spaltenergebnis> BenenneAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int boardId, int spalteId, string? rohname,
        List<GeschriebenesEreignis> weckrufe, CancellationToken ct)
    {
        var geprueft = Spaltennamenpruefung.Pruefe(rohname);
        if (geprueft is Spaltennamenergebnis.Abgewiesen abgewiesen)
        {
            return new Spaltenergebnis.NameAbgewiesen(boardId, abgewiesen.Grund);
        }

        var neu = ((Spaltennamenergebnis.Gueltig)geprueft).Name.Wert;
        var aktive = await _spalten.LiesAktiveAsync(tx, boardId, ct);
        var spalte = aktive.SingleOrDefault(aktiv => aktiv.Id == spalteId);
        if (spalte is null)
        {
            return new Spaltenergebnis.SpalteUnbekannt(boardId);
        }

        var istUnveraendert = string.Equals(spalte.Name, neu, StringComparison.Ordinal);
        if (istUnveraendert)
        {
            return new Spaltenergebnis.NameUnveraendert(spalteId, neu);
        }

        var istVergeben = aktive.Any(aktiv => aktiv.Id != spalteId && Spaltennamenpruefung.SindGleich(aktiv.Name, neu));
        if (istVergeben)
        {
            return new Spaltenergebnis.NameVergeben(boardId);
        }

        var jetzt = _uhr.GetUtcNow();
        await _spalten.BenenneAsync(tx, boardId, spalteId, neu, benutzer.Id, jetzt, ct);
        var weckruf = await _ereignisse.SpalteAnhaengenAsync(tx, boardId, benutzer, EreignisRepository.SpalteUmbenannt, spalteId,
            new { spalteId, name = spalte.Name }, new { spalteId, name = neu }, jetzt, ct);
        weckrufe.Add(weckruf);
        return new Spaltenergebnis.Umbenannt(boardId, spalteId, neu);
    }
}
