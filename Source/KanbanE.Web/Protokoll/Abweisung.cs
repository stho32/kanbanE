namespace KanbanE.Web.Protokoll;

internal static class Abweisung
{
    private const string Schluessel = "kanbanE.abweisungsgrund";

    // Jede abweisende Stelle nennt ihren Grund hier und antwortet mit demselben Fehlercode.
    public static Fehlerantwort Merke(HttpContext kontext, string grund)
    {
        kontext.Items[Schluessel] = grund;
        return new Fehlerantwort(grund);
    }

    public static string? GrundVon(HttpContext kontext)
    {
        var hatGrund = kontext.Items.TryGetValue(Schluessel, out var grund) && grund is string;
        if (!hatGrund)
        {
            return null;
        }

        return (string)grund!;
    }
}
