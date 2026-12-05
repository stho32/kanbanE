using KanbanE.BL.Personen.Verzeichnis;

namespace KanbanE.BL.Tests.Personen.Verzeichnis;

[TestFixture]
public sealed class PersonenfiltercodesTests
{
    [TestCase(Personenfilter.Alle, "alle")]
    [TestCase(Personenfilter.MitAnmeldung, "mit-anmeldung")]
    [TestCase(Personenfilter.OhneAnmeldung, "ohne-anmeldung")]
    [TestCase(Personenfilter.Agenten, "agenten")]
    [TestCase(Personenfilter.Stillgelegte, "stillgelegte")]
    public void Wenn_ein_filter_einen_code_hat_dann_liest_der_code_ihn_zurueck(Personenfilter filter, string code)
    {
        Assert.That(Personenfiltercodes.Code(filter), Is.EqualTo(code));
        Assert.That(Personenfiltercodes.Lies(code), Is.EqualTo(filter));
    }

    [TestCase("Alle")]
    [TestCase("mit")]
    [TestCase("")]
    [TestCase(" agenten")]
    public void Wenn_der_code_unbekannt_ist_dann_gibt_es_keinen_filter(string code)
    {
        Assert.That(Personenfiltercodes.Lies(code), Is.Null);
    }

    [Test]
    public void Wenn_ein_unbekannter_filterwert_nach_seinem_code_gefragt_wird_dann_wirft_es()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Personenfiltercodes.Code((Personenfilter)99));
    }

    [Test]
    public void Wenn_die_zerlegenden_filter_gefragt_werden_dann_sind_es_vier_ohne_alle()
    {
        Assert.That(Personenfiltercodes.Zerlegende, Is.EqualTo(new[] { "mit-anmeldung", "ohne-anmeldung", "agenten", "stillgelegte" }));
    }
}
