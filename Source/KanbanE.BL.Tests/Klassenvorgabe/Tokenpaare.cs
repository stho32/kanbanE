using System.Globalization;
using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Klassenvorgabe;

// Kontrastnachweis der Farbwerte ohne Browser (R00099, ADR-0060 Entscheidung 7): liest die Blöcke von kd-tokens.css,
// löst var() und oklch() auf und prüft die Paarliste als Daten. Die Datei ist die einzige Quelle der Gestaltungswerte.
internal sealed record Tokenbefund(string Thema, string Vordergrund, string Grund, double Wert, double Soll);

internal sealed record Tokenpaar(string Vordergrund, string Grund, double Soll);

internal static partial class Tokenpaare
{
    public const double Textschwelle = 4.5;
    public const double Zeichenschwelle = 3.0;

    private static readonly string[] Grundflaechen = ["bg", "surface", "sunken"];
    private static readonly string[] Syntaxrollen = ["keyword", "string", "comment", "number", "function", "type", "macro"];

    public static IReadOnlyList<Tokenpaar> Paarliste()
    {
        var paare = new List<Tokenpaar>();
        foreach (var vordergrund in new[] { "text", "muted" })
        {
            paare.AddRange(Grundflaechen.Select(grund => new Tokenpaar(vordergrund, grund, Textschwelle)));
        }

        paare.AddRange(new[] { "head-text", "head-muted", "head-link" }.Select(f => new Tokenpaar(f, "head", Textschwelle)));
        paare.AddRange(
        [
            new("accent-ink", "accent-weak", Textschwelle), new("on-accent", "accent", Textschwelle), new("modus-text", "modus", Textschwelle),
            new("on-mensch", "mensch", Textschwelle), new("on-agent", "agent", Textschwelle), new("on-still", "still", Textschwelle),
            new("agent-ink", "agent-weak", Textschwelle),
            new("status-ok-ink", "status-ok-bg", Textschwelle), new("status-warn-ink", "status-warn-bg", Textschwelle),
            new("status-error-ink", "status-error-bg", Textschwelle), new("status-neutral-ink", "status-neutral-bg", Textschwelle),
            new("fehler-text", "fehler-flaeche", Textschwelle), new("link-hover", "surface", Textschwelle), new("warn", "surface", Textschwelle)
        ]);
        paare.AddRange(Syntaxrollen.Select(rolle => new Tokenpaar("tk-" + rolle, "surface", Textschwelle)));
        paare.AddRange(Grundflaechen.Select(grund => new Tokenpaar("feld-rand", grund, Zeichenschwelle)));
        paare.AddRange(new[] { "wl-1", "wl-2", "wl-3" }.Select(f => new Tokenpaar(f, "surface", Zeichenschwelle)));
        return paare;
    }

    public static IReadOnlyList<Tokenbefund> Pruefe(string css)
    {
        var bloecke = LiesBloecke(css);
        var hell = bloecke.Hell;
        var dunkel = hell.Concat(bloecke.DunkelAttribut).ToLookup(zeile => zeile.Key).ToDictionary(g => g.Key, g => g.Last().Value);
        var befunde = new List<Tokenbefund>();
        foreach (var (name, werte) in new[] { ("hell", hell), ("dunkel", dunkel) })
        {
            foreach (var paar in Paarliste())
            {
                var verhaeltnis = Kontrast(Loese(paar.Vordergrund, werte), Loese(paar.Grund, werte));
                if (verhaeltnis < paar.Soll)
                {
                    befunde.Add(new Tokenbefund(name, paar.Vordergrund, paar.Grund, verhaeltnis, paar.Soll));
                }
            }
        }

        return befunde;
    }

    // Beide dunklen Blöcke (Medienabfrage und Attribut) müssen dieselben Deklarationen tragen; Rückgabe: die Namen mit Unterschied.
    public static IReadOnlyList<string> DriftZwischenDenDunklenBloecken(string css)
    {
        var bloecke = LiesBloecke(css);
        var namen = bloecke.DunkelMedien.Keys.Union(bloecke.DunkelAttribut.Keys).Order(StringComparer.Ordinal);
        return namen.Where(name => !bloecke.DunkelMedien.TryGetValue(name, out var a) | !bloecke.DunkelAttribut.TryGetValue(name, out var b) || a != b).ToList();
    }

    // Wie oft eine Regel außerhalb des Token-Sheets einen Text in der Rolle `--kd-faint` färbt: der Rand- und Linienton ist keine Textrolle.
    public static int ZaehleTextfarbeFaint(string css) => TextfarbeFaint().Matches(css).Count;

    private static Dictionary<string, string> LiesDeklarationen(string block)
    {
        var werte = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (Match treffer in Deklaration().Matches(block))
        {
            werte[treffer.Groups["name"].Value] = treffer.Groups["wert"].Value.Trim();
        }

        return werte;
    }

    private static (Dictionary<string, string> Hell, Dictionary<string, string> DunkelMedien, Dictionary<string, string> DunkelAttribut) LiesBloecke(string css)
    {
        var ohneKommentar = Kommentar().Replace(css, "");
        Dictionary<string, string>? hell = null, medien = null, attribut = null;
        foreach (Match treffer in Block().Matches(ohneKommentar))
        {
            var auswahl = treffer.Groups["auswahl"].Value.Trim();
            var deklarationen = LiesDeklarationen(treffer.Groups["inhalt"].Value);
            if (auswahl.StartsWith(":root,", StringComparison.Ordinal))
            {
                hell = deklarationen;
            }
            else if (auswahl.EndsWith(":root:not([data-theme=\"light\"])", StringComparison.Ordinal))
            {
                medien = deklarationen;
            }
            else if (auswahl.StartsWith(":root[data-theme=\"dark\"]", StringComparison.Ordinal))
            {
                attribut = deklarationen;
            }
        }

        Assert.That(hell, Is.Not.Null, "Block :root fehlt");
        Assert.That(medien, Is.Not.Null, "Block der Medienabfrage fehlt");
        Assert.That(attribut, Is.Not.Null, "Block :root[data-theme=dark] fehlt");
        return (hell!, medien!, attribut!);
    }

    private static (double R, double G, double B) Loese(string name, Dictionary<string, string> werte)
    {
        Assert.That(werte.TryGetValue(name, out var wert), Is.True, "Token --kd-" + name + " fehlt");
        var verweis = Verweis().Match(wert!);
        if (verweis.Success)
        {
            return Loese(verweis.Groups[1].Value, werte);
        }

        var farbe = Oklch().Match(wert!);
        Assert.That(farbe.Success, Is.True, "--kd-" + name + " ist weder var() noch oklch(): " + wert);
        return OklchNachLinear(Zahl(farbe.Groups[1].Value), Zahl(farbe.Groups[2].Value), Zahl(farbe.Groups[3].Value));
    }

    private static (double R, double G, double B) OklchNachLinear(double helligkeit, double chroma, double winkelInGrad)
    {
        var winkel = winkelInGrad * Math.PI / 180;
        var a = chroma * Math.Cos(winkel);
        var b = chroma * Math.Sin(winkel);
        var l = Math.Pow(helligkeit + 0.3963377774 * a + 0.2158037573 * b, 3);
        var m = Math.Pow(helligkeit - 0.1055613458 * a - 0.0638541728 * b, 3);
        var s = Math.Pow(helligkeit - 0.0894841775 * a - 1.2914855480 * b, 3);
        return (
            Math.Clamp(4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s, 0, 1),
            Math.Clamp(-1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s, 0, 1),
            Math.Clamp(-0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s, 0, 1));
    }

    private static double Kontrast((double R, double G, double B) a, (double R, double G, double B) b)
    {
        var la = Luminanz(a);
        var lb = Luminanz(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    private static double Luminanz((double R, double G, double B) linear) => 0.2126 * linear.R + 0.7152 * linear.G + 0.0722 * linear.B;

    private static double Zahl(string text) => double.Parse(text, CultureInfo.InvariantCulture);

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex Kommentar();

    [GeneratedRegex(@"(?<auswahl>[^{}]+)\{(?<inhalt>[^{}]*--kd-[^{}]*)\}")]
    private static partial Regex Block();

    [GeneratedRegex(@"--kd-(?<name>[a-z0-9-]+):(?<wert>[^;]+);?")]
    private static partial Regex Deklaration();

    [GeneratedRegex(@"^var\(--kd-([a-z0-9-]+)\)$")]
    private static partial Regex Verweis();

    [GeneratedRegex(@"^oklch\(([\d.]+) ([\d.]+) ([\d.]+)\)$")]
    private static partial Regex Oklch();

    [GeneratedRegex(@"(?<![-\w])color:\s*var\(--kd-faint\)")]
    private static partial Regex TextfarbeFaint();
}
