using System.Text;
using KanbanE.BL.Aufgaben.Aendern;
using KanbanE.BL.Aufgaben.Aufgabenherkunft;

namespace KanbanE.BL.Aufgaben.Schnelleingabe;

// Aus einer Rohtextzerlegung und dem Nachschlag ein Bild (ADR-0104 Entscheidung 3): rein, ohne Datenbank. Form passt, Bezug besteht nicht (unbekannte Person, Klasse des Boards,
// Anwendung, unlesbares Datum) → das Zerlegungswort bleibt Text; Bezug besteht, ist aber unzulässig (stillgelegte Person, Verweis ungültig, Labelgrenze) → Fehler. Ein zweites
// `class:` oder `due:` bleibt Text, das erste lesbare gilt (PO #95 (4)).
internal static class Schnelleingabebildner
{
    public static Schnelleingabebild Bilde(Rohtextzerlegung zerlegung, Nachschlag nachschlag, DateOnly heute)
    {
        var hatKandidatenfehler = zerlegung.Kandidatenfehler.Count > 0;
        if (hatKandidatenfehler)
        {
            var alle = zerlegung.Woerter.Select(wort => new Entscheidung(wort, false)).ToList();
            return new Schnelleingabebild(Resttitel(alle), [], null, [], null, [], [], zerlegung.Kandidatenfehler);
        }

        var werte = new Sammlung();
        var entscheidungen = zerlegung.Woerter.Select(wort => new Entscheidung(wort, Deute(wort, nachschlag, heute, werte))).ToList();
        var fehler = werte.Fehler();
        var labelfehler = werte.LabelTexte.Count > 0 && Labelregel.Pruefe(werte.LabelTexte) is null;
        var labels = LabelsOderLeer(werte.LabelTexte, labelfehler, fehler);
        var text = entscheidungen.Where(entscheidung => !entscheidung.Gedeutet && entscheidung.Zerlegungswort.Art != Wortart.Text)
            .Select(entscheidung => entscheidung.Zerlegungswort.Anzeige).ToList();
        return new Schnelleingabebild(Resttitel(entscheidungen), werte.Zustaendige, werte.Klasse, labels, werte.Faellig, werte.Herkunft, text, fehler);
    }

    private static List<string> LabelsOderLeer(List<string> texte, bool hatFehler, List<Bildfehler> fehler)
    {
        if (hatFehler)
        {
            fehler.Add(new Bildfehler("labels", "labels.ungueltig"));
            return [];
        }

        var ergebnis = new List<string>();
        var geprueft = Labelregel.Pruefe(texte);
        if (geprueft is null)
        {
            return ergebnis;
        }

        foreach (var label in geprueft)
        {
            ergebnis.Add(label.Text);
        }

        return ergebnis;
    }

    // Wahr, wenn das Zerlegungswort gedeutet und damit aus dem Titel entfernt ist.
    private static bool Deute(Zerlegungswort wort, Nachschlag nachschlag, DateOnly heute, Sammlung werte) => wort.Art switch
    {
        Wortart.Person => DeutePerson(wort, nachschlag, werte),
        Wortart.Klasse => DeuteKlasse(wort, nachschlag, werte),
        Wortart.Label => werte.NimmLabel(wort.Wert),
        Wortart.Faelligkeit => DeuteFaelligkeit(wort, heute, werte),
        Wortart.Herkunft => DeuteHerkunft(wort, nachschlag, werte),
        _ => false
    };

    private static bool DeutePerson(Zerlegungswort wort, Nachschlag nachschlag, Sammlung werte)
    {
        var istBekannt = nachschlag.Personen.TryGetValue(wort.Wert, out var treffer);
        if (!istBekannt || treffer is null)
        {
            return false;
        }

        werte.NimmPerson(treffer);
        return true;
    }

    private static bool DeuteKlasse(Zerlegungswort wort, Nachschlag nachschlag, Sammlung werte)
    {
        var hatSchonEine = werte.Klasse is not null;
        var istBekannt = nachschlag.Klassen.TryGetValue(wort.Wert, out var klasse);
        if (hatSchonEine || !istBekannt || klasse is null)
        {
            return false;
        }

        werte.Klasse = klasse;
        return true;
    }

    private static bool DeuteFaelligkeit(Zerlegungswort wort, DateOnly heute, Sammlung werte)
    {
        var hatSchonEine = werte.Faellig is not null;
        var tag = Faelligkeitswort.Lies(wort.Wert, heute);
        if (hatSchonEine || tag is null)
        {
            return false;
        }

        werte.Faellig = tag;
        return true;
    }

    private static bool DeuteHerkunft(Zerlegungswort wort, Nachschlag nachschlag, Sammlung werte)
    {
        var trenner = wort.Wert.IndexOf(':', StringComparison.Ordinal);
        var anwendung = wort.Wert[..trenner];
        var verweis = wort.Wert[(trenner + 1)..];
        var istBekannt = nachschlag.Anwendungen.TryGetValue(anwendung, out var anwendungId);
        if (!istBekannt)
        {
            return false;
        }

        var hatGueltigenVerweis = Aufgabenherkunftspruefung.Laenge(verweis) is >= 1 and <= Aufgabenherkunftspruefung.HoechstensCodepunkte;
        if (!hatGueltigenVerweis)
        {
            werte.HatUngueltigeHerkunft = true;
            return true;
        }

        werte.NimmHerkunft(new ErkannteHerkunft(anwendung, anwendungId, verweis));
        return true;
    }

    // Der Titel behält die Reihenfolge der übrigen Wörter und ihren Leerraum; ein Leerraumlauf um entfernte Wörter wird ein Leerzeichen.
    private static string Resttitel(List<Entscheidung> entscheidungen)
    {
        var titel = new StringBuilder();
        var wurdeEntfernt = false;
        foreach (var entscheidung in entscheidungen)
        {
            if (entscheidung.Gedeutet)
            {
                wurdeEntfernt = true;
                continue;
            }

            var istErstes = titel.Length == 0;
            if (!istErstes)
            {
                titel.Append(TrennerVor(entscheidung.Zerlegungswort, wurdeEntfernt));
            }

            titel.Append(entscheidung.Zerlegungswort.Anzeige);
            wurdeEntfernt = false;
        }

        return titel.ToString();
    }

    private static string TrennerVor(Zerlegungswort wort, bool wurdeEntfernt)
    {
        if (wurdeEntfernt)
        {
            return " ";
        }

        return wort.Vorlauf;
    }

    private sealed record Entscheidung(Zerlegungswort Zerlegungswort, bool Gedeutet);

    private sealed class Sammlung
    {
        private readonly HashSet<string> _kuerzelDerPersonen = new(StringComparer.Ordinal);
        private readonly HashSet<string> _gesehenHerkunft = new(StringComparer.Ordinal);
        private readonly List<string> _stillgelegte = [];

        public List<Kuerzeltreffer> Zustaendige { get; } = [];

        public ErkannteKlasse? Klasse { get; set; }

        public List<string> LabelTexte { get; } = [];

        public DateOnly? Faellig { get; set; }

        public List<ErkannteHerkunft> Herkunft { get; } = [];

        public bool HatUngueltigeHerkunft { get; set; }

        public bool NimmLabel(string text)
        {
            LabelTexte.Add(text);
            return true;
        }

        public void NimmPerson(Kuerzeltreffer treffer)
        {
            var istNeu = _kuerzelDerPersonen.Add(treffer.Kuerzel);
            if (!istNeu)
            {
                return;
            }

            if (treffer.IstStillgelegt)
            {
                _stillgelegte.Add(treffer.Kuerzel);
                return;
            }

            Zustaendige.Add(treffer);
        }

        public void NimmHerkunft(ErkannteHerkunft herkunft)
        {
            var istNeu = _gesehenHerkunft.Add(herkunft.Anwendung + ":" + herkunft.Verweis);
            if (istNeu)
            {
                Herkunft.Add(herkunft);
            }
        }

        public List<Bildfehler> Fehler()
        {
            var fehler = new List<Bildfehler>();
            if (_stillgelegte.Count > 0)
            {
                fehler.Add(new Bildfehler("zustaendige", "zustaendige.stillgelegt", _stillgelegte));
            }

            if (HatUngueltigeHerkunft)
            {
                fehler.Add(new Bildfehler("herkunft", "herkunft.ungueltig"));
            }

            return fehler;
        }
    }
}
