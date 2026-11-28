using KanbanE.BL.Benutzer;

namespace KanbanE.BL.Tests.Benutzer;

[TestFixture]
public class PasswortregelTests
{
    [TestCase(11, Passwortpruefung.ZuKurz)]
    [TestCase(12, Passwortpruefung.Gueltig)]
    [TestCase(128, Passwortpruefung.Gueltig)]
    [TestCase(129, Passwortpruefung.ZuLang)]
    [TestCase(0, Passwortpruefung.ZuKurz)]
    public void Wenn_das_passwort_n_zeichen_hat_dann_ist_es_gueltig_nur_zwischen_12_und_128(int anzahlZeichen, Passwortpruefung erwartet)
    {
        var passwort = new string('k', anzahlZeichen);

        var pruefung = Passwortregel.Pruefe(passwort);

        Assert.That(pruefung, Is.EqualTo(erwartet));
    }

    [Test]
    public void Wenn_das_passwort_aus_11_emoji_besteht_dann_ist_es_zu_kurz_obwohl_es_22_utf16_einheiten_hat()
    {
        var elfEmoji = string.Concat(Enumerable.Repeat("\U0001F600", 11));

        var pruefung = Passwortregel.Pruefe(elfEmoji);

        Assert.That(elfEmoji, Has.Length.EqualTo(22));
        Assert.That(pruefung, Is.EqualTo(Passwortpruefung.ZuKurz));
    }

    [Test]
    public void Wenn_das_passwort_aus_12_emoji_besteht_dann_ist_es_gueltig()
    {
        var zwoelfEmoji = string.Concat(Enumerable.Repeat("\U0001F600", 12));

        var pruefung = Passwortregel.Pruefe(zwoelfEmoji);

        Assert.That(pruefung, Is.EqualTo(Passwortpruefung.Gueltig));
    }

    [Test]
    public void Wenn_das_passwort_128_emoji_hat_dann_ist_es_gueltig_und_mit_129_zu_lang()
    {
        var hundertachtundzwanzig = string.Concat(Enumerable.Repeat("\U0001F600", 128));
        var hundertneunundzwanzig = hundertachtundzwanzig + "\U0001F600";

        Assert.That(Passwortregel.Pruefe(hundertachtundzwanzig), Is.EqualTo(Passwortpruefung.Gueltig));
        Assert.That(Passwortregel.Pruefe(hundertneunundzwanzig), Is.EqualTo(Passwortpruefung.ZuLang));
    }

    [Test]
    public void Wenn_das_passwort_nur_aus_kleinbuchstaben_besteht_dann_ist_es_gueltig()
    {
        var pruefung = Passwortregel.Pruefe("aaaaaaaaaaaa");

        Assert.That(pruefung, Is.EqualTo(Passwortpruefung.Gueltig));
    }

    [Test]
    public void Wenn_die_grenzen_gelesen_werden_dann_sind_sie_12_und_128()
    {
        Assert.That(Passwortregel.MindestanzahlZeichen, Is.EqualTo(12));
        Assert.That(Passwortregel.HoechstanzahlZeichen, Is.EqualTo(128));
    }
}
