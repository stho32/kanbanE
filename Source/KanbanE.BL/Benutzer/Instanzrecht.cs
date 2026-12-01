namespace KanbanE.BL.Benutzer;

public static class Instanzrecht
{
    internal static bool DarfAblageFestlegen(AngemeldeterBenutzer benutzer) => benutzer.IstSuperadmin;

    public static bool DarfBenutzerVerwalten(AngemeldeterBenutzer benutzer)
    {
        return benutzer.IstSuperadmin;
    }

    public static bool DarfSignalePflegen(AngemeldeterBenutzer benutzer) => benutzer.IstSuperadmin;

    public static bool DarfKlassenvorgabePflegen(AngemeldeterBenutzer benutzer) => benutzer.IstSuperadmin;
}
