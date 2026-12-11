using KanbanE.BL.Abfragen;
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
        var istKreisgueltig = Boardslug.KannEinSlugSein(kreis);
        if (!istKreisgueltig)
        {
            return null;
        }

        var nummer = Ziffernspanne.Lies(new Abfragewert(zahl.ToString(), false), vorgabe: 1, kleinste: 1, groesste: long.MaxValue);
        if (nummer is null)
        {
            return null;
        }

        return new EigeneAufgabenadresse(kreis, nummer.Value);
    }
}
