using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Ansicht;

namespace KanbanE.BL.Boards.Uebersicht;

public sealed class BoardUebersichtLesen(string verbindung)
{
    public async Task<Boarduebersichtergebnis> AusfuehrenAsync(AngemeldeterBenutzer benutzer, Abfragewert zustand,
        Abfragewert sortierung, Abfragewert seite, Abfragewert proSeite, Abfragewert q, CancellationToken ct)
    {
        if (benutzer.Zugang != Zugangsart.Sitzung)
        {
            return new Boarduebersichtergebnis.SitzungErforderlich();
        }
        var form = Leseformpruefung.PruefeBoarduebersicht(zustand, sortierung, seite, proSeite, q);
        return form switch
        {
            LeseformUngueltig fehler => new Boarduebersichtergebnis.FalscheLeseform(fehler.Grund),
            Boarduebersichtsform gueltig => await new BoarduebersichtRepository(verbindung).LiesAsync(benutzer, gueltig, ct),
            _ => throw new InvalidOperationException("Unbekannte Leseform der Boardübersicht.")
        };
    }
}
