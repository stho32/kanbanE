namespace KanbanE.BL.Benutzer;

public static class Instanzrecht
{
    internal static bool DarfAblageFestlegen(AngemeldeterBenutzer benutzer) => benutzer.IstSuperadmin;

    public static bool DarfBenutzerVerwalten(AngemeldeterBenutzer benutzer)
    {
        return benutzer.IstSuperadmin;
    }
}
