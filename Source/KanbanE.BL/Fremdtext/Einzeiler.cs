using System.Buffers;
using System.Text;

namespace KanbanE.BL.Fremdtext;

// Die eine Zeichenregel für einzeilige Namen, Titel und Bezeichnungen (R00061, ADR-0052 Teil 2). Geprüft wird der gesendete Text
// samt Rand, gespeichert in NFC und getrimmt. Einzige Ausnahme: ZWJ und ZWNJ unmittelbar zwischen zwei tragenden Zeichen
// (Emoji-Folgen, persische und indische Schriften). Länge, Eindeutigkeit und Fehlercode gehören der Feldregel.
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

        var speicherform = NachNfc(roh).Trim();
        var hatSichtbaresZeichen = speicherform.EnumerateRunes().Any(Zeichenklasse.IstSichtbar);
        if (!hatSichtbaresZeichen)
        {
            return null;
        }

        return speicherform;
    }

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
            var istErlaubt = !Zeichenklasse.IstVerboten(zeichen[stelle]) || IstVerbinderZwischenTraegern(zeichen, stelle);
            if (!istErlaubt)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IstVerbinderZwischenTraegern(List<Rune> zeichen, int stelle)
    {
        var istVerbinder = IstVerbinder(zeichen[stelle]);
        var hatNachbarnBeiderseits = stelle > 0 && stelle < zeichen.Count - 1;
        if (!istVerbinder || !hatNachbarnBeiderseits)
        {
            return false;
        }

        return IstTraeger(zeichen[stelle - 1]) && IstTraeger(zeichen[stelle + 1]);
    }

    private static bool IstVerbinder(Rune zeichen) => zeichen == Nullbreitenverbinder || zeichen == Nullbreitennichtverbinder;

    private static bool IstTraeger(Rune zeichen) => !Rune.IsWhiteSpace(zeichen) && !Zeichenklasse.IstVerboten(zeichen);
}
