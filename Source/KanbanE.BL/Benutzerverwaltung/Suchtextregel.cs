namespace KanbanE.BL.Benutzerverwaltung;

internal static class Suchtextregel
{
    private const int HoechsteLaengeInUtf16Einheiten = 64;

    public static string? Bereinige(string roh, int kleinsteLaenge)
    {
        var suchtext = roh.Trim();
        var hatErlaubteLaenge = suchtext.Length >= kleinsteLaenge && suchtext.Length <= HoechsteLaengeInUtf16Einheiten;
        if (!hatErlaubteLaenge)
        {
            return null;
        }

        var enthaeltSteuerzeichen = suchtext.Any(char.IsControl);
        if (enthaeltSteuerzeichen)
        {
            return null;
        }

        return suchtext;
    }
}
