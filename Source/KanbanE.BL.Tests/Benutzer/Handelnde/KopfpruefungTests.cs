using KanbanE.BL.Benutzer.Handelnde;

namespace KanbanE.BL.Tests.Benutzer.Handelnde;

// R00111 K3 (F0063, B1106): die Form des Kopfes X-KanbanE-Wer, ohne Datenbank.
[TestFixture]
public sealed class KopfpruefungTests
{
    [Test]
    public void Wenn_kein_Kopf_gesendet_wurde_dann_gilt_kein_Kopf()
    {
        var form = Kopfpruefung.Pruefe([]);

        Assert.That(form, Is.EqualTo(Kopfform.KeinKopf));
    }

    [TestCase("entw")]
    [TestCase("st")]
    [TestCase("a")]
    [TestCase("abcdefgh")]
    [TestCase("a1b2c3d4")]
    public void Wenn_der_Wert_die_Kuerzelregel_erfuellt_dann_ist_er_das_Kuerzel(string wert)
    {
        var form = Kopfpruefung.Pruefe([wert]);

        Assert.That(form, Is.EqualTo(Kopfform.VonKuerzel(wert)));
    }

    // Leer, Großschreibung, Leerraum am Rand und innen, Komma, 9 Zeichen, URL-Kodierung, NUL, Steuerzeichen, Unicode, Homoglyphe, Vollbreite.
    [TestCase("")]
    [TestCase("ENTW")]
    [TestCase("Entw")]
    [TestCase("eNTW")]
    [TestCase("entw ")]
    [TestCase(" entw")]
    [TestCase("entw\t")]
    [TestCase("\tentw")]
    [TestCase("en tw")]
    [TestCase("en\ttw")]
    [TestCase("entw,entw")]
    [TestCase("entw, alt")]
    [TestCase("entwickle")]
    [TestCase("%65ntw")]
    [TestCase("entw%00")]
    [TestCase("en\0tw")]
    [TestCase("en\u0001tw")]
    [TestCase("en\u007ftw")]
    [TestCase("entw\u001b[31m")]
    [TestCase("ént")]
    [TestCase("еntw")]
    [TestCase("ｅｎｔｗ")]
    [TestCase("entw'--")]
    [TestCase("entw;")]
    [TestCase("entw-")]
    [TestCase("entw_")]
    [TestCase("\"entw\"")]
    [TestCase("<b>x</b>")]
    public void Wenn_der_Wert_die_Kuerzelregel_verletzt_dann_ist_der_Kopf_ungueltig_und_nie_kein_Kopf(string wert)
    {
        var form = Kopfpruefung.Pruefe([wert]);

        Assert.That(form, Is.EqualTo(Kopfform.Ungueltig));
    }

    [Test]
    public void Wenn_der_Kopf_zweimal_kommt_dann_ist_er_ungueltig_auch_bei_gleichen_Werten()
    {
        Assert.Multiple(() =>
        {
            Assert.That(Kopfpruefung.Pruefe(["entw", "entw"]), Is.EqualTo(Kopfform.Ungueltig));
            Assert.That(Kopfpruefung.Pruefe(["entw", "alt"]), Is.EqualTo(Kopfform.Ungueltig));
            Assert.That(Kopfpruefung.Pruefe(["entw", "st"]), Is.EqualTo(Kopfform.Ungueltig));
            Assert.That(Kopfpruefung.Pruefe(["st", "entw"]), Is.EqualTo(Kopfform.Ungueltig));
        });
    }
}
