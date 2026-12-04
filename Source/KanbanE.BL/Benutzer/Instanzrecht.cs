namespace KanbanE.BL.Benutzer;

public static class Instanzrecht
{
    public static bool DarfAblageFestlegen(AngemeldeterBenutzer benutzer) => benutzer.IstSuperadmin;

    public static bool DarfBenutzerVerwalten(AngemeldeterBenutzer benutzer)
    {
        return benutzer.IstSuperadmin;
    }

    public static bool DarfSignalePflegen(AngemeldeterBenutzer benutzer) =>
        benutzer.IstSuperadmin && benutzer.Zugang == Zugangsart.Sitzung;

    // Die Folgen eines Kürzelwechsels zählen über alle Boards; nur der Superadmin mit Sitzung sieht sie (R00052, PO #202).
    public static bool DarfKuerzelAendern(AngemeldeterBenutzer benutzer) =>
        benutzer.IstSuperadmin && benutzer.Zugang == Zugangsart.Sitzung;

    // Stilllegen und Zurückholen: nur mit Sitzung, nie mit einem Key, auch nicht mit dem des Superadmins (R00054, bis I0031 anders entscheidet).
    public static bool DarfPersonenzustandAendern(AngemeldeterBenutzer benutzer) => benutzer.Zugang == Zugangsart.Sitzung;

    // Einen abgebildeten Menschen legt nur der Superadmin mit Sitzung still (R00054); die Oberfläche fragt es über GET /api/wer.
    public static bool DarfMenschenStilllegen(AngemeldeterBenutzer benutzer) => benutzer.IstSuperadmin && benutzer.Zugang == Zugangsart.Sitzung;

    public static bool DarfKlassenvorgabePflegen(AngemeldeterBenutzer benutzer) => benutzer.IstSuperadmin;

    public static bool DarfAnwendungsregisterPflegen(AngemeldeterBenutzer benutzer) => benutzer.IstSuperadmin;
}
