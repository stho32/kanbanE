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
        if (!hatPassendeLaenge || traegtSteuerzeichen)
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
