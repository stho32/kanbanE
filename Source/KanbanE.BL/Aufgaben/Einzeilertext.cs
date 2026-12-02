using System.Globalization;
using System.Text;

namespace KanbanE.BL.Aufgaben;

// Eine Zeichenregel für Titel und Labels (Angriffsmatrix I0101 F3): NFC vor Trim und Zählung, keine Steuer- und Zeilentrennzeichen,
// keine Richtungsumschalter, mindestens ein sichtbares Zeichen. Gezählt wird in Codepunkten.
internal static class Einzeilertext
{
    public static string? Pruefe(string? roh, int hoechstensCodepunkte)
    {
        if (roh is null)
        {
            return null;
        }

        var istUnicodeText = IstNormalisierbar(roh);
        if (!istUnicodeText)
        {
            return null;
        }

        var getrimmt = roh.Normalize(NormalizationForm.FormC).Trim();
        var codepunkte = getrimmt.EnumerateRunes().ToList();
        var hatPassendeLaenge = codepunkte.Count > 0 && codepunkte.Count <= hoechstensCodepunkte;
        var traegtSteuerzeichen = codepunkte.Any(IstSteuerOderZeilentrennzeichen);
        var istSichtbar = codepunkte.Any(IstSichtbar);
        var schaltetDieRichtungUm = codepunkte.Any(SchaltetDieTextrichtungUm);
        if (!hatPassendeLaenge || traegtSteuerzeichen || !istSichtbar || schaltetDieRichtungUm)
        {
            return null;
        }

        return getrimmt;
    }

    // Ein einzelnes Surrogat ist kein Unicode-Text; Normalize wirft dann.
    private static bool IstNormalisierbar(string text)
    {
        try
        {
            text.Normalize(NormalizationForm.FormC);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    // U+2028 und U+2029 sind Zeilen- und Absatztrenner, auch wenn Unicode sie nicht als Steuerzeichen führt.
    private static bool IstSteuerOderZeilentrennzeichen(Rune codepunkt) => Rune.GetUnicodeCategory(codepunkt) is
        UnicodeCategory.Control or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;

    // Ein Text braucht ein Zeichen, das man sieht: Buchstabe, Ziffer, Satzzeichen oder Symbol; nur Leer-, Format- und Kombinationszeichen wirken leer.
    private static bool IstSichtbar(Rune codepunkt) => Rune.GetUnicodeCategory(codepunkt) is
        UnicodeCategory.UppercaseLetter or UnicodeCategory.LowercaseLetter or UnicodeCategory.TitlecaseLetter or UnicodeCategory.ModifierLetter
        or UnicodeCategory.OtherLetter or UnicodeCategory.DecimalDigitNumber or UnicodeCategory.LetterNumber or UnicodeCategory.OtherNumber
        or UnicodeCategory.ConnectorPunctuation or UnicodeCategory.DashPunctuation or UnicodeCategory.OpenPunctuation
        or UnicodeCategory.ClosePunctuation or UnicodeCategory.InitialQuotePunctuation or UnicodeCategory.FinalQuotePunctuation
        or UnicodeCategory.OtherPunctuation or UnicodeCategory.MathSymbol or UnicodeCategory.CurrencySymbol
        or UnicodeCategory.ModifierSymbol or UnicodeCategory.OtherSymbol;

    // Einbettungen, Überschreibungen und Isolate (U+202A–U+202E, U+2066–U+2069) verdrehen auch den Text daneben; die Marken LRM und RLM bleiben erlaubt.
    private static bool SchaltetDieTextrichtungUm(Rune codepunkt) => codepunkt.Value is >= 0x202A and <= 0x202E or >= 0x2066 and <= 0x2069;
}
