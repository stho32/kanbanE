using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzer;

namespace KanbanE.BL.Boards.Archivierung;

public sealed class ArchivierteBoardsLesen(string verbindung)
{
    private readonly ArchivierteBoardsRepository _archiv = new(verbindung);

    public Task<ArchivierteBoardseite?> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Abfragewert seite, Abfragewert proSeite, CancellationToken ct)
    {
        var nummer = Ziffernspanne.Lies(seite, vorgabe: 1, kleinste: 1, groesste: int.MaxValue);
        var groesse = Ziffernspanne.Lies(proSeite, vorgabe: 20, kleinste: 1, groesste: long.MaxValue);
        var istGueltig = nummer.HasValue && groesse.HasValue;
        if (!istGueltig)
        {
            return Task.FromResult<ArchivierteBoardseite?>(null);
        }

        var seitengroesse = (int)Math.Min(groesse.GetValueOrDefault(), 100);
        return LiesSeiteAsync(benutzer, (int)nummer.GetValueOrDefault(), seitengroesse, ct);
    }

    private async Task<ArchivierteBoardseite?> LiesSeiteAsync(AngemeldeterBenutzer benutzer, int seite, int proSeite, CancellationToken ct) =>
        await _archiv.LiesSeiteAsync(benutzer, seite, proSeite, ct);
}
