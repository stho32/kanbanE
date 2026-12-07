using System.Globalization;

namespace KanbanE.BL.Abfragen;

public static class Ziffernspanne
{
    public static long? Lies(Abfragewert wert, long vorgabe, long kleinste, long groesste)
    {
        if (wert.KommtMehrfach)
        {
            return null;
        }

        if (wert.Text is null)
        {
            return vorgabe;
        }

        var hatKanonischeSchreibweise = IstKanonischeZiffernfolge(wert.Text);
        if (!hatKanonischeSchreibweise)
        {
            return null;
        }

        var istLesbar = long.TryParse(wert.Text, NumberStyles.None, CultureInfo.InvariantCulture, out var zahl);
        var liegtInDerSpanne = istLesbar && zahl >= kleinste && zahl <= groesste;
        if (!liegtInDerSpanne)
        {
            return null;
        }

        return zahl;
    }

    private static bool IstKanonischeZiffernfolge(string text)
    {
        const int hoechsteLaenge = 19;
        var laengeIstZulaessig = text.Length is > 0 and <= hoechsteLaenge;
        if (!laengeIstZulaessig)
        {
            return false;
        }

        var hatFuehrendeNull = text.Length > 1 && text[0] == '0';
        var ziffern = text.AsSpan();
        return !hatFuehrendeNull && ziffern.IndexOfAnyExceptInRange('0', '9') < 0;
    }
}
