using System.Text.RegularExpressions;

namespace KanbanE.BL.Aufgaben.Lesen;

// Nur ASCII-Hex 8-4-4-4-12: Guid.TryParse nähme Klammern, Leerraum und 32 Ziffern ohne Bindestriche, \d auch fremde Ziffern,
// und $ passte vor einem abschließenden Zeilenende — im Browser gilt dieselbe Form.
public sealed partial record Aufgabenkennung(Guid Wert)
{
    public string Text => Wert.ToString("D");

    public static Aufgabenkennung? Aus(string? roh)
    {
        var hatDieForm = roh is not null && Form().IsMatch(roh);
        if (!hatDieForm)
        {
            return null;
        }

        return new Aufgabenkennung(Guid.ParseExact(roh!, "D"));
    }

    [GeneratedRegex(@"\A[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\z", RegexOptions.CultureInvariant)]
    private static partial Regex Form();
}
