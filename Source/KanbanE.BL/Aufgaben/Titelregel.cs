namespace KanbanE.BL.Aufgaben;

// Dieselbe Regel beim Anlegen und beim Ändern (R00045, Angriffsmatrix I0101 TI1).
internal static class Titelregel
{
    public const int HoechstensCodepunkte = 200;

    public static string? Pruefe(string? roh) => Einzeilertext.Pruefe(roh, HoechstensCodepunkte);
}
