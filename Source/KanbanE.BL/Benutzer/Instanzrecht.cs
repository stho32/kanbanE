namespace KanbanE.BL.Benutzer;

public static class Instanzrecht
{
    public static bool DarfBenutzerVerwalten(AngemeldeterBenutzer benutzer)
    {
        return benutzer.IstSuperadmin;
    }
}
