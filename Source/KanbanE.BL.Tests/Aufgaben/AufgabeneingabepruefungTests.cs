using KanbanE.BL.Aufgaben;

namespace KanbanE.BL.Tests.Aufgaben;

[TestFixture]
public sealed class AufgabeneingabepruefungTests
{
    [TestCase("Login reparieren", "Login reparieren")]
    [TestCase("  Login reparieren  ", "Login reparieren")]
    [TestCase("\tLogin reparieren\u00a0", "Login reparieren")]
    [TestCase("a", "a")]
    public void Wenn_der_Titel_nach_dem_Trimmen_1_bis_200_Zeichen_hat_dann_ist_er_gueltig(string roh, string titel)
    {
        var ergebnis = Aufgabeneingabepruefung.Pruefe(roh, null);

        Assert.That(TitelAus(ergebnis), Is.EqualTo(titel));
    }

    [Test]
    public void Wenn_der_Titel_200_Zeichen_auch_ausserhalb_der_Grundebene_hat_dann_ist_er_gueltig_und_201_nicht()
    {
        var zweihundert = new string('a', 200);
        var zweihundertAusserhalb = string.Concat(Enumerable.Repeat(char.ConvertFromUtf32(0x1F600), 200));
        var zweihunderteins = new string('a', 201);
        var zweihunderteinsAusserhalb = zweihundertAusserhalb + char.ConvertFromUtf32(0x1F600);

        Assert.That(TitelAus(Aufgabeneingabepruefung.Pruefe(zweihundert, null)), Is.EqualTo(zweihundert));
        Assert.That(TitelAus(Aufgabeneingabepruefung.Pruefe(zweihundertAusserhalb, null)), Is.EqualTo(zweihundertAusserhalb));
        Assert.That(Aufgabeneingabepruefung.Pruefe(zweihunderteins, null), Is.TypeOf<Aufgabeneingabeergebnis.UngueltigerTitel>());
        Assert.That(Aufgabeneingabepruefung.Pruefe(zweihunderteinsAusserhalb, null), Is.TypeOf<Aufgabeneingabeergebnis.UngueltigerTitel>());
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("Login\nreparieren")]
    [TestCase("Login\u0007reparieren")]
    [TestCase("Login reparieren\u007f")]
    public void Wenn_der_Titel_fehlt_leer_ist_oder_ein_Steuerzeichen_traegt_dann_ist_er_ungueltig(string? roh)
    {
        var ergebnis = Aufgabeneingabepruefung.Pruefe(roh, null);

        Assert.That(ergebnis, Is.TypeOf<Aufgabeneingabeergebnis.UngueltigerTitel>());
    }

    [Test]
    public void Wenn_der_Titel_ein_einzelnes_Surrogat_traegt_dann_ist_er_ungueltig_und_die_Pruefung_wirft_nicht()
    {
        var titel = "Login" + (char)0xD83D + "reparieren";

        var ergebnis = Aufgabeneingabepruefung.Pruefe(titel, null);

        Assert.That(ergebnis, Is.TypeOf<Aufgabeneingabeergebnis.UngueltigerTitel>());
    }

    [Test]
    public void Wenn_Zustaendige_fehlen_oder_leer_sind_dann_hat_die_Eingabe_keine()
    {
        var ohneFeld = Aufgabeneingabepruefung.Pruefe("Login reparieren", null);
        var leer = Aufgabeneingabepruefung.Pruefe("Login reparieren", []);

        Assert.That(KuerzelAus(ohneFeld), Is.Empty);
        Assert.That(KuerzelAus(leer), Is.Empty);
    }

    [Test]
    public void Wenn_ein_Kuerzel_doppelt_kommt_dann_zaehlt_es_einmal_in_der_Reihenfolge_des_ersten_Auftretens()
    {
        var ergebnis = Aufgabeneingabepruefung.Pruefe("Login reparieren", ["mi", "jb", "mi"]);

        Assert.That(KuerzelAus(ergebnis), Is.EqualTo(new[] { "mi", "jb" }));
    }

    [Test]
    public void Wenn_20_verschiedene_Kuerzel_kommen_dann_ist_es_gueltig_und_21_ist_ungueltig_auch_mit_Doppeln_darunter()
    {
        var zwanzig = Enumerable.Range(1, 20).Select(nummer => $"k{nummer}").ToArray();
        var zwanzigMitDoppeln = zwanzig.Concat(["k1", "k2"]).ToArray();
        var einundzwanzig = zwanzig.Append("k21").ToArray();

        Assert.That(KuerzelAus(Aufgabeneingabepruefung.Pruefe("Login reparieren", zwanzig)), Has.Length.EqualTo(20));
        Assert.That(KuerzelAus(Aufgabeneingabepruefung.Pruefe("Login reparieren", zwanzigMitDoppeln)), Has.Length.EqualTo(20));
        Assert.That(Aufgabeneingabepruefung.Pruefe("Login reparieren", einundzwanzig), Is.TypeOf<Aufgabeneingabeergebnis.UngueltigeZustaendige>());
    }

    [Test]
    public void Wenn_Titel_und_Zustaendige_ungueltig_sind_dann_meldet_die_Pruefung_den_Titel()
    {
        var einundzwanzig = Enumerable.Range(1, 21).Select(nummer => $"k{nummer}").ToArray();

        var ergebnis = Aufgabeneingabepruefung.Pruefe("", einundzwanzig);

        Assert.That(ergebnis, Is.TypeOf<Aufgabeneingabeergebnis.UngueltigerTitel>());
    }

    private static string TitelAus(Aufgabeneingabeergebnis ergebnis) => ((Aufgabeneingabeergebnis.Gueltig)ergebnis).Eingabe.Titel;

    private static string[] KuerzelAus(Aufgabeneingabeergebnis ergebnis)
    {
        var kuerzel = new List<string>();
        foreach (var eintrag in ((Aufgabeneingabeergebnis.Gueltig)ergebnis).Eingabe.Zustaendige)
        {
            kuerzel.Add(eintrag);
        }

        return kuerzel.ToArray();
    }
}
