using System.Text.RegularExpressions;
using KanbanE.BL.Fremdtext;

namespace KanbanE.BL.Boards;

public static partial class Boardtitelpruefung
{
    private const int HoechsteTitelcodepunkte = 100;
    private const int LaengsterSlug = 40;

    public static Titelergebnis Pruefe(string titel)
    {
        var istLeer = titel.Trim().Length == 0;
        if (istLeer)
        {
            return new TitelUngueltig(Titelgrund.Leer);
        }

        var getrimmt = Einzeiler.Pruefe(titel);
        if (getrimmt is null)
        {
            return new TitelUngueltig(Titelgrund.Ungueltig);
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
