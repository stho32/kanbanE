using KanbanE.BL.Aufgaben.Reservierung;

namespace KanbanE.BL.Tests.Aufgaben.Reservierung;

// R00145 B1483, Angriffsmatrix I0037 A1–A18: die Form des Instanz-Kopfs.
[TestFixture]
public sealed class InstanzkennungTests
{
    [Test]
    public void Wenn_kein_Kopfwert_gesendet_wurde_dann_ist_es_KeinKopf()
    {
        Assert.That(Instanzkennung.Lies([]), Is.TypeOf<Instanzlesung.KeinKopf>());
    }

    [TestCase("lauf-7")]
    [TestCase("a")]
    [TestCase("Lauf-7")]
    [TestCase("A.b_c-9")]
    public void Wenn_der_Wert_aus_erlaubten_Zeichen_besteht_dann_bleibt_er_unveraendert(string text)
    {
        var lesung = Instanzkennung.Lies([text]);

        Assert.That(lesung, Is.EqualTo(new Instanzlesung.Gueltig(new Instanzkennung(text))));
    }

    [Test]
    public void Wenn_der_Wert_genau_64_Zeichen_hat_dann_gilt_er_und_bei_65_nicht()
    {
        Assert.That(Instanzkennung.Lies([new string('a', 64)]), Is.TypeOf<Instanzlesung.Gueltig>());
        Assert.That(Instanzkennung.Lies([new string('a', 65)]), Is.TypeOf<Instanzlesung.Ungueltig>());
        Assert.That(Instanzkennung.Lies([new string('a', 9000)]), Is.TypeOf<Instanzlesung.Ungueltig>());
    }

    [TestCase("")]
    [TestCase("lauf 7")]
    [TestCase("lauf\t7")]
    [TestCase("lauf-7 ")]
    [TestCase(" lauf-7")]
    [TestCase("lauf-7\n")]
    [TestCase("lauf-7\r")]
    [TestCase("lauf/7")]
    [TestCase("lauf,lauf")]
    [TestCase("lauf-7, lauf-8")]
    [TestCase("lauf%2D7")]
    [TestCase("%6Cauf")]
    [TestCase("läuft")]
    [TestCase("lаuf-7")]
    [TestCase("lauf-７")]
    [TestCase("lauf-٣")]
    [TestCase("ſauf-7")]
    [TestCase("lauf-K")]
    [TestCase("ıauf-7")]
    [TestCase("lauf\0")]
    public void Wenn_der_Wert_ein_unerlaubtes_Zeichen_traegt_dann_ist_er_ungueltig(string text)
    {
        Assert.That(Instanzkennung.Lies([text]), Is.TypeOf<Instanzlesung.Ungueltig>());
    }

    [Test]
    public void Wenn_der_Kopf_mehrfach_oder_ohne_Wert_gesendet_wurde_dann_ist_er_ungueltig()
    {
        Assert.That(Instanzkennung.Lies(["lauf-7", "lauf-7"]), Is.TypeOf<Instanzlesung.Ungueltig>());
        Assert.That(Instanzkennung.Lies(["", "lauf-7"]), Is.TypeOf<Instanzlesung.Ungueltig>());
        Assert.That(Instanzkennung.Lies([null]), Is.TypeOf<Instanzlesung.Ungueltig>());
    }

    [Test]
    public void Wenn_jedes_ASCII_Zeichen_einzeln_gelesen_wird_dann_gelten_genau_Buchstaben_Ziffern_Punkt_Unterstrich_Minus()
    {
        var erlaubt = new List<char>();
        for (var zeichen = 0; zeichen <= 0x7F; zeichen++)
        {
            var lesung = Instanzkennung.Lies([((char)zeichen).ToString()]);
            if (lesung is Instanzlesung.Gueltig)
            {
                erlaubt.Add((char)zeichen);
            }
        }

        var erwartet = "-.0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ_abcdefghijklmnopqrstuvwxyz";
        Assert.That(new string(erlaubt.ToArray()), Is.EqualTo(erwartet));
    }
}
