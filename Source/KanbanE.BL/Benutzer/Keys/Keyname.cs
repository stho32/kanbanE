using KanbanE.BL.Fremdtext;

namespace KanbanE.BL.Benutzer.Keys;

internal static class Keyname
{
    private const int Hoechstlaenge = 64;

    public static string? GueltigerWert(string eingabe)
    {
        var name = Einzeiler.Pruefe(eingabe);
        if (name is null)
        {
            return null;
        }

        var hatGueltigeLaenge = name.Length <= Hoechstlaenge;
        if (!hatGueltigeLaenge)
        {
            return null;
        }

        return name;
    }
}
