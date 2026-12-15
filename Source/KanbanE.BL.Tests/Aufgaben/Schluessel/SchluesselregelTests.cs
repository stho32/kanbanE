using KanbanE.BL.Aufgaben;
using KanbanE.BL.Aufgaben.Schluessel;

namespace KanbanE.BL.Tests.Aufgaben.Schluessel;

// B1496 (R00146, Angriffsmatrix I0039 D1–D13): die Speicherform des Schlüssels — dieselbe Einzeilerregel wie der Titel, danach 1 bis 128 Codepunkte der Speicherform.
[TestFixture]
public sealed class SchluesselregelTests
{
    private const string Smiley = "\U0001F600";

    [TestCase("k4", "k4")]
    [TestCase(" k4 ", "k4")]
    [TestCase("\u00A0k4\u3000", "k4")]
    [TestCase("k4\u3164", "k4")]
    [TestCase("\u2800k4\u2800", "k4")]
    [TestCase("K4", "K4")]
    [TestCase("a\u0308", "\u00E4")]
    [TestCase("\u00E4", "\u00E4")]
    [TestCase("k4'; DROP TABLE dbo.Aufgabe; --", "k4'; DROP TABLE dbo.Aufgabe; --")]
    [TestCase("50%_[a]\\", "50%_[a]\\")]
    public void Wenn_der_Rand_Leerraum_oder_Fueller_traegt_oder_Zeichen_zerlegt_sind_dann_ist_die_Speicherform_getrimmt_und_NFC_und_die_Schreibung_bleibt(string roh, string speicherform)
    {
        Assert.That(Schluesselregel.Pruefe(roh), Is.EqualTo(speicherform));
    }

    [Test]
    public void Wenn_der_Schluessel_128_Codepunkte_hat_dann_ist_er_gueltig_und_129_nicht_auch_ausserhalb_der_Grundebene()
    {
        var ascii128 = new string('x', 128);
        var smileys128 = string.Concat(Enumerable.Repeat(Smiley, 128));

        Assert.That(Schluesselregel.Pruefe(ascii128), Is.EqualTo(ascii128));
        Assert.That(Schluesselregel.Pruefe(smileys128), Is.EqualTo(smileys128), "128 Codepunkte, 256 UTF-16-Einheiten: passt in NVARCHAR(256)");
        Assert.That(Schluesselregel.Pruefe(new string('x', 129)), Is.Null);
        Assert.That(Schluesselregel.Pruefe(smileys128 + Smiley), Is.Null);
    }

    // Die Länge zählt die Speicherform: NFC kann den Wert vergrößern (U+FB2C zerfällt in 3 Codepunkte) und verkleinern (a + U+0308 wird ä).
    [Test]
    public void Wenn_NFC_den_Wert_vergroessert_oder_verkleinert_dann_zaehlt_die_Speicherform_nicht_der_Rohwert()
    {
        var waechst = string.Concat(Enumerable.Repeat("\uFB2C", 43));
        var waechstNochGueltig = string.Concat(Enumerable.Repeat("\uFB2C", 42));
        var schrumpft = string.Concat(Enumerable.Repeat("a\u0308", 65));

        Assert.That(waechst.Length, Is.EqualTo(43), "roh weit unter 128");
        Assert.That(Schluesselregel.Pruefe(waechst), Is.Null, "Speicherform 129 Codepunkte");
        Assert.That(Schluesselregel.Pruefe(waechstNochGueltig)!.EnumerateRunes().Count(), Is.EqualTo(126));
        Assert.That(schrumpft.EnumerateRunes().Count(), Is.EqualTo(130), "roh über 128");
        Assert.That(Schluesselregel.Pruefe(schrumpft), Is.EqualTo(string.Concat(Enumerable.Repeat("\u00E4", 65))));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("\u3164")]
    [TestCase("\u2800")]
    [TestCase("\u115F\u1160")]
    [TestCase("a\nb")]
    [TestCase("a\rb")]
    [TestCase("a\tb")]
    [TestCase("a\u0085b")]
    [TestCase("a\u2028b")]
    [TestCase("a\u0000b")]
    [TestCase("\u202Ek4")]
    [TestCase("k4\u202E")]
    [TestCase("a\u202Eb")]
    [TestCase("\u2066k")]
    [TestCase("\u200Bk4")]
    [TestCase("\uFEFFk4")]
    public void Wenn_der_Schluessel_leer_unsichtbar_oder_ein_Steuer_Trenn_oder_Formatzeichen_traegt_dann_ist_er_ungueltig(string? roh)
    {
        Assert.That(Schluesselregel.Pruefe(roh), Is.Null);
    }

    [Test]
    public void Wenn_ein_einzelnes_Surrogat_im_Schluessel_steht_dann_ist_er_ungueltig()
    {
        var einzelnesSurrogat = "k" + (char)0xD800 + "4";

        Assert.That(Schluesselregel.Pruefe(einzelnesSurrogat), Is.Null);
        Assert.That(Schluesselregel.Pruefe("k4" + (char)0xDC00), Is.Null);
    }

    // Parität (Angriffsmatrix I0039 D): dasselbe Urteil wie beim Titel, außer der Länge.
    [TestCase("k4")]
    [TestCase(" k4 ")]
    [TestCase("a\u0308")]
    [TestCase("\u3164k4\u3164")]
    [TestCase("\u3164")]
    [TestCase("a\nb")]
    [TestCase("\u202Ek4")]
    [TestCase("\u200D")]
    [TestCase("\U0001F468\u200D\U0001F469")]
    [TestCase("\uFFFEx")]
    public void Wenn_derselbe_Wert_Titel_oder_Schluessel_ist_dann_gleicht_das_Urteil_und_die_Speicherform(string roh)
    {
        Assert.That(Schluesselregel.Pruefe(roh), Is.EqualTo(Aufgabenpruefung.Titel(roh)));
    }

    private static class Aufgabenpruefung
    {
        public static string? Titel(string roh)
        {
            var ergebnis = Aufgabeneingabepruefung.Pruefe(roh, null);
            if (ergebnis is Aufgabeneingabeergebnis.Gueltig gueltig)
            {
                return gueltig.Eingabe.Titel;
            }

            return null;
        }
    }
}
