using System.Text;
using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Fremdtext;

namespace KanbanE.BL.Aufgaben.Ausgliedern;

// Titel und Beschreibung der neuen Aufgabe aus dem Text der Teilaufgabe (ADR-0056 Festlegung 6, PO #234): bis 200 Codepunkte ist der Text der Titel;
// darüber sind es die ersten 199 Codepunkte ohne Rand-Leerraum plus „…“, und der volle Text wird die Beschreibung. Gezählt wird in Codepunkten (Runen),
// nie in UTF-16-Einheiten: ein Ersatzpaar wird nie getrennt. Beide Teile laufen durch die Regeln, die auch Anlegen und Ändern anwenden; ein Altbestand,
// den sie abweisen, ergibt null (kein Schreiben, nie ein 500).
internal sealed record Ausgliederungstext(string Titel, string? Beschreibung)
{
    private const string Auslassung = "…";

    public static Ausgliederungstext? Bilde(string teilaufgabentext)
    {
        var runen = teilaufgabentext.EnumerateRunes().ToArray();
        var passtInDenTitel = runen.Length <= Titelregel.HoechstensCodepunkte;
        if (passtInDenTitel)
        {
            var titel = Titelregel.Pruefe(teilaufgabentext);
            return titel is null ? null : new Ausgliederungstext(titel, null);
        }

        var gekuerzt = KuerzeOhneRandleerraum(runen, Titelregel.HoechstensCodepunkte - 1) + Auslassung;
        var gepruefterTitel = Titelregel.Pruefe(gekuerzt);
        var beschreibung = Aufgabenbeschreibungspruefung.Pruefe(teilaufgabentext);
        if (gepruefterTitel is null || beschreibung is not Beschreibungsergebnis.BeschreibungGueltig gueltig)
        {
            return null;
        }

        return new Ausgliederungstext(gepruefterTitel, gueltig.Beschreibung.Text);
    }

    private static string KuerzeOhneRandleerraum(Rune[] runen, int anzahl)
    {
        var ende = anzahl;
        while (ende > 0 && (Rune.IsWhiteSpace(runen[ende - 1]) || Zeichenklasse.IstFuellzeichen(runen[ende - 1])))
        {
            ende--;
        }

        var kopf = new StringBuilder();
        for (var stelle = 0; stelle < ende; stelle++)
        {
            kopf.Append(runen[stelle].ToString());
        }

        return kopf.ToString();
    }
}
