using System.Text.Json;

namespace KanbanE.BL.Boards.Fever;

// Die Auflösung: die Wörter „tag“, „woche“, „monat“ (genau so, klein, ordinal verglichen — nie Kultur) für 1, 7 und 30 Tage. „woche“ meint die Auflösung, nicht die Woche der Einstellung.
public static class Feveraufloesung
{
    public static readonly IReadOnlyList<(string Wort, int Tage)> Erlaubt = [("tag", 1), ("woche", 7), ("monat", 30)];

    // null heißt: keine zulässige Auflösung (auch jede Zahl, `true` und jede andere Schreibweise).
    public static int? Pruefe(JsonElement wert)
    {
        var istText = wert.ValueKind == JsonValueKind.String;
        if (!istText)
        {
            return null;
        }

        var text = wert.GetString();
        foreach (var (wort, tage) in Erlaubt)
        {
            var istDasWort = string.Equals(text, wort, StringComparison.Ordinal);
            if (istDasWort)
            {
                return tage;
            }
        }

        return null;
    }

    public static string Wort(int tage) => Erlaubt.Single(eintrag => eintrag.Tage == tage).Wort;
}
