using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Nummernkreiszuordnung;

// Liest alle globalen Kreise mit ihren Boards für den Superadmin mit Sitzung: zwei Abfragen, gleich bei 0, 1 und 300 Boards (R00100). Boards stehen je Kreis seitenweise zu 20.
public sealed class NummernkreisListeLesen(string verbindung)
{
    public const int BoardsJeSeite = 20;

    private readonly SqlZugriff _sql = new();
    private readonly NummernkreiszuordnungRepository _zuordnung = new();

    public async Task<Nummernkreisliste> AusfuehrenAsync(AngemeldeterBenutzer benutzer, int boardseite, CancellationToken ct = default)
    {
        var darfPflegen = Instanzrecht.DarfNummernkreisePflegen(benutzer);
        if (!darfPflegen)
        {
            return new Nummernkreisliste(Nummernkreislesen.KeinRecht, []);
        }

        var kreise = await _sql.MitVerbindungAsync(verbindung, sql => _zuordnung.LiesGlobaleMitBoardsAsync(sql, boardseite, BoardsJeSeite, ct), ct);
        return new Nummernkreisliste(Nummernkreislesen.Gelesen, kreise);
    }
}
