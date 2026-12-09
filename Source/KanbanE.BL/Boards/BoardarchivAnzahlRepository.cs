using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards;

internal sealed class BoardarchivAnzahlRepository(string verbindung)
{
    private static readonly string ZaehleArchivierte = $"SELECT COUNT(*)\n{Sichtbarkeitsfilter.QuelleArchivierteVerwaltbar};";
    private readonly SqlZugriff _sql = new();

    public async Task<int> AnzahlAsync(AngemeldeterBenutzer benutzer, CancellationToken ct)
    {
        var zeilen = await _sql.MitVerbindungAsync(verbindung,
            sql => sql.LiesAsync(ZaehleArchivierte, Sichtbarkeitsfilter.ArchivierteParameter(benutzer), leser => leser.GetInt32(0), ct), ct);
        return zeilen.Single();
    }
}
