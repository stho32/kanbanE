using System.Text.RegularExpressions;

namespace KanbanE.BL.Aufgaben.Teilaufgaben;

// Nur ASCII-Hex 8-4-4-4-12 (Angriffsmatrix I0104 P1): Guid.TryParse nähme Klammern und 32 Ziffern ohne Bindestriche. Die Nil-Kennung
// ist keine Kennung (E5). Die Schreibweise ist immer „D“ in Kleinbuchstaben.
public sealed partial record Teilaufgabenkennung(Guid Wert)
{
    public string Text => Wert.ToString("D");

    public static Teilaufgabenkennung? Aus(string? roh)
    {
        var hatDieForm = roh is not null && Form().IsMatch(roh);
        if (!hatDieForm)
        {
            return null;
        }

        var wert = Guid.ParseExact(roh!, "D");
        if (wert == Guid.Empty)
        {
            return null;
        }

        return new Teilaufgabenkennung(wert);
    }

    [GeneratedRegex(@"\A[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\z", RegexOptions.CultureInvariant)]
    private static partial Regex Form();
}
