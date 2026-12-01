using KanbanE.BL.Anwendungsregister;

namespace KanbanE.BL.Tests.Anwendungsregister;

[TestFixture]
public sealed class AnwendungswertTests
{
    [TestCase("kd")]
    [TestCase("gw")]
    [TestCase("a1b2c3d4")]
    [TestCase("0")]
    public void Wenn_Kuerzel_nur_kleine_ASCII_Buchstaben_und_Ziffern_hat_dann_ist_es_gueltig(string kuerzel) =>
        Assert.That(Anwendungskuerzel.Pruefe(kuerzel), Is.Null);

    [TestCase("KD")]
    [TestCase("k d")]
    [TestCase("kd:x")]
    [TestCase("")]
    [TestCase("abcdefghi")]
    [TestCase("ä")]
    [TestCase("kd\n")]
    public void Wenn_Kuerzel_aus_der_Form_faellt_dann_wird_es_abgewiesen(string kuerzel) =>
        Assert.That(Anwendungskuerzel.Pruefe(kuerzel), Is.EqualTo("anwendung.kuerzel-ungueltig"));

    [Test]
    public void Wenn_Name_Randleerzeichen_und_60_Codepunkte_hat_dann_wird_nur_getrimmt()
    {
        var name = new string('a', 59) + "😀";
        Assert.That(Anwendungsname.GueltigerWert($"  {name}  "), Is.EqualTo(name));
        Assert.That(Anwendungsname.GueltigerWert("  kanbanD  "), Is.EqualTo("kanbanD"));
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("a\nb")]
    [TestCase("\tName")]
    [TestCase("Name\u2028")]
    public void Wenn_Name_leer_ist_oder_Steuerzeichen_hat_dann_wird_er_abgewiesen(string name) =>
        Assert.That(Anwendungsname.GueltigerWert(name), Is.Null);

    [Test]
    public void Wenn_Name_61_Codepunkte_hat_dann_wird_er_abgewiesen() =>
        Assert.That(Anwendungsname.GueltigerWert(new string('a', 60) + "😀"), Is.Null);

    [Test]
    public void Wenn_Repositorytext_500_Codepunkte_hat_dann_wird_er_unveraendert_akzeptiert()
    {
        Assert.That(Repositorytext.Pruefe("ssh://höst/" + new string('ü', 489)), Is.Null);
        Assert.That(Repositorytext.Pruefe(new string('a', 499) + "😀"), Is.Null);
        Assert.That(Repositorytext.Pruefe(new string('ü', 498) + "u\u0308"), Is.Null);
    }

    [TestCase(null)]
    [TestCase("ssh://host/kanbanD")]
    [TestCase("kein Verweis, nur Text")]
    public void Wenn_Repositorytext_fehlt_oder_gueltig_ist_dann_wird_er_nicht_abgewiesen(string? text) =>
        Assert.That(Repositorytext.Pruefe(text), Is.Null);

    [TestCase("")]
    [TestCase(" x")]
    [TestCase("x\u00a0")]
    [TestCase("x\ny")]
    [TestCase("x\ty")]
    [TestCase("x\u2029y")]
    public void Wenn_Repositorytext_leer_ist_oder_verbotene_Zeichen_hat_dann_wird_er_abgewiesen(string text) =>
        Assert.That(Repositorytext.Pruefe(text), Is.EqualTo("anwendung.repository-ungueltig"));

    [Test]
    public void Wenn_Repositorytext_501_Codepunkte_hat_dann_wird_er_abgewiesen() =>
        Assert.That(Repositorytext.Pruefe(new string('a', 500) + "😀"), Is.EqualTo("anwendung.repository-ungueltig"));
}
