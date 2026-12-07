using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzerverwaltung;

namespace KanbanE.BL.Tests.Benutzerverwaltung;

[TestFixture]
public sealed class BenutzersuchpruefungTests
{
    [TestCase("j", "j")]
    [TestCase(" j ", "j")]
    [TestCase("JB", "JB")]
    [TestCase("%", "%")]
    public void Wenn_der_suchtext_nach_dem_trimmen_1_bis_64_einheiten_hat_dann_gilt_er(string roh, string suchtext)
    {
        Assert.That(Benutzersuchpruefung.Pruefe(Abfragewert.Aus([roh])), Is.EqualTo(suchtext));
    }

    [Test]
    public void Wenn_der_suchtext_genau_64_einheiten_hat_dann_gilt_er_mit_65_oder_66_nicht()
    {
        var vierundsechzig = new string('a', 64);
        var zweiUndDreissigEmoji = string.Concat(Enumerable.Repeat("\U0001F600", 32));

        Assert.That(Benutzersuchpruefung.Pruefe(Abfragewert.Aus([vierundsechzig])), Is.EqualTo(vierundsechzig));
        Assert.That(Benutzersuchpruefung.Pruefe(Abfragewert.Aus([zweiUndDreissigEmoji])), Is.EqualTo(zweiUndDreissigEmoji));
        Assert.That(Benutzersuchpruefung.Pruefe(Abfragewert.Aus([vierundsechzig + "a"])), Is.Null);
        Assert.That(Benutzersuchpruefung.Pruefe(Abfragewert.Aus([zweiUndDreissigEmoji + "\U0001F600"])), Is.Null);
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("\t")]
    [TestCase("\n")]
    [TestCase(" ")]
    [TestCase("　")]
    [TestCase("a\u0000")]
    [TestCase("\u001b")]
    [TestCase("a\u007f")]
    [TestCase("a\u0085b")]
    [TestCase("\u0085")]
    public void Wenn_der_suchtext_leer_nur_leerraum_ist_oder_ein_steuerzeichen_enthaelt_dann_ist_er_ungueltig(string roh)
    {
        Assert.That(Benutzersuchpruefung.Pruefe(Abfragewert.Aus([roh])), Is.Null);
    }

    [Test]
    public void Wenn_der_suchtext_fehlt_oder_doppelt_kommt_dann_ist_er_ungueltig()
    {
        Assert.That(Benutzersuchpruefung.Pruefe(Abfragewert.Aus([])), Is.Null);
        Assert.That(Benutzersuchpruefung.Pruefe(Abfragewert.Aus(["j", "k"])), Is.Null);
        Assert.That(Benutzersuchpruefung.Pruefe(Abfragewert.Aus(["j", ""])), Is.Null);
    }
}
