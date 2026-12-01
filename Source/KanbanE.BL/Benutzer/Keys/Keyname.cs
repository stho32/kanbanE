namespace KanbanE.BL.Benutzer.Keys;

internal static class Keyname
{
    private const int Hoechstlaenge = 64;

    public static string? GueltigerWert(string eingabe)
    {
        var hatSteuerzeichen = eingabe.Any(char.IsControl);
        if (hatSteuerzeichen)
        {
            return null;
        }

        var name = eingabe.Trim();
        var hatGueltigeLaenge = name.Length is > 0 and <= Hoechstlaenge;
        if (!hatGueltigeLaenge)
        {
            return null;
        }

        return name;
    }
}
