namespace KanbanE.Tools.Lizenzen;

internal static class Uebernahmen
{
    private const string Herkunftsmarke = "kanbanD";

    public static string[] Lies(string liste, IReadOnlyDictionary<string, string> ersteZeilenDerWebdateien)
    {
        var namen = liste.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var name in namen.Where(name => !ersteZeilenDerWebdateien.ContainsKey(name)))
        {
            throw new InvalidDataException($"Übernommene Datei [{name}] fehlt in wwwroot; Liste kanbanD-uebernommen.txt anpassen.");
        }

        foreach (var datei in ersteZeilenDerWebdateien.Where(datei => datei.Value.Contains(Herkunftsmarke, StringComparison.Ordinal)))
        {
            var istGelistet = namen.Contains(datei.Key, StringComparer.Ordinal);
            if (!istGelistet)
            {
                throw new InvalidDataException($"Datei [{datei.Key}] nennt {Herkunftsmarke}, steht aber nicht in kanbanD-uebernommen.txt.");
            }
        }

        return namen.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
    }
}
