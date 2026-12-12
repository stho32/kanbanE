using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards;

internal sealed class BoardarchivAnzahlRepository(string verbindung)
{
    internal static readonly string AnzahlSql = $"SELECT COUNT(*) AS Archivierte\n{Sichtbarkeitsfilter.QuelleArchivierteVerwaltbar}";
    private readonly SqlZugriff _sql = new();

    public async Task<int> AnzahlAsync(AngemeldeterBenutzer benutzer, CancellationToken ct)
    {
        var zeilen = await _sql.MitVerbindungAsync(verbindung,
            sql => sql.LiesAsync(AnzahlSql, Sichtbarkeitsfilter.ArchivierteParameter(benutzer), leser => leser.GetInt32(0), ct), ct);
        return zeilen.Single();
    }
}
