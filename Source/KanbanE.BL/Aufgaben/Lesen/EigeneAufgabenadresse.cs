using System.Globalization;
using KanbanE.BL.Boards;

namespace KanbanE.BL.Aufgaben.Lesen;

internal sealed record EigeneAufgabenadresse(string Kreis, long Nummer)
{
    private const int MaximaleAdresslaenge = 60;

    public static EigeneAufgabenadresse? Aus(string? roh)
    {
        if (roh is null)
        {
            return null;
        }

        var hatAdresslaenge = roh.Length <= MaximaleAdresslaenge;
        if (!hatAdresslaenge)
        {
            return null;
        }

        var trenner = roh.IndexOf('#');
        var hatKreis = trenner > 0;
        if (!hatKreis)
        {
            return null;
        }

        var kreis = roh[..trenner];
        return LiesNummer(kreis, roh.AsSpan(trenner + 1));
    }

    private static EigeneAufgabenadresse? LiesNummer(string kreis, ReadOnlySpan<char> zahl)
    {
        var istFormgueltig = Boardslug.KannEinSlugSein(kreis) && HatKanonischeZiffern(zahl);
        if (!istFormgueltig)
        {
            return null;
        }

        var hatGueltigeZahl = long.TryParse(zahl, NumberStyles.None, CultureInfo.InvariantCulture, out var nummer);
        if (!hatGueltigeZahl)
        {
            return null;
        }

        return new EigeneAufgabenadresse(kreis, nummer);
    }

    private static bool HatKanonischeZiffern(ReadOnlySpan<char> zahl) =>
        !zahl.IsEmpty && zahl[0] != '0' && zahl.IndexOfAnyExceptInRange('0', '9') < 0;
}
