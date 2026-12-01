namespace KanbanE.BL.Personen;

internal static class Personenname
{
    private const int HoechstlaengeInUtf16Einheiten = 200;

    internal static string? GueltigerAnzeigename(string rohname)
    {
        var name = rohname.Trim();
        var istGueltig = name.Length is > 0 and <= HoechstlaengeInUtf16Einheiten && !name.Any(char.IsControl);
        if (istGueltig)
        {
            return name;
        }

        return null;
    }
}
