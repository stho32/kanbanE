using System.Buffers;
using System.Globalization;
using System.Text;

namespace KanbanE.BL.Fremdtext;

// Die verbotenen Klassen einzeiliger Fremdtexte (R00061): Steuerzeichen, Zeilen- und Absatztrenner, Formatzeichen.
// Nicht zugewiesene Zeichen (Cn, auch Nichtzeichen) bleiben erlaubt, sonst lehnte ein älteres Laufzeit-Unicode neue Emoji ab.
internal static class Zeichenklasse
{
    public static bool IstVerboten(Rune zeichen) => Rune.GetUnicodeCategory(zeichen) is
        UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;

    // Für die Leerprüfung mehrzeiliger Texte (Kommentar): ein Formatzeichen trägt nichts Sichtbares.
    public static bool IstFormatzeichen(Rune zeichen) => Rune.GetUnicodeCategory(zeichen) == UnicodeCategory.Format;

    // Für Felder mit eigener Form (Verweis, Pfad): gültiges Unicode ohne verbotenes Zeichen, ohne Ausnahme und ohne NFC oder Trim.
    public static bool HatNurErlaubteZeichen(ReadOnlySpan<char> text)
    {
        var rest = text;
        while (!rest.IsEmpty)
        {
            var status = Rune.DecodeFromUtf16(rest, out var zeichen, out var verbraucht);
            var istUnzulaessig = status != OperationStatus.Done || IstVerboten(zeichen);
            if (istUnzulaessig)
            {
                return false;
            }

            rest = rest[verbraucht..];
        }

        return true;
    }

    // Sichtbar ist ein Buchstabe, eine Ziffer, ein Satzzeichen oder ein Symbol; Leer-, Format- und Kombinationszeichen wirken leer.
    public static bool IstSichtbar(Rune zeichen) => Rune.GetUnicodeCategory(zeichen) is
        UnicodeCategory.UppercaseLetter or UnicodeCategory.LowercaseLetter or UnicodeCategory.TitlecaseLetter or UnicodeCategory.ModifierLetter
        or UnicodeCategory.OtherLetter or UnicodeCategory.DecimalDigitNumber or UnicodeCategory.LetterNumber or UnicodeCategory.OtherNumber
        or UnicodeCategory.ConnectorPunctuation or UnicodeCategory.DashPunctuation or UnicodeCategory.OpenPunctuation
        or UnicodeCategory.ClosePunctuation or UnicodeCategory.InitialQuotePunctuation or UnicodeCategory.FinalQuotePunctuation
        or UnicodeCategory.OtherPunctuation or UnicodeCategory.MathSymbol or UnicodeCategory.CurrencySymbol
        or UnicodeCategory.ModifierSymbol or UnicodeCategory.OtherSymbol;
}
