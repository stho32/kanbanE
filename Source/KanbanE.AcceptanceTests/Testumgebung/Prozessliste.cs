using System.Globalization;

namespace KanbanE.AcceptanceTests.Testumgebung;

internal static class Prozessliste
{
    public static int Elternprozess(int prozessId)
    {
        var felder = LiesStat(prozessId);
        return int.Parse(felder[1], CultureInfo.InvariantCulture);
    }

    public static IReadOnlyList<int> Kindprozesse(int elternprozessId)
    {
        var kinder = new List<int>();
        foreach (var ordner in Directory.EnumerateDirectories("/proc"))
        {
            var name = Path.GetFileName(ordner);
            var istProzessId = int.TryParse(name, NumberStyles.Integer, CultureInfo.InvariantCulture, out var prozessId);
            if (!istProzessId)
            {
                continue;
            }

            IReadOnlyList<string> felder;
            try
            {
                felder = LiesStat(prozessId);
            }
            catch (IOException)
            {
                continue;
            }

            var eltern = int.Parse(felder[1], CultureInfo.InvariantCulture);
            if (eltern == elternprozessId)
            {
                kinder.Add(prozessId);
            }
        }

        return kinder;
    }

    private static IReadOnlyList<string> LiesStat(int prozessId)
    {
        var inhalt = File.ReadAllText($"/proc/{prozessId}/stat");
        var endeDesNamens = inhalt.LastIndexOf(')');
        var rest = inhalt[(endeDesNamens + 1)..];
        return rest.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }
}
