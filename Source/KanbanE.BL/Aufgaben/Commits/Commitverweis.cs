using System.Text.RegularExpressions;
using KanbanE.BL.Anwendungsregister;

namespace KanbanE.BL.Aufgaben.Commits;

// Regel in zwei Sprachen: dieselbe Menge prüft der CHECK der Tabelle dbo.AufgabeCommit. Hash nur ASCII-Hex in Kleinbuchstaben und
// \A…\z statt ^…$ — $ passte vor einem abschließenden Zeilenende, der CHECK lehnte es ab (500 aus einer gültig wirkenden Eingabe).
// Nie getrimmt, nie gefaltet: die Anwendung entscheidet die Form, nicht das Gerät.
public sealed partial record Commitverweis(string Kuerzel, string Hash)
{
    public const int HoechstensZeichenJeElement = 8 + 1 + 64;

    public static Commitverweis? Pruefe(string element)
    {
        var istZuLang = element.Length > HoechstensZeichenJeElement;
        if (istZuLang)
        {
            return null;
        }

        var trenner = element.IndexOf(':', StringComparison.Ordinal);
        if (trenner < 0)
        {
            return null;
        }

        var kuerzel = element[..trenner];
        var hash = element[(trenner + 1)..];
        var hatGueltigesKuerzel = Anwendungskuerzel.Pruefe(kuerzel) is null;
        var hatGueltigenHash = HashForm().IsMatch(hash);
        if (!hatGueltigesKuerzel || !hatGueltigenHash)
        {
            return null;
        }

        return new Commitverweis(kuerzel, hash);
    }

    [GeneratedRegex(@"\A[0-9a-f]{7,64}\z", RegexOptions.CultureInvariant)]
    private static partial Regex HashForm();
}
