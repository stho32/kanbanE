using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using KanbanE.BL.Fremdtext;

namespace KanbanE.BL.Tests.Architektur;

[TestFixture]
public sealed partial class FuellzeichenImClientTests
{
    [Test, Description("R00090 K6")]
    public void Wenn_Client_und_Server_Fuellzeichen_definieren_dann_sind_die_Listen_gleich_und_nur_an_einer_Stelle_im_Client()
    {
        var wurzel = Quelltext.Finde().Wurzel.FullName;
        var wwwroot = Path.Combine(wurzel, "KanbanE.Web", "wwwroot");
        var modulpfad = Path.Combine(wwwroot, "fremdtext.js");
        Assert.That(File.Exists(modulpfad), Is.True, "Das Fremdtext-Modul muss vorhanden sein.");
        var modul = File.ReadAllText(modulpfad);

        Assert.That(PruefeModul(modul), Is.Empty);
        Assert.That(DateienMitZweiterListe(wwwroot, modulpfad, ServerFuellzeichen), Is.Empty);
    }

    [Test, Description("R00090 K6")]
    public void Wenn_Wirksame_Liste_dem_Server_entspricht_dann_ist_der_Waechter_gruen_auch_mit_Schlusskomma()
    {
        var modul = LeseModul();

        Assert.That(PruefeModul(modul), Is.Empty);
        Assert.That(PruefeModul(MitListe(modul, liste => liste + ",")), Is.Empty);
        Assert.That(PruefeModul(MitListe(modul, liste => liste + ",\n  ")), Is.Empty);
    }

    [Test, Description("R00090 K6")]
    public void Wenn_Der_Client_ein_Zeichen_mehr_hat_dann_ist_der_Waechter_rot_egal_wie_es_hineinkommt()
    {
        var modul = LeseModul();
        var deklaration = Listendeklaration().Match(modul).Value;
        (string Name, string Mutant)[] mutanten = [
            ("im Literal", MitListe(modul, liste => liste + ", \"\\u200B\"")),
            ("per add", modul.Replace(deklaration, deklaration + "\n  fuellzeichen.add(\"\\u200B\");")),
            ("per Zuweisung", modul.Replace(deklaration, deklaration + "\n  fuellzeichen[\"add\"](\"\\u200B\");")),
            ("per Verkettung", modul.Replace("])", "].concat([\"\\u200B\"]))")),
            ("Eintrag fehlt", MitListe(modul, liste => liste.Replace("\"\\u2800\"", "").TrimEnd(' ', ',')))
        ];

        foreach (var (name, mutant) in mutanten)
        {
            Assert.That(PruefeModul(mutant), Is.Not.Empty, name);
        }
    }

    [Test, Description("R00090 K6")]
    public void Wenn_Die_Liste_auskommentiert_ist_dann_ist_der_Waechter_rot_auch_bei_leerem_wirksamem_Set()
    {
        var modul = LeseModul();
        var deklaration = Listendeklaration().Match(modul).Value;
        var liste = Listendeklaration().Match(modul).Groups["liste"].Value;
        var leeresSet = deklaration.Replace(liste, "");
        string[] mutanten = [
            modul.Replace(deklaration, deklaration.Replace(liste, "/* " + liste + " */")),
            modul.Replace(deklaration, "// " + deklaration + "\n  const fuellzeichen = new Set([]);"),
            modul.Replace(deklaration, "/* " + deklaration + " */\n  " + leeresSet)
        ];

        foreach (var mutant in mutanten)
        {
            Assert.That(PruefeModul(mutant), Is.Not.Empty);
        }
    }

    private static string LeseModul()
    {
        var wurzel = Quelltext.Finde().Wurzel.FullName;
        return File.ReadAllText(Path.Combine(wurzel, "KanbanE.Web", "wwwroot", "fremdtext.js"));
    }

    private static string MitListe(string modul, Func<string, string> abwandlung)
    {
        var liste = Listendeklaration().Match(modul).Groups["liste"].Value;
        return modul.Replace(liste, abwandlung(liste));
    }

    private static readonly int[] ServerFuellzeichen = Serverfuellzeichen().ToArray();

    private static IEnumerable<string> PruefeModul(string modul)
    {
        var quelltext = EntferneKommentare(modul);
        var quelltextIstLesbar = quelltext is not null;
        if (!quelltextIstLesbar)
        {
            yield return "Das Fremdtext-Modul ist nicht lesbar (offene Zeichenkette oder offener Kommentar).";
            yield break;
        }

        var listen = Listendeklaration().Matches(quelltext!);
        if (listen.Count != 1)
        {
            yield return "Genau eine wirksame Deklaration der Füllzeichenliste.";
            yield break;
        }

        var deklaration = listen[0];
        var eintraege = SplitteListeneintraege(deklaration.Groups["liste"].Value);
        var unbrauchbareEintraege = eintraege.Where(eintrag => !Listeneintrag().IsMatch(eintrag)).ToArray();
        foreach (var eintrag in unbrauchbareEintraege)
        {
            yield return "Kein einzelnes Unicode-Escape in der Client-Liste: " + eintrag;
        }

        var client = LeseEscapes(deklaration.Groups["liste"].Value).Select(FormatiereCodepunkt).ToArray();
        var server = ServerFuellzeichen.Select(FormatiereCodepunkt).ToArray();
        foreach (var codepunkt in client.Except(server).Concat(server.Except(client)))
        {
            yield return "Client- und Server-Liste verschieden: " + codepunkt;
        }

        var uebrigerText = quelltext!.Remove(deklaration.Index, deklaration.Length);
        var fremdeZugriffe = FuellzeichenBezeichner().Matches(uebrigerText).Count - LesenderZugriff().Matches(uebrigerText).Count;
        if (fremdeZugriffe > 0)
        {
            yield return "Das Set darf nur mit has gelesen werden, nie verändert oder ersetzt.";
        }

        var zeichenAusserhalb = LeseEscapes(uebrigerText).Concat(uebrigerText.EnumerateRunes().Select(zeichen => zeichen.Value));
        if (zeichenAusserhalb.Any(ServerFuellzeichen.Contains))
        {
            yield return "Füllzeichen stehen außerhalb der Liste im Modul.";
        }
    }

    private static string[] SplitteListeneintraege(string listeninhalt)
    {
        var eintraege = listeninhalt.Split(',', StringSplitOptions.TrimEntries).ToList();
        var hatSchlusskomma = eintraege.Count > 0 && eintraege[^1] == "";
        if (hatSchlusskomma)
        {
            eintraege.RemoveAt(eintraege.Count - 1);
        }

        return eintraege.ToArray();
    }

    private static string? EntferneKommentare(string modul)
    {
        var ergebnis = new StringBuilder();
        var position = 0;
        while (position < modul.Length)
        {
            var zeichen = modul[position];
            var beginntZeichenkette = zeichen is '"' or '\'' or '`';
            var beginntZeilenkommentar = zeichen == '/' && position + 1 < modul.Length && modul[position + 1] == '/';
            var beginntBlockkommentar = zeichen == '/' && position + 1 < modul.Length && modul[position + 1] == '*';
            if (beginntZeichenkette)
            {
                var ende = FindeZeichenkettenende(modul, position);
                if (ende < 0)
                {
                    return null;
                }

                ergebnis.Append(modul, position, ende - position + 1);
                position = ende + 1;
            }
            else if (beginntZeilenkommentar)
            {
                var zeilenende = modul.IndexOf('\n', position);
                var kommentarReichtBisZumDateiende = zeilenende < 0;
                if (kommentarReichtBisZumDateiende)
                {
                    zeilenende = modul.Length;
                }

                position = zeilenende;
            }
            else if (beginntBlockkommentar)
            {
                var ende = modul.IndexOf("*/", position + 2, StringComparison.Ordinal);
                if (ende < 0)
                {
                    return null;
                }

                ergebnis.Append(' ');
                position = ende + 2;
            }
            else
            {
                ergebnis.Append(zeichen);
                position++;
            }
        }

        return ergebnis.ToString();
    }

    private static int FindeZeichenkettenende(string modul, int beginn)
    {
        var begrenzer = modul[beginn];
        for (var position = beginn + 1; position < modul.Length; position++)
        {
            if (modul[position] == '\\')
            {
                position++;
            }
            else if (modul[position] == begrenzer)
            {
                return position;
            }
        }

        return -1;
    }

    private static IEnumerable<int> LeseEscapes(string text)
    {
        foreach (Match escape in UnicodeEscape().Matches(text))
        {
            yield return int.Parse(escape.Groups["hex"].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        }
    }

    private static IEnumerable<int> Serverfuellzeichen()
    {
        for (var codepunkt = 0; codepunkt <= 0x10FFFF; codepunkt++)
        {
            var istFuellzeichen = Rune.TryCreate(codepunkt, out var zeichen) && Zeichenklasse.IstFuellzeichen(zeichen);
            if (istFuellzeichen)
            {
                yield return codepunkt;
            }
        }
    }

    private static string FormatiereCodepunkt(int codepunkt) => $"U+{codepunkt:X4}";

    private static IEnumerable<string> DateienMitZweiterListe(string wwwroot, string modulpfad, int[] server)
    {
        foreach (var datei in Directory.EnumerateFiles(wwwroot, "*.js"))
        {
            var istAnderesModul = datei != modulpfad;
            if (!istAnderesModul)
            {
                continue;
            }

            var quelltext = File.ReadAllText(datei);
            var codepunkte = LeseEscapes(quelltext).Concat(quelltext.EnumerateRunes().Select(zeichen => zeichen.Value));
            var enthaeltFuellzeichen = codepunkte.Any(server.Contains);
            if (enthaeltFuellzeichen)
            {
                yield return Path.GetFileName(datei);
            }
        }
    }

    [GeneratedRegex(@"\bconst\s+fuellzeichen\s*=\s*new Set\(\[(?<liste>[^\]]*)\]\)", RegexOptions.CultureInvariant)]
    private static partial Regex Listendeklaration();

    [GeneratedRegex(@"\bfuellzeichen\b", RegexOptions.CultureInvariant)]
    private static partial Regex FuellzeichenBezeichner();

    [GeneratedRegex(@"\bfuellzeichen\.has\(", RegexOptions.CultureInvariant)]
    private static partial Regex LesenderZugriff();

    [GeneratedRegex(@"\\u(?:\{(?<hex>[0-9a-fA-F]{1,6})\}|(?<hex>[0-9a-fA-F]{4}))", RegexOptions.CultureInvariant)]
    private static partial Regex UnicodeEscape();

    [GeneratedRegex("""^"\\u(?:\{[0-9a-fA-F]{1,6}\}|[0-9a-fA-F]{4})"$""", RegexOptions.CultureInvariant)]
    private static partial Regex Listeneintrag();
}
