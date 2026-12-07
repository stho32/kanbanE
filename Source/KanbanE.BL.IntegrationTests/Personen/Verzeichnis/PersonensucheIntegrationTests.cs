using System.Globalization;
using KanbanE.BL.Abfragen;
using KanbanE.BL.Personen;
using KanbanE.BL.Personen.Verzeichnis;

namespace KanbanE.BL.IntegrationTests.Personen.Verzeichnis;

[TestFixture]
public class PersonensucheIntegrationTests
{
    [Test]
    public async Task Wenn_nach_j_ma_und_grossgeschrieben_gesucht_wird_dann_kuerzel_gleich_kuerzel_anfang_dann_name()
    {
        await using var datenbank = await MitKollegenAsync();
        var suche = new Personensuche(new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge));

        var j = await SucheAsync(suche, "j");
        var jbGross = await SucheAsync(suche, "JB");
        var jbGemischt = await SucheAsync(suche, "Jb");
        var jb = await SucheAsync(suche, "jb");
        var ma = await SucheAsync(suche, "ma");
        var maGross = await SucheAsync(suche, "MA");

        Assert.That(Treffer(j.Treffer), Is.EqualTo(new[]
        {
            new Personentreffer("jb", "Jonas Bauer", Personenart.Mensch, true), new Personentreffer("jk", "Julia Kern", Personenart.Mensch, false),
            new Personentreffer("ma", "Maja Roth", Personenart.Mensch, false)
        }));
        Assert.That(j.Mehr, Is.False);
        Assert.That(Kuerzel(jbGross), Is.EqualTo(new[] { "jb" }));
        Assert.That(Kuerzel(jbGemischt), Is.EqualTo(new[] { "jb" }));
        Assert.That(Kuerzel(jb), Is.EqualTo(new[] { "jb" }));
        Assert.That(Kuerzel(ma), Is.EqualTo(new[] { "ma", "am" }), "Kürzel gleich zuerst, obwohl „Amara Hoff“ alphabetisch vorn liegt");
        Assert.That(Kuerzel(maGross), Is.EqualTo(new[] { "ma", "am" }));
    }

    [Test]
    public async Task Wenn_drei_gleichnamige_personen_gesucht_werden_dann_nennt_mitBenutzer_falsch_wahr_falsch_in_einer_abfrage()
    {
        await using var datenbank = await Personenbestand.MitSaUndMiAsync();
        await Personenbestand.LegeAnAsync(datenbank, [new Bestandsperson("ma", "Alex Beispiel", Personenbestand.Mensch),
            new Bestandsperson("mb", "Alex Beispiel", Personenbestand.Mensch, "alex.beispiel"), new Bestandsperson("mc", "Alex Beispiel", Personenbestand.Agent)]);
        var suche = new Personensuche(new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge));

        var ergebnis = await SucheAsync(suche, "Alex");

        Assert.That(Treffer(ergebnis.Treffer), Is.EqualTo(new[]
        {
            new Personentreffer("ma", "Alex Beispiel", Personenart.Mensch, false), new Personentreffer("mb", "Alex Beispiel", Personenart.Mensch, true),
            new Personentreffer("mc", "Alex Beispiel", Personenart.Agent, false)
        }));
        Assert.That(ergebnis.Treffer.Lesezaehlung, Is.EqualTo(new Lesezaehlung(1, 3)), "das Merkmal kommt aus derselben Abfrage, keine zweite");
    }

    [Test]
    public async Task Wenn_der_suchtext_mitten_im_kuerzel_oder_nur_im_anmeldenamen_steht_dann_trifft_er_nicht()
    {
        await using var datenbank = await Personenbestand.MitSaUndMiAsync();
        await Personenbestand.LegeAnAsync(datenbank, [new Bestandsperson("xntw", "Zora Zett", Personenbestand.Agent),
            new Bestandsperson("gh", "Gerda Hanse", Personenbestand.Mensch, "geheim.login"), new Bestandsperson("bot", "Agent Jona", Personenbestand.Agent)]);
        var suche = new Personensuche(new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge));

        var mitte = await SucheAsync(suche, "ntw");
        var anmeldename = await SucheAsync(suche, "geheim");
        var gerda = await SucheAsync(suche, "gerda");
        var agent = await SucheAsync(suche, "jona");

        var wortverbinder = await SucheAsync(suche, "\u2060");

        Assert.That(mitte.Treffer.Trefferanzahl, Is.Zero);
        Assert.That(wortverbinder.Treffer.Trefferanzahl, Is.Zero, "ein Zeichen ohne Kollationsgewicht ist kein „alle“");
        Assert.That(anmeldename.Treffer.Trefferanzahl, Is.Zero);
        Assert.That(Kuerzel(gerda), Is.EqualTo(new[] { "gh" }), "Positivkontrolle: Benutzer mit eigener Person ist über den Namen auffindbar");
        Assert.That(Kuerzel(agent), Is.EqualTo(new[] { "bot" }), "eine Person ohne Benutzer ist auffindbar");
    }

    [TestCase("%", "pc")]
    [TestCase("_", "ul")]
    [TestCase("[", "kl")]
    public async Task Wenn_ein_platzhalterzeichen_gesucht_wird_dann_trifft_es_woertlich(string suchtext, string kuerzel)
    {
        await using var datenbank = await Personenbestand.MitSaUndMiAsync();
        await Personenbestand.LegeAnAsync(datenbank, [new Bestandsperson("pc", "50 % Rabatt", Personenbestand.Mensch),
            new Bestandsperson("ul", "Anna_Berg", Personenbestand.Mensch), new Bestandsperson("kl", "Max [Test]", Personenbestand.Agent)]);
        var suche = new Personensuche(new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge));

        var gefunden = await SucheAsync(suche, suchtext);
        var muster = await SucheAsync(suche, new string(suchtext[0], 64));

        Assert.That(Kuerzel(gefunden), Is.EqualTo(new[] { kuerzel }));
        Assert.That(muster.Treffer.Trefferanzahl, Is.Zero, "64 Platzhalterzeichen sind kein „alle“");
    }

    [TestCase(1, 1)]
    [TestCase(10, 10)]
    [TestCase(300, 21)]
    public async Task Wenn_n_personen_passen_dann_liest_die_suche_hoechstens_21_zeilen_in_einer_abfrage(int passende, int gelesen)
    {
        await using var datenbank = await Personenbestand.MitSaUndMiAsync();
        await Personenbestand.LegeAnAsync(datenbank, Personenbestand.Nummeriert("Suchtest", "s", passende, Personenbestand.Mensch));
        var suche = new Personensuche(new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge));

        var ergebnis = await SucheAsync(suche, "Suchtest");

        Assert.That(ergebnis.Treffer.Lesezaehlung, Is.EqualTo(new Lesezaehlung(1, gelesen)));
        Assert.That(ergebnis.Treffer.Trefferanzahl, Is.EqualTo(Math.Min(passende, 20)));
        Assert.That(ergebnis.Mehr, Is.EqualTo(passende > 20));
    }

    [Test]
    [NonParallelizable]
    public async Task Wenn_die_kultur_tuerkisch_ist_dann_findet_ID_die_person_id_und_der_vergleich_bricht_nie()
    {
        await using var datenbank = await Personenbestand.MitSaUndMiAsync();
        await Personenbestand.LegeAnAsync(datenbank, [new Bestandsperson("id", "Zora Zett", Personenbestand.Agent)]);
        var suche = new Personensuche(new PersonenverzeichnisRepository(datenbank.Verbindungszeichenfolge));
        var vorher = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

            var gross = await SucheAsync(suche, "ID");
            var punktlos = await SucheAsync(suche, "ıd");

            Assert.That(Kuerzel(gross), Is.EqualTo(new[] { "id" }));
            Assert.That(punktlos.Treffer.Trefferanzahl, Is.Zero, "ein punktloses ı ist kein i");
        }
        finally
        {
            CultureInfo.CurrentCulture = vorher;
        }
    }

    private static async Task<Testhilfen.Testdatenbank> MitKollegenAsync()
    {
        var datenbank = await Personenbestand.MitSaUndMiAsync();
        await Personenbestand.LegeAnAsync(datenbank, [new Bestandsperson("jb", "Jonas Bauer", Personenbestand.Mensch, "jonas.bauer"),
            new Bestandsperson("jk", "Julia Kern", Personenbestand.Mensch), new Bestandsperson("ma", "Maja Roth", Personenbestand.Mensch),
            new Bestandsperson("am", "Amara Hoff", Personenbestand.Mensch)]);
        return datenbank;
    }

    private static async Task<Personensuchergebnis.Gesucht> SucheAsync(Personensuche suche, string suchtext)
    {
        var ergebnis = await suche.SucheAsync(Abfragewert.Aus([suchtext]), CancellationToken.None);
        Assert.That(ergebnis, Is.InstanceOf<Personensuchergebnis.Gesucht>());
        return (Personensuchergebnis.Gesucht)ergebnis;
    }

    private static List<Personentreffer> Treffer(Personensuchzeilen zeilen)
    {
        var treffer = new List<Personentreffer>();
        foreach (var zeile in zeilen)
        {
            treffer.Add(zeile);
        }

        return treffer;
    }

    private static IEnumerable<string> Kuerzel(Personensuchergebnis.Gesucht gefunden) => Treffer(gefunden.Treffer).Select(treffer => treffer.Kuerzel);
}
