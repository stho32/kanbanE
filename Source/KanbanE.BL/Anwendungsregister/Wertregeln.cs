using System.Text;
using System.Text.RegularExpressions;

namespace KanbanE.BL.Anwendungsregister;

internal static partial class Anwendungskuerzel
{
    public static string? Pruefe(string text)
    {
        var hatGueltigeForm = Form().IsMatch(text);
        if (hatGueltigeForm)
        {
            return null;
        }

        return "anwendung.kuerzel-ungueltig";
    }

    [GeneratedRegex(@"\A[a-z0-9]{1,8}\z", RegexOptions.CultureInvariant)]
    private static partial Regex Form();
}

internal static class Anwendungsname
{
    private const int MaximaleCodepunkte = 60;

    public static string? GueltigerWert(string text)
    {
        var name = text.Trim();
        var istGueltig = Anwendungszeichen.HatLaengeInCodepunkten(name, MaximaleCodepunkte) &&
            !Anwendungszeichen.HatSteuerOderZeilenumbruch(text);
        if (istGueltig)
        {
            return name;
        }

        return null;
    }
}

internal static class Repositorytext
{
    private const int MaximaleCodepunkte = 500;

    public static string? Pruefe(string? text)
    {
        if (text is null)
        {
            return null;
        }

        var hatGueltigeLaenge = Anwendungszeichen.HatLaengeInCodepunkten(text, MaximaleCodepunkte);
        var istGueltig = hatGueltigeLaenge && !char.IsWhiteSpace(text[0]) &&
            !char.IsWhiteSpace(text[^1]) && !Anwendungszeichen.HatSteuerOderZeilenumbruch(text);
        if (istGueltig)
        {
            return null;
        }

        return "anwendung.repository-ungueltig";
    }
}

internal static class Anwendungszeichen
{
    public static bool HatLaengeInCodepunkten(string text, int maximum)
    {
        var codepunkte = text.EnumerateRunes().Count();
        return codepunkte > 0 && codepunkte <= maximum;
    }

    public static bool HatSteuerOderZeilenumbruch(string text) => text.Any(IstSteuerOderZeilenumbruch);

    private static bool IstSteuerOderZeilenumbruch(char zeichen) =>
        char.IsControl(zeichen) || zeichen is '\u2028' or '\u2029';
}
