using System.Buffers;
using System.Globalization;
using System.Text;
using KanbanE.BL.Anwendungsregister;

namespace KanbanE.BL.Aufgaben.Aufgabenherkunft;

// Regel in zwei Sprachen: dieselbe Prüfung macht aufgabe-herkunft.js im Browser (B0534, B0543). Getrennt wird am ersten Doppelpunkt,
// das Kürzel folgt der Regel des Registers, der Verweis hat 1–100 Codepunkte ohne Leerraum (White_Space), Steuer- und Formatzeichen
// und ohne unpaarige Ersatzzeichen. Nie getrimmt, nie gefaltet: verglichen wird binär.
internal static class Aufgabenherkunftspruefung
{
    public const int HoechstensCodepunkte = 100;

    public static Aufgabenherkunftsangabe? Pruefe(string element)
    {
        var trenner = element.IndexOf(':', StringComparison.Ordinal);
        if (trenner < 0)
        {
            return null;
        }

        var kuerzel = element[..trenner];
        var verweis = element[(trenner + 1)..];
        var hatGueltigesKuerzel = Anwendungskuerzel.Pruefe(kuerzel) is null;
        var laenge = Laenge(verweis);
        var hatGueltigenVerweis = laenge is >= 1 and <= HoechstensCodepunkte;
        if (!hatGueltigesKuerzel || !hatGueltigenVerweis)
        {
            return null;
        }

        return new Aufgabenherkunftsangabe(kuerzel, verweis);
    }

    // Länge in Codepunkten; null, wenn ein Zeichen nicht erlaubt ist.
    public static int? Laenge(string verweis)
    {
        var rest = verweis.AsSpan();
        var laenge = 0;
        while (!rest.IsEmpty)
        {
            var status = Rune.DecodeFromUtf16(rest, out var zeichen, out var verbraucht);
            var istVerboten = status != OperationStatus.Done || IstVerboten(zeichen);
            if (istVerboten)
            {
                return null;
            }

            rest = rest[verbraucht..];
            laenge++;
        }

        return laenge;
    }

    private static bool IstVerboten(Rune zeichen)
    {
        var kategorie = Rune.GetUnicodeCategory(zeichen);
        return Rune.IsWhiteSpace(zeichen) || kategorie is UnicodeCategory.Control or UnicodeCategory.Format;
    }
}
