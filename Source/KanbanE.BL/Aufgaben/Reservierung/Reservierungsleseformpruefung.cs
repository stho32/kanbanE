using KanbanE.BL.Abfragen;
using KanbanE.BL.Boards.Ansicht;

namespace KanbanE.BL.Aufgaben.Reservierung;

internal static class Reservierungsleseformpruefung
{
    // Die Form der Liste der Reservierungen (R00165, Angriffsmatrix I0074 B1–B5): limit 1 bis 100 (Vorgabe 50; die Grenze der Kartenseiten, 200, wird nicht geerbt), nach nur in der Form von „weiter“, beides vor der Sicht.
    public static Leseformergebnis Pruefe(Abfragewert nach, Abfragewert limit)
    {
        if (nach.KommtMehrfach)
        {
            return new LeseformUngueltig(Leseformgrund.Cursor);
        }

        Reservierungscursor? cursor = null;
        if (nach.Text is not null)
        {
            cursor = Reservierungscursor.AusText(nach.Text);
            if (cursor is null)
            {
                return new LeseformUngueltig(Leseformgrund.Cursor);
            }
        }

        var seitengroesse = Ziffernspanne.Lies(limit, vorgabe: 50, kleinste: 1, groesste: 100);
        if (seitengroesse is null)
        {
            return new LeseformUngueltig(Leseformgrund.Limit);
        }

        return new Reservierungsleseform(cursor, (int)seitengroesse.Value);
    }
}
