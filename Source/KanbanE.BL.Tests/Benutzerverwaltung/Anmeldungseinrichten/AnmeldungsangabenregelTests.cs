using KanbanE.BL.Benutzer.Anlegen;
using KanbanE.BL.Benutzerverwaltung.Anmeldungseinrichten;

namespace KanbanE.BL.Tests.Benutzerverwaltung.Anmeldungseinrichten;

// B0674 (R00059, Angriffsmatrix I0206 K9–K11): Form beider Felder, der erste Fehler gewinnt.
[TestFixture]
public sealed class AnmeldungsangabenregelTests
{
    private const string Passwort = "Erstpasswort-2026";

    [TestCase("pkoch")]
    [TestCase("p.koch-2")]
    [TestCase("P_Koch")]
    [TestCase("p")]
    public void Wenn_der_Anmeldename_der_Regel_von_Benutzer_anlegen_genuegt_dann_sind_die_Angaben_gueltig(string anmeldename)
    {
        var pruefung = Anmeldungsangabenregel.Pruefe(anmeldename, Passwort);

        Assert.That(pruefung.Fehlercode, Is.Null);
        Assert.That(pruefung.Angaben, Is.EqualTo(new Anmeldungsangaben(anmeldename, Passwort)));
    }

    [Test]
    public void Wenn_der_Anmeldename_64_Zeichen_hat_dann_ist_er_gueltig_und_mit_65_ungueltig()
    {
        Assert.That(Anmeldungsangabenregel.Pruefe(new string('a', 64), Passwort).Fehlercode, Is.Null);
        Assert.That(Anmeldungsangabenregel.Pruefe(new string('a', 65), Passwort).Fehlercode, Is.EqualTo("anmeldename.ungueltig"));
    }

    [TestCase("-pkoch")]
    [TestCase("pkoch.")]
    [TestCase(".pkoch")]
    [TestCase("p koch")]
    [TestCase(" pkoch")]
    [TestCase("pkoch ")]
    [TestCase("pkoch\n")]
    [TestCase("")]
    [TestCase("pköch")]
    [TestCase("рkoch")]
    [TestCase("ｐkoch")]
    [TestCase("p/koch")]
    [TestCase("..")]
    [TestCase("pk@x")]
    public void Wenn_der_Anmeldename_die_Form_verletzt_dann_ist_er_ungueltig_und_es_entstehen_keine_Angaben(string anmeldename)
    {
        var pruefung = Anmeldungsangabenregel.Pruefe(anmeldename, Passwort);

        Assert.That(pruefung.Fehlercode, Is.EqualTo("anmeldename.ungueltig"));
        Assert.That(pruefung.Angaben, Is.Null);
    }

    [Test]
    public void Wenn_das_Passwort_11_12_128_oder_129_Zeichen_hat_dann_sind_nur_12_und_128_gueltig()
    {
        Assert.That(Anmeldungsangabenregel.Pruefe("pkoch", new string('x', 11)).Fehlercode, Is.EqualTo("passwort.zu-kurz"));
        Assert.That(Anmeldungsangabenregel.Pruefe("pkoch", new string('x', 12)).Fehlercode, Is.Null);
        Assert.That(Anmeldungsangabenregel.Pruefe("pkoch", new string('x', 128)).Fehlercode, Is.Null);
        Assert.That(Anmeldungsangabenregel.Pruefe("pkoch", new string('x', 129)).Fehlercode, Is.EqualTo("passwort.zu-lang"));
    }

    [Test]
    public void Wenn_Emoji_gezaehlt_werden_dann_zaehlt_jedes_als_ein_Zeichen_nicht_als_zwei_UTF16_Einheiten()
    {
        var zwoelfEmoji = string.Concat(Enumerable.Repeat("\U0001F600", 12));
        var hundertachtundzwanzigEmoji = string.Concat(Enumerable.Repeat("\U0001F600", 128));
        var elfEmojiPlusKombinierendes = string.Concat(Enumerable.Repeat("a", 11)) + "́";

        Assert.That(Anmeldungsangabenregel.Pruefe("pkoch", zwoelfEmoji).Fehlercode, Is.Null, "12 Zeichen, 24 UTF-16-Einheiten");
        Assert.That(Anmeldungsangabenregel.Pruefe("pkoch", hundertachtundzwanzigEmoji).Fehlercode, Is.Null);
        Assert.That(Anmeldungsangabenregel.Pruefe("pkoch", elfEmojiPlusKombinierendes).Fehlercode, Is.Null, "12 Runes: 11 Buchstaben und das kombinierende Zeichen");
        Assert.That(Anmeldungsangabenregel.Pruefe("pkoch", string.Concat(Enumerable.Repeat("\U0001F600", 129))).Fehlercode, Is.EqualTo("passwort.zu-lang"));
    }

    [Test]
    public void Wenn_Anmeldename_und_Passwort_ungueltig_sind_dann_gewinnt_der_Anmeldename()
    {
        var pruefung = Anmeldungsangabenregel.Pruefe("p koch", "kurz");

        Assert.That(pruefung.Fehlercode, Is.EqualTo("anmeldename.ungueltig"));
    }

    [TestCase("pkoch")]
    [TestCase("p.koch-2")]
    [TestCase("p koch")]
    [TestCase("-pkoch")]
    [TestCase("")]
    [TestCase("pköch")]
    public void Wenn_dieselbe_Tabelle_an_beiden_Wegen_geprueft_wird_dann_urteilen_beide_gleich(string anmeldename)
    {
        var einrichten = Anmeldungsangabenregel.Pruefe(anmeldename, Passwort).Fehlercode;
        var anlegen = Benutzerangabenregel.Pruefe(new Benutzerrohangaben(anmeldename, "pk", "Paula Koch", Passwort)).Fehlercode;

        Assert.That(einrichten, Is.EqualTo(anlegen), "Anmeldename-Regel gilt an einem Ort (Angriffsmatrix I0206 K9)");
    }
}
