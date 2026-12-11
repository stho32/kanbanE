using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Boards.Spalten;

public sealed class SpalteOrdnen
{
    private readonly Spaltenzugang _zugang;
    private readonly TimeProvider _uhr;
    private readonly IEreignisverteiler _verteiler;
    private readonly Func<CancellationToken, Task>? _vorSperre;
    private readonly SpaltenRepository _spalten = new();
    private readonly EreignisRepository _ereignisse = new();

    public SpalteOrdnen(Spaltenzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler)
        : this(zugang, uhr, verteiler, null) { }

    internal SpalteOrdnen(Spaltenzugang zugang, TimeProvider uhr, IEreignisverteiler verteiler, Func<CancellationToken, Task>? vorSperre)
    {
        _zugang = zugang;
        _uhr = uhr;
        _verteiler = verteiler;
        _vorSperre = vorSperre;
    }

    // Der Index zählt die Spalten ohne die bewegte (0-basiert); ein größerer Index heißt „ans Ende“.
    public async Task<Spaltenergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Spaltenzugriff.Erlaubt vorpruefung, int spalteId, int index,
        CancellationToken ct)
    {
        List<GeschriebenesEreignis> weckrufe = [];
        var ergebnis = await _zugang.UnterSperreAsync(benutzer, vorpruefung.BoardId,
            tx => OrdneAsync(tx, benutzer, vorpruefung.BoardId, spalteId, index, weckrufe, ct), _vorSperre, ct);
        foreach (var weckruf in weckrufe)
        {
            await _verteiler.MeldenAsync(weckruf);
        }

        return ergebnis;
    }

    private async Task<Spaltenergebnis> OrdneAsync(SqlTransaktion tx, AngemeldeterBenutzer benutzer, int boardId, int spalteId, int index,
        List<GeschriebenesEreignis> weckrufe, CancellationToken ct)
    {
        var aktive = await _spalten.LiesAktiveAsync(tx, boardId, ct);
        var istDa = aktive.Any(aktiv => aktiv.Id == spalteId);
        if (!istDa)
        {
            return new Spaltenergebnis.SpalteUnbekannt(boardId);
        }

        var vorher = new Spaltenfolge([.. aktive.Select(aktiv => aktiv.Id)]);
        var nachher = vorher.Setze(spalteId, index);
        var stelle = nachher.Index(spalteId);
        var jetzt = _uhr.GetUtcNow();
        var istUnveraendert = vorher.IstGleich(nachher);
        if (istUnveraendert)
        {
            var istDicht = aktive.Select((aktiv, rang) => aktiv.Position == rang + 1).All(dicht => dicht);
            if (!istDicht)
            {
                await _spalten.SetzeFolgeAsync(tx, boardId, nachher, spalteId, benutzer.Id, jetzt, ct);
            }

            return new Spaltenergebnis.StelleUnveraendert(spalteId, stelle);
        }

        await _spalten.SetzeFolgeAsync(tx, boardId, nachher, spalteId, benutzer.Id, jetzt, ct);
        var weckruf = await _ereignisse.SpalteAnhaengenAsync(tx, boardId, benutzer, EreignisRepository.SpalteGeordnet, spalteId,
            new { spalteIds = vorher.Ids }, new { spalteIds = nachher.Ids }, jetzt, ct);
        weckrufe.Add(weckruf);
        return new Spaltenergebnis.Geordnet(boardId, spalteId, stelle);
    }
}
