namespace KanbanE.AcceptanceTests.Testumgebung;

internal static class Protokollleser
{
    public static IReadOnlyList<Protokollzeile> AusKonsole(IEnumerable<string> ausgabezeilen)
    {
        return ausgabezeilen.Select(Protokollzeile.Lies).OfType<Protokollzeile>().ToList();
    }

    public static IReadOnlyList<string> NichtLesbareZeilen(IEnumerable<string> ausgabezeilen)
    {
        return ausgabezeilen.Where(zeile => Protokollzeile.Lies(zeile) is null).ToList();
    }

    public static IReadOnlyList<string> DateiZeilen(string ordner)
    {
        var ordnerBesteht = Directory.Exists(ordner);
        if (!ordnerBesteht)
        {
            return [];
        }

        var zeilen = new List<string>();
        foreach (var datei in Directory.GetFiles(ordner, "kanbanE-*.json").Order(StringComparer.Ordinal))
        {
            zeilen.AddRange(LiesGeteilt(datei).Split('\n', StringSplitOptions.RemoveEmptyEntries));
        }

        return zeilen;
    }

    public static IReadOnlyList<Protokollzeile> AusDatei(string ordner)
    {
        return DateiZeilen(ordner).Select(Protokollzeile.Lies).OfType<Protokollzeile>().ToList();
    }

    private static string LiesGeteilt(string pfad)
    {
        using var datei = new FileStream(pfad, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var leser = new StreamReader(datei);
        return leser.ReadToEnd();
    }
}
