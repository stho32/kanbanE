using KanbanE.BL.Nummernkreise;

namespace KanbanE.Web;

internal sealed record Nummernantwort(string Art, string Kreis, long Nummer, string Anzeige)
{
    public static Nummernantwort Aus(Aufgabennummer nummer) =>
        new(Nummernkreisarten.Wortlaut(nummer.Art), nummer.Kreis, nummer.Nummer, nummer.Anzeige);
}
