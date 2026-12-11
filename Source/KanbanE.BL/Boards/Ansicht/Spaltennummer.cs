using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Boards.Ansicht;

public static class Spaltennummer
{
    public static int? Lies(string pfadwert)
    {
        var zahl = Ziffernspanne.Lies(new Abfragewert(pfadwert, false), vorgabe: 0, kleinste: 1, groesste: int.MaxValue);
        if (zahl is null)
        {
            return null;
        }

        return (int)zahl.Value;
    }
}
