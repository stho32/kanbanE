using KanbanE.BL.Abfragen;

namespace KanbanE.BL.Tests.Abfragen;

public sealed class SuchtextTests
{
    [TestCase("\tJonas ", "Jonas")]
    [TestCase("\u0085Jonas\u3000", "Jonas")]
    [TestCase(" a  b ", "a  b")]
    public void Wenn_Randleerraum_kommt_dann_bleiben_Inhalt_und_UTF16_Laenge(string roh, string erwartet)
    {
        var q = Abfragewert.Aus([roh]);

        Assert.That(Suchtext.Lies(q, 64), Is.EqualTo(new Suchtextergebnis.Text(erwartet, erwartet.Length)));
    }

    [TestCase("")]
    [TestCase("  ")]
    [TestCase("\n")]
    public void Wenn_nach_dem_Kuerzen_nichts_bleibt_dann_ist_die_Angabe_leer(string roh)
    {
        var q = Abfragewert.Aus([roh]);

        Assert.That(Suchtext.Lies(q, 64), Is.TypeOf<Suchtextergebnis.Leer>());
    }

    [TestCase("a\tb")]
    [TestCase("a\nb")]
    [TestCase("a\u0007b")]
    public void Wenn_Steuerzeichen_innen_bleiben_dann_ist_die_Angabe_ungueltig(string roh)
    {
        var q = Abfragewert.Aus([roh]);

        Assert.That(Suchtext.Lies(q, 64), Is.TypeOf<Suchtextergebnis.Ungueltig>());
    }

    [TestCase(64, "a")]
    [TestCase(64, "\U0001F600")]
    [TestCase(100, "a")]
    [TestCase(100, "\U0001F600")]
    public void Wenn_die_UTF16_Grenze_erreicht_und_ueberschritten_wird_dann_gilt_nur_der_kleinere_Text(int grenze, string zeichen)
    {
        var text = string.Concat(Enumerable.Repeat(zeichen, grenze / zeichen.Length));

        Assert.That(Suchtext.Lies(Abfragewert.Aus([text]), grenze), Is.EqualTo(new Suchtextergebnis.Text(text, grenze)));
        Assert.That(Suchtext.Lies(Abfragewert.Aus([text + zeichen]), grenze), Is.TypeOf<Suchtextergebnis.Ungueltig>());
    }

    [Test]
    public void Wenn_eine_Angabe_fehlt_oder_mehrfach_kommt_dann_bleiben_beide_Faelle_verschieden()
    {
        Assert.That(Suchtext.Lies(Abfragewert.Aus([]), 64), Is.TypeOf<Suchtextergebnis.Fehlt>());
        Assert.That(Suchtext.Lies(Abfragewert.Aus(["a", "b"]), 64), Is.TypeOf<Suchtextergebnis.Ungueltig>());
    }
}
