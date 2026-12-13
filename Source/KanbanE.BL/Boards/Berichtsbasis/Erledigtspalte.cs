using System.Globalization;
using System.Text.Json;

namespace KanbanE.BL.Boards.Berichtsbasis;

// Die Spalten-Id von „Erledigt heißt“: eine ganze JSON-Zahl von 1 bis 2147483647 — nie Text, Fließkomma, Exponent, Wahrheitswert oder Liste. Die Form hängt nur vom Text ab und
// kommt vor jeder Abfrage; ob die Spalte zu diesem Board gehört, entscheidet erst die Suche unter der Sperre.
public static class Erledigtspalte
{
    // null heißt: keine zulässige Id.
    public static int? Pruefe(JsonElement wert)
    {
        var istZahl = wert.ValueKind == JsonValueKind.Number;
        if (!istZahl)
        {
            return null;
        }

        // Nur die Schreibweise ganzer Zahlen: „1.0“, „1e0“ und „-0“ sind andere Texte als „1“.
        var text = wert.GetRawText();
        var istGanzeZahl = text.Length is >= 1 and <= 10 && text.All(char.IsAsciiDigit);
        var istInt = istGanzeZahl && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id >= 1;
        if (!istInt)
        {
            return null;
        }

        return int.Parse(text, NumberStyles.None, CultureInfo.InvariantCulture);
    }
}
