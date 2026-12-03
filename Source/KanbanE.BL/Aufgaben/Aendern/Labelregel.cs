using KanbanE.BL.Fremdtext;

namespace KanbanE.BL.Aufgaben.Aendern;

// R00045: höchstens 20 Labels, je 1–50 Codepunkte nach dem Trimmen, Zeichen nach der Einzeilerregel; Dubletten fasst der Faltschlüssel
// zusammen (NFC, Trim, invariante Großform), das erste Auftreten gewinnt. Beim 21. verschiedenen bricht die Prüfung ab (Angriffsmatrix I0101 LA6).
internal static class Labelregel
{
    public const int HoechstensLabels = 20;
    public const int HoechstensCodepunkte = 50;

    public static Labelliste? Pruefe(IEnumerable<string> roh)
    {
        var labels = new List<Aufgabenlabel>();
        var gesehen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var eingabe in roh)
        {
            var text = Einzeiler.Pruefe(eingabe);
            if (text is null)
            {
                return null;
            }

            var istZuLang = text.EnumerateRunes().Count() > HoechstensCodepunkte;
            if (istZuLang)
            {
                return null;
            }

            var faltschluessel = text.ToUpperInvariant();
            var istNeu = gesehen.Add(faltschluessel);
            if (!istNeu)
            {
                continue;
            }

            var sindEsZuViele = gesehen.Count > HoechstensLabels;
            if (sindEsZuViele)
            {
                return null;
            }

            labels.Add(new Aufgabenlabel(text, faltschluessel));
        }

        return new Labelliste(labels);
    }
}
