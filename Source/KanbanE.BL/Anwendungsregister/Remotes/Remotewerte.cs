using System.Text.RegularExpressions;
using KanbanE.BL.Fremdtext;

namespace KanbanE.BL.Anwendungsregister.Remotes;

internal static partial class Remotekuerzel
{
    public const string Ungueltig = "remote.kuerzel-ungueltig";

    public static string? Pruefe(string text)
    {
        var hatGueltigeForm = Form().IsMatch(text);
        if (hatGueltigeForm)
        {
            return null;
        }

        return Ungueltig;
    }

    [GeneratedRegex(@"\A[a-z0-9]{1,8}\z", RegexOptions.CultureInvariant)]
    private static partial Regex Form();
}

internal static class Remotename
{
    public const string Ungueltig = "remote.name-ungueltig";
    private const int MaximaleCodepunkte = 60;

    // Die Speicherform (getrimmt, NFC) oder null, wenn der Name keine gültige einzeilige Bezeichnung ist.
    public static string? GueltigerWert(string text)
    {
        var name = Einzeiler.Pruefe(text);
        if (name is null)
        {
            return null;
        }

        var istZuLang = Einzeiler.IstLaenger(name, MaximaleCodepunkte);
        if (istZuLang)
        {
            return null;
        }

        return name;
    }
}

// Der Pfad einer Zuordnung ist relativ zur Basis des Remotes: Segmente aus ASCII, nie mit . oder - am Anfang, kein : (ADR-0050).
internal static partial class Remotepfad
{
    public const string Ungueltig = "anwendung.pfad-ungueltig";
    private const int HoechstlaengeInZeichen = 200;
    private const string Segment = "[A-Za-z0-9_~+][A-Za-z0-9._~+-]{0,99}";

    public static string? Pruefe(string text)
    {
        var hatGueltigeLaengeUndForm = text.Length is >= 1 and <= HoechstlaengeInZeichen && Form().IsMatch(text);
        if (hatGueltigeLaengeUndForm)
        {
            return null;
        }

        return Ungueltig;
    }

    [GeneratedRegex(@"\A" + Segment + "(/" + Segment + @")*\z", RegexOptions.CultureInvariant)]
    private static partial Regex Form();
}

// Die Adresse einer Zuordnung ist Basis + Pfad, byte-genau, ohne Normalisierung, ohne Uri und ohne Trenner; gebildet nur beim Lesen
// aus geprüften Werten, nie gespeichert (ADR-0050, Entscheidung 1-A).
internal static class Klonadresse
{
    public static string Bilde(string basis, string pfad) => string.Concat(basis, pfad);
}
