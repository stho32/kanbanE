using System.Text.RegularExpressions;

namespace KanbanE.BL.Tests.Vorlieben;

// F0038 B0970/B0971 (R00099; Angriffsmatrix I0163 I18, I19, J2, J3): was die Quelltexte der Oberfläche nie enthalten dürfen und wie index.html das Startskript lädt.
public sealed partial class OberflaecheQuelltextTests
{
    private static string Quelle(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "wwwroot-quelle", name));

    private static string OhneKommentare(string js) => Zeilenkommentar().Replace(Blockkommentar().Replace(js, ""), "");

    [TestCase("thema-start.js"), TestCase("vorlieben.js"), TestCase("anzeige.js")]
    public void Die_Skripte_schreiben_nie_Markup_Code_oder_Stil_und_laden_nichts_nach(string datei)
    {
        var code = OhneKommentare(Quelle(datei));

        Assert.That(Verbotenes().Matches(code).Select(treffer => treffer.Value), Is.Empty, datei);
    }

    [Test]
    public void Das_Startskript_ruft_kein_fetch_und_setzt_data_theme_nur_aus_einer_Konstanten_am_Wurzelelement()
    {
        var code = OhneKommentare(Quelle("thema-start.js"));

        Assert.That(code, Does.Not.Contain("fetch"));
        Assert.That(Regex.Matches(code, @"setAttribute\(\s*""data-theme"",\s*attribut\s*\)").Count, Is.EqualTo(1));
        Assert.That(Regex.Matches(code, @"data-theme").Count, Is.EqualTo(2), "setzen und entfernen, sonst nichts");
        Assert.That(code, Does.Contain("document.documentElement.setAttribute"));
        Assert.That(code, Does.Not.Contain("querySelector"), "nie an einer Vorschau");
        foreach (var datei in new[] { "vorlieben.js", "anzeige.js" })
        {
            Assert.That(OhneKommentare(Quelle(datei)), Does.Not.Contain("data-theme").And.Not.Contain("dataset.theme"), datei + ": nur thema-start.js schreibt das Attribut");
        }
    }

    [Test]
    public void Die_Zuordnung_der_Woerter_ist_ein_switch_kein_Objektliteral_mit_vererbten_Schluesseln()
    {
        var code = OhneKommentare(Quelle("thema-start.js"));

        Assert.That(code, Does.Contain("switch (wort)"));
        Assert.That(Regex.IsMatch(code, @"\{\s*hell\s*:\s*""light"""), Is.False);
        Assert.That(Regex.IsMatch(code, @"\{\s*dunkel\s*:\s*""dark"""), Is.False);
    }

    [Test]
    public void Das_Startskript_pruft_die_Laenge_vor_JSON_parse()
    {
        var code = OhneKommentare(Quelle("thema-start.js"));

        Assert.That(code.IndexOf("roh.length > HOECHSTLAENGE", StringComparison.Ordinal), Is.GreaterThan(0));
        Assert.That(code.IndexOf("roh.length > HOECHSTLAENGE", StringComparison.Ordinal), Is.LessThan(code.IndexOf("JSON.parse", StringComparison.Ordinal)));
    }

    [Test]
    public void Positivkontrolle_der_Suche_sie_findet_ein_eingefuegtes_innerHTML_und_ein_eval()
    {
        Assert.That(Verbotenes().Matches("x.innerHTML = y; eval(z); setTimeout(\"a()\", 1); new Function(\"\")").Count, Is.EqualTo(4));
    }

    [Test]
    public void Das_erste_Skript_im_head_ist_thema_start_ohne_defer_async_oder_Modul_und_vor_jedem_Stil()
    {
        var html = Quelle("index.html");
        var kopf = html[..html.IndexOf("</head>", StringComparison.Ordinal)];

        var skripte = Regex.Matches(kopf, @"<script\b[^>]*>").Select(treffer => treffer.Value).ToList();

        Assert.That(skripte, Has.Count.EqualTo(1), "im head steht genau ein Skript");
        Assert.That(skripte[0], Is.EqualTo("<script src=\"/thema-start.js\">"), "J3: ohne defer, async, type=module, nomodule");
        Assert.That(kopf.IndexOf("<script", StringComparison.Ordinal), Is.LessThan(kopf.IndexOf("<link rel=\"stylesheet\"", StringComparison.Ordinal)));
    }

    [Test]
    public void Positivkontrolle_der_Kopfsuche_defer_wird_erkannt()
    {
        Assert.That(Regex.IsMatch("<script src=\"/thema-start.js\" defer>", "^<script src=\"/thema-start\\.js\">$"), Is.False);
    }

    [Test]
    public void Die_Seite_hat_kein_Inline_Skript_kein_on_Attribut_kein_javascript_und_keine_eigene_Richtlinie()
    {
        var html = Quelle("index.html");

        foreach (Match skript in Regex.Matches(html, @"<script\b(?<attribute>[^>]*)>(?<inhalt>.*?)</script>", RegexOptions.Singleline))
        {
            Assert.That(skript.Groups["attribute"].Value, Does.Contain("src="), skript.Value);
            Assert.That(skript.Groups["inhalt"].Value.Trim(), Is.Empty, skript.Value);
        }

        Assert.That(Regex.IsMatch(html, @"\son[a-z]+\s*=", RegexOptions.IgnoreCase), Is.False, "kein on…=-Attribut");
        Assert.That(html, Does.Not.Contain("javascript:").And.Not.Contain("http-equiv=\"Content-Security-Policy\"").And.Not.Contain("type=\"module\""));
    }

    [Test]
    public void Die_Seite_nennt_das_color_scheme_fest_light_dark()
    {
        var html = Quelle("index.html");

        Assert.That(Regex.Matches(html, "<meta name=\"color-scheme\"[^>]*>").Select(treffer => treffer.Value), Is.EqualTo(new[] { "<meta name=\"color-scheme\" content=\"light dark\">" }));
    }

    [GeneratedRegex(@"/\*.*?\*/", RegexOptions.Singleline)]
    private static partial Regex Blockkommentar();

    [GeneratedRegex(@"(?<![:""'])//[^\n]*")]
    private static partial Regex Zeilenkommentar();

    [GeneratedRegex(@"\.innerHTML|\.outerHTML|insertAdjacentHTML|document\.write|\beval\s*\(|new Function|setTimeout\(\s*[""']|setInterval\(\s*[""']|setAttribute\(\s*[""']style|\.style\.cssText|\blocation\s*=|\bimport\s*\(")]
    private static partial Regex Verbotenes();
}
