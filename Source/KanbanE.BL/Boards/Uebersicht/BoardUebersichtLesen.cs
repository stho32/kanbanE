using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Ansicht;

namespace KanbanE.BL.Boards.Uebersicht;

public sealed class BoardUebersichtLesen(string verbindung)
{
    public Task<Boarduebersichtergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Abfragewert zustand,
        Abfragewert sortierung, Abfragewert seite, Abfragewert proSeite, Abfragewert q, CancellationToken ct)
    {
        _ = verbindung;
        return Task.FromResult<Boarduebersichtergebnis>(new Boarduebersichtergebnis.FalscheLeseform(Leseformgrund.Seite));
    }
}
