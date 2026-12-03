using KanbanE.BL.Fremdtext;

namespace KanbanE.BL.Personen;

internal static class Personenname
{
    private const int HoechstlaengeInUtf16Einheiten = 200;

    internal static string? GueltigerAnzeigename(string rohname)
    {
        var name = Einzeiler.Pruefe(rohname);
        if (name is null)
        {
            return null;
        }

        var passtInDieSpalte = name.Length <= HoechstlaengeInUtf16Einheiten;
        if (!passtInDieSpalte)
        {
            return null;
        }

        return name;
    }
}
