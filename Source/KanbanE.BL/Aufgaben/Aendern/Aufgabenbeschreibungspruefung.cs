using System.Buffers;
using System.Text;

namespace KanbanE.BL.Aufgaben.Aendern;

// Dieselbe Regel zählt der Browser im Feld: Codepunkte nach der Vereinheitlichung der Zeilenenden (B0493, B0500).
internal static class Aufgabenbeschreibungspruefung
{
    public const int HoechstensCodepunkte = 20_000;

    public static Beschreibungsergebnis Pruefe(string rohtext)
    {
        var text = VereinheitlicheZeilenenden(rohtext);
        var laenge = ZaehleCodepunkte(text);
        if (laenge is null)
        {
            return new Beschreibungsergebnis.BeschreibungUngueltig(Beschreibungsgrund.UngueltigesZeichen);
        }

        var istZuLang = laenge > HoechstensCodepunkte;
        if (istZuLang)
        {
            return new Beschreibungsergebnis.BeschreibungUngueltig(Beschreibungsgrund.ZuLang);
        }

        return new Beschreibungsergebnis.BeschreibungGueltig(new Aufgabenbeschreibung(text, laenge.Value));
    }

    private static string VereinheitlicheZeilenenden(string text) =>
        text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');

    private static int? ZaehleCodepunkte(string text)
    {
        var rest = text.AsSpan();
        var laenge = 0;
        while (!rest.IsEmpty)
        {
            var status = Rune.DecodeFromUtf16(rest, out var zeichen, out var verbraucht);
            var istUngueltig = status != OperationStatus.Done || zeichen.Value == 0;
            if (istUngueltig)
            {
                return null;
            }

            rest = rest[verbraucht..];
            laenge++;
        }

        return laenge;
    }
}
