using KanbanE.BL.Nummernkreise;

namespace KanbanE.Web.Nummernkreise;

internal sealed record Kreisantwort(string Art, string Kennung, long Naechste)
{
    public static Kreisantwort Aus(Nummernkreissicht kreis) => new(Nummernkreisarten.Wortlaut(kreis.Art), kreis.Kennung, kreis.Naechste);
}
