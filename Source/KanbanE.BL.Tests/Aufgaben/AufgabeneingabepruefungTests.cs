using KanbanE.BL.Aufgaben;

namespace KanbanE.BL.Tests.Aufgaben;

[TestFixture]
public sealed class AufgabeneingabepruefungTests
{
    [TestCase("Login reparieren", "Login reparieren")]
    [TestCase("  Login reparieren  ", "Login reparieren")]
    [TestCase("\u3000Login reparieren\u00a0", "Login reparieren")]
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
    [TestCase("\tLogin reparieren")]
    public void Wenn_der_Titel_fehlt_leer_ist_oder_ein_Steuerzeichen_traegt_dann_ist_er_ungueltig(string? roh)
    {
        var ergebnis = Aufgabeneingabepruefung.Pruefe(roh, null);

        Assert.That(ergebnis, Is.TypeOf<Aufgabeneingabeergebnis.UngueltigerTitel>());
    }

    // Sicherheits-Review B: ein Titel, der nur aus Unsichtbarem besteht, wirkt leer; Bidi-Steuerzeichen verdrehen die Zeile um ihn.
    [TestCase("\u200b", "Nullbreite Leerstelle")]
    [TestCase("\ufeff", "Byte-Order-Mark")]
    [TestCase("\u00ad", "weicher Trennstrich")]
    [TestCase("\u200b\ufeff\u00ad", "alle drei")]
    [TestCase("  \u2060 ", "Wortverbinder zwischen Leerzeichen")]
    [TestCase("\u200d", "Zero Width Joiner allein")]
    [TestCase("\u034f", "Combining Grapheme Joiner allein")]
    [TestCase("Login\u202ereparieren", "Rechts-nach-links-Überschreibung")]
    [TestCase("\u202aLogin", "Einbettung links-nach-rechts")]
    [TestCase("Login\u202c", "Ende der Richtungsformatierung")]
    [TestCase("Login\u2066reparieren\u2069", "Isolate")]
    [TestCase("a\u200b", "Nullbreite Leerstelle nach sichtbarem Zeichen (R00061)")]
    [TestCase("\u200ba", "Nullbreite Leerstelle vor sichtbarem Zeichen (R00061)")]
    [TestCase("Login\u200e reparieren", "LRM (PO 2026-12-03, ADR-0052 Frage 3)")]
    [TestCase("שלום\u200f 1", "RLM (PO 2026-12-03, ADR-0052 Frage 3)")]
    public void Wenn_der_Titel_ein_Formatzeichen_traegt_oder_nur_unsichtbar_ist_dann_ist_er_ungueltig(string roh, string beschreibung)
    {
        var ergebnis = Aufgabeneingabepruefung.Pruefe(roh, null);

        Assert.That(ergebnis, Is.TypeOf<Aufgabeneingabeergebnis.UngueltigerTitel>(), beschreibung);
    }

    // Gegenprobe: was sichtbar ist, bleibt erlaubt; ZWJ nur zwischen zwei tragenden Zeichen.
    [TestCase("\U0001F468\u200d\U0001F469\u200d\U0001F467", "\U0001F468\u200d\U0001F469\u200d\U0001F467")]
    [TestCase("e\u0301", "e\u0301")]
    [TestCase("1", "1")]
    [TestCase("-", "-")]
    [TestCase("\U0001F600", "\U0001F600")]
    [TestCase("a\U0010FFFF", "a\U0010FFFF")]
    [TestCase("a\uFFFF", "a\uFFFF")]
    public void Wenn_der_Titel_ein_sichtbares_Zeichen_traegt_und_keine_Richtung_umschaltet_dann_bleibt_er_gueltig(string roh, string titel)
    {
        var ergebnis = Aufgabeneingabepruefung.Pruefe(roh, null);

        Assert.That(TitelAus(ergebnis), Is.EqualTo(titel.Normalize(System.Text.NormalizationForm.FormC)));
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
