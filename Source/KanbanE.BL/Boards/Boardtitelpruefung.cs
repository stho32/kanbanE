using System.Text;
using System.Text.RegularExpressions;

namespace KanbanE.BL.Boards;

public static partial class Boardtitelpruefung
{
    private const int HoechsteTitelcodepunkte = 100;
    private const int LaengsterSlug = 40;

    public static Titelergebnis Pruefe(string titel)
    {
        var getrimmt = Normalisiere(titel).Trim();
        var istLeer = getrimmt.Length == 0;
        if (istLeer)
        {
            return new TitelUngueltig(Titelgrund.Leer);
        }

        var istZuLang = getrimmt.EnumerateRunes().Count() > HoechsteTitelcodepunkte;
        if (istZuLang)
        {
            return new TitelUngueltig(Titelgrund.ZuLang);
        }

        var slug = LeiteSlugAb(getrimmt);
        var hatKeineAdresse = slug.Length == 0;
        if (hatKeineAdresse)
        {
            return new TitelUngueltig(Titelgrund.OhneAdresse);
        }

        return new Boardtitel(getrimmt, slug);
    }

    private static string Normalisiere(string titel)
    {
        try
        {
            return titel.Normalize(NormalizationForm.FormC);
        }
        catch (ArgumentException)
        {
            // Ein einzelnes Surrogat ist kein gültiger Unicode-Text; die Grenze weist es vorher ab, hier bleibt der Titel unverändert.
            return titel;
        }
    }

    private static string LeiteSlugAb(string titel)
    {
        var umgeschrieben = titel.ToLowerInvariant()
            .Replace("ä", "ae", StringComparison.Ordinal)
            .Replace("ö", "oe", StringComparison.Ordinal)
            .Replace("ü", "ue", StringComparison.Ordinal)
            .Replace("ß", "ss", StringComparison.Ordinal);
        var slug = Trennerfolge().Replace(umgeschrieben, "-").Trim('-');
        var laenge = Math.Min(slug.Length, LaengsterSlug);
        return slug[..laenge].TrimEnd('-');
    }

    [GeneratedRegex("[^a-z0-9]+", RegexOptions.CultureInvariant)]
    private static partial Regex Trennerfolge();
}
