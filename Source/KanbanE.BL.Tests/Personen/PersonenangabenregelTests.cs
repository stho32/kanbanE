using KanbanE.BL.Personen;

namespace KanbanE.BL.Tests.Personen;

[TestFixture]
public sealed class PersonenangabenregelTests
{
    [TestCase("entw", "  Petra Klein  ", "human", "Petra Klein", Personenart.Mensch)]
    [TestCase("a1b2c3d4", "Entwickler", "agent", "Entwickler", Personenart.Agent)]
    public void Wenn_Angaben_gueltig_sind_dann_wird_nur_der_Name_getrimmt(
        string kuerzel, string name, string art, string erwartet, Personenart erwarteteArt)
    {
        var (angaben, fehler) = Personenangabenregel.Pruefe(new Personenrohangaben(kuerzel, name, art));
        Assert.That(fehler, Is.Null);
        Assert.That(angaben, Is.EqualTo(new Personenangaben(kuerzel, erwartet, erwarteteArt)));
        Assert.That(Personenangabenregel.ArtAlsText(erwarteteArt), Is.EqualTo(art));
    }

    [TestCase("Entwickler1")]
    [TestCase("ENTW")]
    [TestCase(" entw")]
    [TestCase("abcdefghi")]
    [TestCase("")]
    public void Wenn_das_Kuerzel_ungueltig_ist_dann_wird_es_zuerst_abgewiesen(string kuerzel)
    {
        var ausgang = Personenangabenregel.Pruefe(new Personenrohangaben(kuerzel, "", "bot"));
        Assert.That(ausgang.Angaben, Is.Null);
        Assert.That(ausgang.Fehlercode, Is.EqualTo("kuerzel.ungueltig"));
    }

    // R00061 K4: ZWNJ zwischen zwei Buchstaben bleibt, die Speicherform ist NFC.
    [TestCase("\u0645\u06CC\u200C\u062E\u0648\u0627\u0647\u0645", "\u0645\u06CC\u200C\u062E\u0648\u0627\u0647\u0645")]
    [TestCase("Rene\u0301", "Ren\u00E9")]
    public void Wenn_der_Name_ZWNJ_zwischen_Buchstaben_oder_zerlegte_Akzente_traegt_dann_wird_er_in_NFC_angenommen(string name, string erwartet)
    {
        var ausgang = Personenangabenregel.Pruefe(new Personenrohangaben("entw", name, "agent"));
        Assert.That(ausgang.Angaben?.Name, Is.EqualTo(erwartet));
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase("A\tB")]
    [TestCase("Alpha\u200B")]
    [TestCase("\u202Eabc")]
    [TestCase("\u200DAlpha")]
    [TestCase("Al\u200D\u200Dpha")]
    [TestCase("Al \u200Dpha")]
    [TestCase("Alpha\u2028")]
    [TestCase("Alpha\u200E")]
    public void Wenn_der_Name_ungueltig_ist_dann_wird_er_vor_der_Art_abgewiesen(string name)
    {
        var ausgang = Personenangabenregel.Pruefe(new Personenrohangaben("entw", name, "bot"));
        Assert.That(ausgang.Angaben, Is.Null);
        Assert.That(ausgang.Fehlercode, Is.EqualTo("name.ungueltig"));
    }

    [TestCase("Agent")]
    [TestCase("Human")]
    [TestCase("mensch")]
    [TestCase("bot")]
    [TestCase("")]
    public void Wenn_die_Art_kein_genaues_Drahtwort_ist_dann_wird_sie_abgewiesen(string art)
    {
        var ausgang = Personenangabenregel.Pruefe(new Personenrohangaben("entw", "Name", art));
        Assert.That(ausgang.Angaben, Is.Null);
        Assert.That(ausgang.Fehlercode, Is.EqualTo("art.ungueltig"));
    }

    [Test]
    public void Wenn_der_Name_200_UTF16_Einheiten_hat_dann_ist_er_gueltig_bei_201_nicht()
    {
        var name = new string('a', 198) + "𝄞";
        var gueltig = Personenangabenregel.Pruefe(new Personenrohangaben("entw", $" {name} ", "human"));
        var ungueltig = Personenangabenregel.Pruefe(new Personenrohangaben("entw", name + "a", "human"));
        Assert.That(gueltig.Angaben?.Name, Is.EqualTo(name));
        Assert.That(ungueltig.Angaben, Is.Null);
        Assert.That(ungueltig.Fehlercode, Is.EqualTo("name.ungueltig"));
    }
}
