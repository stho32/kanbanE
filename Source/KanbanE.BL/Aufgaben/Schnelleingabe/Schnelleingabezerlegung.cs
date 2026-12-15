using System.Buffers;
using System.Text;
using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Fremdtext;
using KanbanE.BL.Klassenvorgabe;

namespace KanbanE.BL.Aufgaben.Schnelleingabe;

// Die eine Rohtextzerlegung des Rohtexts (ADR-0104 Entscheidung 2), rein und ohne Infrastruktur: ein linearer Scanner über die Wörter, nie ein Regex mit Rückverfolgung über
// den Text. Sie kennt nur die Form; ob eine Person, Klasse oder Anwendung besteht, fragt erst die Auflösung. Die Schlüsselwörter `class:`, `label:`, `due:` stehen nur hier
// (Architekturprüfung). Der Rohtext ist schon durch die Einzeilerregel gegangen (NFC, getrimmt); das ist Sache von `Schnelleingaberohtext`.
internal static class Schnelleingabezerlegung
{
    public const int HoechstensJeArt = 20;
    private const string KlasseWort = "class:";
    private const string LabelWort = "label:";
    private const string FaelligWort = "due:";

    public static Rohtextzerlegung Zerlege(string rohtext)
    {
        var woerter = new List<Zerlegungswort>();
        var position = 0;
        while (position < rohtext.Length)
        {
            var vorlaufEnde = UeberspringeLeerraum(rohtext, position);
            var vorlauf = rohtext[position..vorlaufEnde];
            var wortAnfang = vorlaufEnde;
            if (wortAnfang >= rohtext.Length)
            {
                break;
            }

            var wort = LiesWort(rohtext, wortAnfang, vorlauf, out var wortEnde);
            woerter.Add(wort);
            position = wortEnde;
        }

        return new Rohtextzerlegung(woerter, PruefeKandidaten(woerter));
    }

    private static List<Bildfehler> PruefeKandidaten(List<Zerlegungswort> woerter)
    {
        var fehler = new List<Bildfehler>();
        var personen = woerter.Where(wort => wort.Art == Wortart.Person).Select(wort => wort.Wert).Distinct(StringComparer.Ordinal).Count();
        if (personen > HoechstensJeArt)
        {
            fehler.Add(new Bildfehler("zustaendige", "zustaendige.ungueltig"));
        }

        var herkuenfte = woerter.Where(wort => wort.Art == Wortart.Herkunft).Select(wort => wort.Wert).Distinct(StringComparer.Ordinal).Count();
        if (herkuenfte > HoechstensJeArt)
        {
            fehler.Add(new Bildfehler("herkunft", "herkunft.zu-viele"));
        }

        return fehler;
    }

    private static int UeberspringeLeerraum(string text, int ab)
    {
        var stelle = ab;
        while (stelle < text.Length)
        {
            Rune.DecodeFromUtf16(text.AsSpan(stelle), out var zeichen, out var breite);
            if (!Rune.IsWhiteSpace(zeichen))
            {
                return stelle;
            }

            stelle += breite;
        }

        return stelle;
    }

    private static int FindeWortEnde(string text, int ab)
    {
        var stelle = ab;
        while (stelle < text.Length)
        {
            Rune.DecodeFromUtf16(text.AsSpan(stelle), out var zeichen, out var breite);
            if (Rune.IsWhiteSpace(zeichen))
            {
                return stelle;
            }

            stelle += breite;
        }

        return stelle;
    }

    private static Zerlegungswort LiesWort(string text, int anfang, string vorlauf, out int ende)
    {
        var mitAnfuehrung = LiesLabelInAnfuehrung(text, anfang, vorlauf, out ende);
        if (mitAnfuehrung is not null)
        {
            return mitAnfuehrung;
        }

        ende = FindeWortEnde(text, anfang);
        var wort = text[anfang..ende];
        return Klassifiziere(wort, vorlauf);
    }

    // `label:"zwei Worte"`: das schließende Anführungszeichen muss am Ende des Textes oder vor Leerraum stehen, sonst ist es ein gewöhnliches Zerlegungswort.
    private static Zerlegungswort? LiesLabelInAnfuehrung(string text, int anfang, string vorlauf, out int ende)
    {
        ende = anfang;
        var beginntMitLabelUndAnfuehrung = BeginntMit(text.AsSpan(anfang), LabelWort) && text.Length > anfang + LabelWort.Length && text[anfang + LabelWort.Length] == '"';
        if (!beginntMitLabelUndAnfuehrung)
        {
            return null;
        }

        var inhaltAnfang = anfang + LabelWort.Length + 1;
        var schluss = text.IndexOf('"', inhaltAnfang);
        var hatSchluss = schluss >= 0;
        var endetAmWortEnde = hatSchluss && (schluss + 1 == text.Length || IstLeerraumAn(text, schluss + 1));
        if (!endetAmWortEnde)
        {
            return null;
        }

        ende = schluss + 1;
        var inhalt = text[inhaltAnfang..schluss];
        var anzeige = text[anfang..ende];
        var istLeer = inhalt.Trim().Length == 0;
        if (istLeer)
        {
            return new Zerlegungswort(Wortart.Unlesbar, string.Empty, anzeige, vorlauf);
        }

        return new Zerlegungswort(Wortart.Label, inhalt, anzeige, vorlauf);
    }

    private static bool IstLeerraumAn(string text, int stelle)
    {
        Rune.DecodeFromUtf16(text.AsSpan(stelle), out var zeichen, out _);
        return Rune.IsWhiteSpace(zeichen);
    }

    private static Zerlegungswort Klassifiziere(string wort, string vorlauf)
    {
        var rueckstriche = ZaehleFuehrendeRueckstriche(wort);
        var hatRest = rueckstriche > 0 && rueckstriche < wort.Length;
        if (hatRest)
        {
            var rest = wort[rueckstriche..];
            var istEscape = IstTokenform(KlassifiziereOhneEscape(rest, vorlauf).Art);
            if (istEscape)
            {
                return new Zerlegungswort(Wortart.Text, wort[1..], wort[1..], vorlauf);
            }
        }

        return KlassifiziereOhneEscape(wort, vorlauf);
    }

    private static bool IstTokenform(Wortart art) => art is not Wortart.Text and not Wortart.Unlesbar;

    private static int ZaehleFuehrendeRueckstriche(string wort)
    {
        var anzahl = 0;
        while (anzahl < wort.Length && wort[anzahl] == '\\')
        {
            anzahl++;
        }

        return anzahl;
    }

    private static Zerlegungswort KlassifiziereOhneEscape(string wort, string vorlauf)
    {
        var istPerson = wort.Length >= 2 && wort[0] == '@';
        if (istPerson)
        {
            return Person(wort, vorlauf);
        }

        if (BeginntMit(wort, KlasseWort))
        {
            return Klasse(wort, vorlauf);
        }

        if (BeginntMit(wort, LabelWort))
        {
            return Label(wort, vorlauf);
        }

        if (BeginntMit(wort, FaelligWort))
        {
            return Faelligkeit(wort, vorlauf);
        }

        return Herkunft(wort, vorlauf);
    }

    private static Zerlegungswort Person(string wort, string vorlauf)
    {
        var kuerzel = wort[1..];
        var hatFormDesKuerzels = Anwendungskuerzel.Pruefe(kuerzel) is null;
        if (!hatFormDesKuerzels)
        {
            return new Zerlegungswort(Wortart.Unlesbar, kuerzel, wort, vorlauf);
        }

        return new Zerlegungswort(Wortart.Person, kuerzel, wort, vorlauf);
    }

    private static Zerlegungswort Klasse(string wort, string vorlauf)
    {
        var schluessel = wort[KlasseWort.Length..];
        var hatFormDesSchluessels = Klassenschluessel.Pruefe(schluessel) is null;
        if (!hatFormDesSchluessels)
        {
            return new Zerlegungswort(Wortart.Unlesbar, schluessel, wort, vorlauf);
        }

        return new Zerlegungswort(Wortart.Klasse, schluessel, wort, vorlauf);
    }

    private static Zerlegungswort Label(string wort, string vorlauf)
    {
        var text = wort[LabelWort.Length..];
        var hatBrauchbarenText = text.Length > 0 && !text.Contains('"', StringComparison.Ordinal) && !text.Contains(',', StringComparison.Ordinal);
        if (!hatBrauchbarenText)
        {
            return new Zerlegungswort(Wortart.Unlesbar, text, wort, vorlauf);
        }

        return new Zerlegungswort(Wortart.Label, text, wort, vorlauf);
    }

    private static Zerlegungswort Faelligkeit(string wort, string vorlauf)
    {
        var text = wort[FaelligWort.Length..];
        if (text.Length == 0)
        {
            return new Zerlegungswort(Wortart.Unlesbar, text, wort, vorlauf);
        }

        return new Zerlegungswort(Wortart.Faelligkeit, text, wort, vorlauf);
    }

    // `<kürzel>:<verweis>`: das Kürzel nach der Regel des Registers (klein, binär), der Verweis nicht leer; ob die Anwendung besteht und der Verweis gilt, entscheidet die Auflösung.
    private static Zerlegungswort Herkunft(string wort, string vorlauf)
    {
        var trenner = wort.IndexOf(':', StringComparison.Ordinal);
        var hatTrenner = trenner > 0 && trenner < wort.Length - 1;
        if (!hatTrenner)
        {
            return new Zerlegungswort(Wortart.Text, wort, wort, vorlauf);
        }

        var hatFormDesKuerzels = Anwendungskuerzel.Pruefe(wort[..trenner]) is null;
        if (!hatFormDesKuerzels)
        {
            return new Zerlegungswort(Wortart.Text, wort, wort, vorlauf);
        }

        return new Zerlegungswort(Wortart.Herkunft, wort, wort, vorlauf);
    }

    // Schlüsselwörter ohne Unterscheidung von Groß- und Kleinschreibung, aber nur in ASCII: nie `ToUpperInvariant` oder eine Faltung, die `ſ` zu `S` oder das Kelvinzeichen zu `k` macht.
    private static bool BeginntMit(ReadOnlySpan<char> text, string schluesselwort)
    {
        if (text.Length < schluesselwort.Length)
        {
            return false;
        }

        for (var stelle = 0; stelle < schluesselwort.Length; stelle++)
        {
            var zeichen = text[stelle];
            var istAscii = zeichen < 128;
            if (!istAscii || char.ToLowerInvariant(zeichen) != schluesselwort[stelle])
            {
                return false;
            }
        }

        return true;
    }
}
