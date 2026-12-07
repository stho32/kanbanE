using System.Globalization;
using KanbanE.BL.Abfragen;
using KanbanE.BL.Personen;
using KanbanE.BL.Personen.Verzeichnis;
using KanbanE.BL.Personen.Zustand;

namespace KanbanE.BL.Tests.Personen.Verzeichnis;

[TestFixture]
public sealed class PersonensucheTests
{
    [TestCase(19, 19, false)]
    [TestCase(20, 20, false)]
    [TestCase(21, 20, true)]
    [TestCase(25, 20, true)]
    public async Task Wenn_n_personen_passen_dann_hoechstens_20_treffer_und_mehr_ab_dem_21(int passende, int erwarteteTreffer, bool erwartetMehr)
    {
        var verzeichnis = new ZaehlendesPersonenverzeichnis(Passende(passende));
        var suche = new Personensuche(verzeichnis);

        var ergebnis = await suche.SucheAsync(Wert("Suchtest"), CancellationToken.None);

        var gefunden = ergebnis as Personensuchergebnis.Gesucht;
        Assert.That(gefunden, Is.Not.Null);
        Assert.That((gefunden!.Treffer.Trefferanzahl, gefunden.Mehr), Is.EqualTo((erwarteteTreffer, erwartetMehr)));
        Assert.That(verzeichnis.LetzteSuchfrage, Is.EqualTo(("Suchtest", 21)), "die Abfrage liest höchstens 21 Zeilen");
    }

    [TestCase(" J ", "J")]
    [TestCase("jb", "jb")]
    [TestCase("a\u0085", "a")]
    public async Task Wenn_der_suchtext_1_bis_64_einheiten_hat_dann_wird_er_getrimmt_gesucht(string roh, string erwartet)
    {
        var verzeichnis = new ZaehlendesPersonenverzeichnis();

        await new Personensuche(verzeichnis).SucheAsync(Wert(roh), CancellationToken.None);

        Assert.That(verzeichnis.LetzteSuchfrage?.Suchtext, Is.EqualTo(erwartet));
    }

    [Test]
    public async Task Wenn_der_suchtext_genau_64_einheiten_hat_dann_wird_gesucht()
    {
        var verzeichnis = new ZaehlendesPersonenverzeichnis();
        var vierundsechzig = new string('a', 64);

        var ergebnis = await new Personensuche(verzeichnis).SucheAsync(Wert(vierundsechzig), CancellationToken.None);

        Assert.That(ergebnis, Is.InstanceOf<Personensuchergebnis.Gesucht>());
        Assert.That(verzeichnis.Lesezugriffe, Is.EqualTo(1));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("\t")]
    [TestCase("\u00a0")]
    [TestCase("\u3000")]
    [TestCase("a\u0000")]
    [TestCase("a\u0085b")]
    public async Task Wenn_der_suchtext_fehlt_leer_leerraum_oder_steuerzeichen_ist_dann_abgewiesen_ohne_lesen(string? roh)
    {
        var verzeichnis = new ZaehlendesPersonenverzeichnis();

        var ergebnis = await new Personensuche(verzeichnis).SucheAsync(Wert(roh), CancellationToken.None);

        Assert.That(ergebnis, Is.InstanceOf<Personensuchergebnis.Abgewiesen>());
        Assert.That(verzeichnis.Lesezugriffe, Is.Zero);
    }

    [Test]
    public async Task Wenn_der_suchtext_65_einheiten_hat_oder_mehrfach_kommt_dann_abgewiesen_ohne_lesen()
    {
        var verzeichnis = new ZaehlendesPersonenverzeichnis();
        var suche = new Personensuche(verzeichnis);

        var zuLang = await suche.SucheAsync(Wert(new string('a', 65)), CancellationToken.None);
        var mehrfach = await suche.SucheAsync(Abfragewert.Aus(["j", "k"]), CancellationToken.None);
        var mehrfachLeer = await suche.SucheAsync(Abfragewert.Aus(["j", ""]), CancellationToken.None);

        Assert.That(new[] { zuLang, mehrfach, mehrfachLeer }, Is.All.InstanceOf<Personensuchergebnis.Abgewiesen>());
        Assert.That(verzeichnis.Lesezugriffe, Is.Zero);
    }

    [Test]
    [NonParallelizable]
    public async Task Wenn_die_kultur_tuerkisch_ist_dann_wird_der_suchtext_trotzdem_unveraendert_weitergegeben()
    {
        var vorher = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
            var verzeichnis = new ZaehlendesPersonenverzeichnis();

            await new Personensuche(verzeichnis).SucheAsync(Wert("ID"), CancellationToken.None);

            Assert.That(verzeichnis.LetzteSuchfrage?.Suchtext, Is.EqualTo("ID"));
        }
        finally
        {
            CultureInfo.CurrentCulture = vorher;
        }
    }

    private static Personenzeile[] Passende(int anzahl) =>
        Enumerable.Range(1, anzahl).Select(nummer => new Personenzeile($"s{nummer}", $"Suchtest {nummer:00}", Personenart.Mensch, false, Personenzustand.Aktiv)).ToArray();

    private static Abfragewert Wert(string? text)
    {
        if (text is null)
        {
            return Abfragewert.Aus([]);
        }

        return Abfragewert.Aus([text]);
    }
}
