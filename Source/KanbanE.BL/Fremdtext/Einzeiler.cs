using System.Buffers;
using System.Globalization;
using System.Text;

namespace KanbanE.BL.Fremdtext;

// Vor NFC und Trim prüfen: Randzeichen dürfen nicht darüber entscheiden, ob ein Nachbar als Träger gilt.
internal static class Einzeiler
{
    private const char Nichtzeichen = '\uFFFE';
    private static readonly Rune Nullbreitenverbinder = new(0x200D);
    private static readonly Rune Nullbreitennichtverbinder = new(0x200C);

    public static string? Pruefe(string? roh)
    {
        if (roh is null)
        {
            return null;
        }

        var zeichen = ZeichenAus(roh);
        if (zeichen is null)
        {
            return null;
        }

        var traegtVerbotenesZeichen = TraegtVerbotenesZeichen(zeichen);
        if (traegtVerbotenesZeichen)
        {
            return null;
        }

        var normalisiert = NachNfc(roh);
        var speicherform = OhneRandLeerraumUndFueller(normalisiert);
        var hatSichtbaresZeichen = speicherform.EnumerateRunes().Any(Zeichenklasse.IstSichtbar);
        if (!hatSichtbaresZeichen)
        {
            return null;
        }

        return speicherform;
    }

    public static bool IstLeerOderNurLeerzeichen(string roh) =>
        roh.EnumerateRunes().All(IstLeerzeichen);

    private static bool IstLeerzeichen(Rune zeichen) =>
        Rune.GetUnicodeCategory(zeichen) == UnicodeCategory.SpaceSeparator;

    // Die Länge einer Speicherform, gezählt in Codepunkten; die eine Zählung für alle Feldregeln.
    public static bool IstLaenger(string speicherform, int hoechstensCodepunkte) =>
        speicherform.EnumerateRunes().Count() > hoechstensCodepunkte;

    // ICU wirft bei U+FFFE (kein NFC-Verhalten, nur ein Nichtzeichen). Nichtzeichen sind Starter ohne Zusammensetzung, daher ist die
    // Normalisierung der Stücke dazwischen gleich der des Ganzen.
    private static string NachNfc(string text)
    {
        var hatNichtzeichen = text.Contains(Nichtzeichen);
        if (!hatNichtzeichen)
        {
            return text.Normalize(NormalizationForm.FormC);
        }

        return string.Join(Nichtzeichen, text.Split(Nichtzeichen).Select(stueck => stueck.Normalize(NormalizationForm.FormC)));
    }

    private static string OhneRandLeerraumUndFueller(string text)
    {
        var rest = text.AsSpan();
        while (Rune.DecodeFromUtf16(rest, out var links, out var linkeBreite) == OperationStatus.Done && IstAmRandEntfernbar(links))
        {
            rest = rest[linkeBreite..];
        }

        while (Rune.DecodeLastFromUtf16(rest, out var rechts, out var rechteBreite) == OperationStatus.Done && IstAmRandEntfernbar(rechts))
        {
            rest = rest[..^rechteBreite];
        }

        var randIstUnveraendert = rest.Length == text.Length;
        if (randIstUnveraendert)
        {
            return text;
        }

        return rest.ToString();
    }

    private static bool IstAmRandEntfernbar(Rune zeichen) => Rune.IsWhiteSpace(zeichen) || Zeichenklasse.IstFuellzeichen(zeichen);

    // Nie EnumerateRunes auf dem Rohtext: es ersetzt ein einzelnes Surrogat still durch U+FFFD.
    private static List<Rune>? ZeichenAus(string roh)
    {
        var zeichen = new List<Rune>();
        var rest = roh.AsSpan();
        while (!rest.IsEmpty)
        {
            var status = Rune.DecodeFromUtf16(rest, out var einzeln, out var verbraucht);
            var istKaputt = status != OperationStatus.Done;
            if (istKaputt)
            {
                return null;
            }

            zeichen.Add(einzeln);
            rest = rest[verbraucht..];
        }

        return zeichen;
    }

    private static bool TraegtVerbotenesZeichen(List<Rune> zeichen)
    {
        for (var stelle = 0; stelle < zeichen.Count; stelle++)
        {
            var istAnDerStelleUnzulaessig = !IstAnDerStelleErlaubt(zeichen, stelle);
            if (istAnDerStelleUnzulaessig)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IstAnDerStelleErlaubt(List<Rune> zeichen, int stelle)
    {
        var brauchtTraeger = Zeichenklasse.IstTraegergebundenesKombinationszeichen(zeichen[stelle]);
        if (brauchtTraeger)
        {
            return stelle > 0 && IstTraeger(zeichen[stelle - 1]);
        }

        return !Zeichenklasse.IstVerboten(zeichen[stelle]) || IstVerbinderZwischenTraegern(zeichen, stelle);
    }

    private static bool IstVerbinderZwischenTraegern(List<Rune> zeichen, int stelle)
    {
        var istVerbinder = IstVerbinder(zeichen[stelle]);
        var hatNachbarnBeiderseits = stelle > 0 && stelle < zeichen.Count - 1;
        if (!istVerbinder || !hatNachbarnBeiderseits)
        {
            return false;
        }

        var links = zeichen[stelle - 1];
        var rechts = zeichen[stelle + 1];
        var linksEndetMitKombinationszeichen = Zeichenklasse.IstTraegergebundenesKombinationszeichen(links);
        if (linksEndetMitKombinationszeichen)
        {
            return stelle > 1 && IstTraeger(zeichen[stelle - 2]) && Zeichenklasse.IstSichtbar(rechts);
        }

        return IstTraeger(links) && IstTraeger(rechts);
    }

    private static bool IstVerbinder(Rune zeichen) => zeichen == Nullbreitenverbinder || zeichen == Nullbreitennichtverbinder;

    private static bool IstTraeger(Rune zeichen) => !IstAmRandEntfernbar(zeichen) && !Zeichenklasse.IstVerboten(zeichen)
        && !Zeichenklasse.IstTraegergebundenesKombinationszeichen(zeichen);
}
