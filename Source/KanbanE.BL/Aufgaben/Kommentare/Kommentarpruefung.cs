using System.Globalization;
using System.Text;
using KanbanE.BL.Aufgaben.Aendern;

namespace KanbanE.BL.Aufgaben.Kommentare;

// Zeichen und Länge wie die Beschreibung (B0493): kein U+0000, keine unpaarigen Ersatzzeichen, höchstens 20 000 Codepunkte nach der
// Vereinheitlichung der Zeilenenden. Anders als dort ist „leer“ ein Fehler: nur White_Space und Formatzeichen (Cf) je Codepunkt —
// dieselbe Regel prüft der Browser (aufgabe-kommentare.js), string.IsNullOrWhiteSpace und eine Prüfung je char wichen davon ab.
internal static class Kommentarpruefung
{
    public static Kommentarpruefergebnis Pruefe(string rohtext)
    {
        var gepruefterText = Aufgabenbeschreibungspruefung.Pruefe(rohtext);
        if (gepruefterText is Beschreibungsergebnis.BeschreibungUngueltig ungueltig)
        {
            return new Kommentarpruefergebnis.KommentarUngueltig(Grund(ungueltig.Grund));
        }

        var text = ((Beschreibungsergebnis.BeschreibungGueltig)gepruefterText).Beschreibung;
        var istLeer = BestehtNurAusLeerraum(text.Text);
        if (istLeer)
        {
            return new Kommentarpruefergebnis.KommentarUngueltig(Kommentargrund.Leer);
        }

        return new Kommentarpruefergebnis.KommentarGueltig(new Kommentartext(text.Text, text.Laenge));
    }

    private static Kommentargrund Grund(Beschreibungsgrund grund) => grund switch
    {
        Beschreibungsgrund.ZuLang => Kommentargrund.ZuLang,
        Beschreibungsgrund.UngueltigesZeichen => Kommentargrund.Ungueltig,
        _ => throw new InvalidOperationException("Unbekannter Grund eines ungültigen Texts.")
    };

    private static bool BestehtNurAusLeerraum(string text)
    {
        foreach (var zeichen in text.EnumerateRunes())
        {
            var istLeerraum = Rune.IsWhiteSpace(zeichen) || Rune.GetUnicodeCategory(zeichen) == UnicodeCategory.Format;
            if (!istLeerraum)
            {
                return false;
            }
        }

        return true;
    }
}
