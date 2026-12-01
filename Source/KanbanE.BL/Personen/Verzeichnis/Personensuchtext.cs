namespace KanbanE.BL.Personen.Verzeichnis;

internal static class Personensuchtext
{
    private const int HoechsteLaengeInUtf16Einheiten = 64;
    private const char Tabulator = '\t';

    // Ein Tabulator am Rand ist Leerraum wie ein Leerzeichen; jedes andere Steuerzeichen (auch Zeilenwechsel) weist den Suchtext ab.
    public static string? Bereinige(string roh, int kleinsteLaenge)
    {
        var enthaeltSteuerzeichen = roh.Any(IstSteuerzeichenAusserTabulator);
        if (enthaeltSteuerzeichen)
        {
            return null;
        }

        var suchtext = roh.Trim();
        var hatErlaubteLaenge = suchtext.Length >= kleinsteLaenge && suchtext.Length <= HoechsteLaengeInUtf16Einheiten;
        if (!hatErlaubteLaenge)
        {
            return null;
        }

        var enthaeltTabulatorImInneren = suchtext.Contains(Tabulator);
        if (enthaeltTabulatorImInneren)
        {
            return null;
        }

        return suchtext;
    }

    private static bool IstSteuerzeichenAusserTabulator(char zeichen) => char.IsControl(zeichen) && zeichen != Tabulator;
}
