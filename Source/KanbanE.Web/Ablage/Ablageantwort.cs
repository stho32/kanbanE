using KanbanE.BL.Ablage;

namespace KanbanE.Web.Ablage;

internal sealed record Ablageantwort(int Id, string Pfad, bool Erreichbar, bool Schreibbar, DateTimeOffset? GeprueftAm,
    DateTimeOffset FestgelegtAm, Festlegerantwort FestgelegtVon, FruehererOrdner[] Frueher)
{
    internal static Ablageantwort Aus(Ablageauskunft auskunft)
    {
        var aktuelle = auskunft.Aktuelle;
        var frueher = new List<FruehererOrdner>();
        foreach (var zeile in auskunft.Fruehere)
        {
            frueher.Add(new FruehererOrdner(zeile.Id, zeile.Pfad, zeile.AbgeloestAm!.Value));
        }

        var festleger = new Festlegerantwort(aktuelle.FestgelegtVon.Id, aktuelle.FestgelegtVon.Kuerzel);
        return new Ablageantwort(aktuelle.Id, aktuelle.Pfad, auskunft.Zustand.Erreichbar, auskunft.Zustand.Schreibbar,
            auskunft.Zustand.GeprueftAm, aktuelle.FestgelegtAm, festleger, frueher.ToArray());
    }
}

internal sealed record Festlegerantwort(int Id, string Kuerzel);

internal sealed record FruehererOrdner(int Id, string Pfad, DateTimeOffset AbgeloestAm);
