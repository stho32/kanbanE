using System.Globalization;
using System.Text.RegularExpressions;
using KanbanE.BL.Klassenvorgabe;

namespace KanbanE.BL.Tests.Klassenvorgabe;

public sealed class KontrastprobeTests
{
    [TestCase("#ffffff", 4.68)]
    [TestCase("#000000", 14.09)]
    public void Extremfarben_bestehen_mit_den_Instanzthemen(string farbe, double dunkel)
    {
        var ergebnis = Kontrastprobe.Pruefe(Srgb.AusHex(farbe), Klassenthemen.Instanz);

        Assert.That(ergebnis.Besteht, Is.True);
        Assert.That(ergebnis.Dunkel, Is.EqualTo(dunkel).Within(0.03));
    }

    [Test]
    public void Grau_ohne_Mischung_faellt_in_beiden_Themen_durch()
    {
        var instanz = Klassenthemen.Instanz;
        var themen = new Klassenthemen(instanz.Hell with { Anteil = 1 }, instanz.Dunkel with { Anteil = 1 });

        var ergebnis = Kontrastprobe.Pruefe(Srgb.AusHex("#808080"), themen);

        Assert.That(ergebnis.Besteht, Is.False);
        Assert.That(ergebnis.Hell, Is.EqualTo(4.16).Within(0.02));
        Assert.That(ergebnis.Dunkel, Is.EqualTo(3.12).Within(0.02));
    }

    [TestCase(4.49, false)]
    [TestCase(4.499, false)]
    [TestCase(4.500001, true)]
    public void Grenze_gilt_ungerundet_in_jedem_Thema(double verhaeltnis, bool besteht)
    {
        var schwarz = new Srgb(0, 0, 0);
        var weiss = new Srgb(1, 1, 1);
        var kanal = 1.055 * Math.Pow((verhaeltnis - 1) / 20, 1 / 2.4) - 0.055;
        var grau = new Srgb(kanal, kanal, kanal);
        var knapp = new Klassenthema(grau, schwarz, 0);
        var sicher = new Klassenthema(weiss, schwarz, 0);

        Assert.That(Kontrastprobe.Pruefe(schwarz, new(knapp, sicher)).Besteht, Is.EqualTo(besteht));
        Assert.That(Kontrastprobe.Pruefe(schwarz, new(sicher, knapp)).Besteht, Is.EqualTo(besteht));
    }

    [Test]
    public void Exakt_450_besteht_knapp_darunter_nicht()
    {
        Assert.That(new Kontrastergebnis(4.50, 4.50).Besteht, Is.True);
        Assert.That(new Kontrastergebnis(4.4996, 4.50).Besteht, Is.False);
        Assert.That(new Kontrastergebnis(4.50, 4.4996).Besteht, Is.False);
    }

    [Test]
    public void Themenwerte_und_Palettenflaechen_stimmen_mit_den_Css_Tokens()
    {
        var css = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "kd-tokens.css"));
        var themen = Regex.Matches(css, @"[^{}]+\{([^{}]*--kd-klasse-anteil:[^{}]*)\}");

        Assert.That(themen, Has.Count.EqualTo(3));
        PruefeThema(themen[0].Groups[1].Value, Klassenthemen.Instanz.Hell);
        PruefeThema(themen[1].Groups[1].Value, Klassenthemen.Instanz.Dunkel);
        PruefeThema(themen[2].Groups[1].Value, Klassenthemen.Instanz.Dunkel);
    }

    private static void PruefeThema(string css, Klassenthema thema)
    {
        PruefeKanaele(thema.Flaeche, LiesFarbe(css, "surface"));
        PruefeKanaele(thema.Text, LiesFarbe(css, "text"));
        var anteil = Regex.Match(css, @"--kd-klasse-anteil:(\d+)%");
        Assert.That(thema.Anteil, Is.EqualTo(Zahl(anteil.Groups[1].Value) / 100));

        var palette = Regex.Matches(css, @"--kd-(c-[a-z]+):");
        Assert.That(palette, Has.Count.EqualTo(16));
        foreach (Match token in palette)
        {
            var farbe = LiesFarbe(css, token.Groups[1].Value);
            var palettenthema = new Klassenthema(farbe, thema.Text, 0);
            Assert.That(Kontrastprobe.Pruefe(farbe, new(palettenthema, palettenthema)).Besteht,
                Is.True, token.Value);
        }
    }

    private static void PruefeKanaele(Srgb server, Srgb css)
    {
        Assert.That(server.Rot, Is.EqualTo(css.Rot).Within(1.0 / 255));
        Assert.That(server.Gruen, Is.EqualTo(css.Gruen).Within(1.0 / 255));
        Assert.That(server.Blau, Is.EqualTo(css.Blau).Within(1.0 / 255));
    }

    private static Srgb LiesFarbe(string css, string token)
    {
        var treffer = Regex.Match(css, $@"--kd-{token}:oklch\(([\d.]+) ([\d.]+) ([\d.]+)\)");
        Assert.That(treffer.Success, Is.True, token);
        var helligkeit = Zahl(treffer.Groups[1].Value);
        var chroma = Zahl(treffer.Groups[2].Value);
        var winkel = Zahl(treffer.Groups[3].Value) * Math.PI / 180;
        var a = chroma * Math.Cos(winkel);
        var b = chroma * Math.Sin(winkel);
        var l = Math.Pow(helligkeit + 0.3963377774 * a + 0.2158037573 * b, 3);
        var m = Math.Pow(helligkeit - 0.1055613458 * a - 0.0638541728 * b, 3);
        var s = Math.Pow(helligkeit - 0.0894841775 * a - 1.2914855480 * b, 3);
        return new(
            Kodiere(4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s),
            Kodiere(-1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s),
            Kodiere(-0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s));
    }

    private static double Kodiere(double linear)
    {
        var istLinear = linear <= 0.0031308;
        if (istLinear)
        {
            return Math.Clamp(12.92 * linear, 0, 1);
        }

        return Math.Clamp(1.055 * Math.Pow(linear, 1 / 2.4) - 0.055, 0, 1);
    }

    private static double Zahl(string text) => double.Parse(text, CultureInfo.InvariantCulture);
}
