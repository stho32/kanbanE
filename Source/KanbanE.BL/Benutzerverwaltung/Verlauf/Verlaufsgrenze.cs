using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Benutzerverwaltung.Verlauf;

public static class Verlaufsgrenze
{
    public const int Vorgabe = 20;
    public const int Hoechstens = 100;

    // Liefert die Zahl der höchstens zu lesenden Verlaufseinträge oder null, wenn die Angabe ungültig ist.
    public static int? Pruefe(Abfragewert limit)
    {
        return (int?)Ziffernspanne.Lies(limit, Vorgabe, 1, Hoechstens);
    }
}
