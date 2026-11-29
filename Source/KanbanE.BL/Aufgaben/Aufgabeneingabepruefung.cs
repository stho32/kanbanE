using System.Globalization;
using System.Text;

namespace KanbanE.BL.Aufgaben;

public static class Aufgabeneingabepruefung
{
    private const int HoechsteTitelcodepunkte = 200;
    private const int HoechsteZustaendige = 20;

    public static Aufgabeneingabeergebnis Pruefe(string? titel, IReadOnlyList<string>? zustaendige)
    {
        var gepruefterTitel = PruefeTitel(titel);
        if (gepruefterTitel is null)
        {
            return new Aufgabeneingabeergebnis.UngueltigerTitel();
        }

        var ohneDoppel = OhneDoppel(zustaendige);
        var sindEsZuViele = ohneDoppel.Count > HoechsteZustaendige;
        if (sindEsZuViele)
        {
            return new Aufgabeneingabeergebnis.UngueltigeZustaendige();
        }

        return new Aufgabeneingabeergebnis.Gueltig(new Aufgabeneingabe(gepruefterTitel, new Kuerzelliste(ohneDoppel)));
    }

    private static string? PruefeTitel(string? titel)
    {
        if (titel is null)
        {
            return null;
        }

        var istUnicodeText = IstNormalisierbar(titel);
        if (!istUnicodeText)
        {
            return null;
        }

        var getrimmt = titel.Normalize(NormalizationForm.FormC).Trim();
        var codepunkte = getrimmt.EnumerateRunes().ToList();
        var hatPassendeLaenge = codepunkte.Count is > 0 and <= HoechsteTitelcodepunkte;
        var traegtSteuerzeichen = codepunkte.Any(IstSteuerzeichen);
        var istSichtbar = codepunkte.Any(IstSichtbar);
        var schaltetDieRichtungUm = codepunkte.Any(SchaltetDieTextrichtungUm);
        if (!hatPassendeLaenge || traegtSteuerzeichen || !istSichtbar || schaltetDieRichtungUm)
        {
            return null;
        }

        return getrimmt;
    }

    // Ein einzelnes Surrogat ist kein Unicode-Text; Normalize wirft dann.
    private static bool IstNormalisierbar(string titel)
    {
        try
        {
            titel.Normalize(NormalizationForm.FormC);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static bool IstSteuerzeichen(Rune codepunkt) => Rune.GetUnicodeCategory(codepunkt) == UnicodeCategory.Control;

    // Ein Titel braucht ein Zeichen, das man sieht: Buchstabe, Ziffer, Satzzeichen oder Symbol; nur Leer-, Format- und Kombinationszeichen wirken leer.
    private static bool IstSichtbar(Rune codepunkt) => Rune.GetUnicodeCategory(codepunkt) is
        UnicodeCategory.UppercaseLetter or UnicodeCategory.LowercaseLetter or UnicodeCategory.TitlecaseLetter or UnicodeCategory.ModifierLetter
        or UnicodeCategory.OtherLetter or UnicodeCategory.DecimalDigitNumber or UnicodeCategory.LetterNumber or UnicodeCategory.OtherNumber
        or UnicodeCategory.ConnectorPunctuation or UnicodeCategory.DashPunctuation or UnicodeCategory.OpenPunctuation
        or UnicodeCategory.ClosePunctuation or UnicodeCategory.InitialQuotePunctuation or UnicodeCategory.FinalQuotePunctuation
        or UnicodeCategory.OtherPunctuation or UnicodeCategory.MathSymbol or UnicodeCategory.CurrencySymbol
        or UnicodeCategory.ModifierSymbol or UnicodeCategory.OtherSymbol;

    // Einbettungen, Überschreibungen und Isolate (U+202A–U+202E, U+2066–U+2069) verdrehen auch den Text um den Titel; die Marken LRM und RLM bleiben erlaubt.
    private static bool SchaltetDieTextrichtungUm(Rune codepunkt) => codepunkt.Value is >= 0x202A and <= 0x202E or >= 0x2066 and <= 0x2069;

    private static List<string> OhneDoppel(IReadOnlyList<string>? zustaendige)
    {
        var ohneDoppel = new List<string>();
        if (zustaendige is null)
        {
            return ohneDoppel;
        }

        foreach (var kuerzel in zustaendige)
        {
            var istNeu = !ohneDoppel.Contains(kuerzel, StringComparer.Ordinal);
            if (istNeu)
            {
                ohneDoppel.Add(kuerzel);
            }
        }

        return ohneDoppel;
    }
}
