using KanbanE.BL.Boards;

namespace KanbanE.BL.Tests.Boards;

[TestFixture]
public sealed class BoardtitelpruefungTests
{
    [TestCase("Entwicklung", "Entwicklung", "entwicklung")]
    [TestCase("Käse & Öl!", "Käse & Öl!", "kaese-oel")]
    [TestCase("  --A  B--  ", "--A  B--", "a-b")]
    [TestCase("ÜBUNG, STRAẞE!", "ÜBUNG, STRAẞE!", "uebung-strasse")]
    public void Wenn_der_Titel_gueltig_ist_dann_wird_die_Adresse_abgeleitet(string roh, string titel, string slug)
    {
        var ergebnis = Boardtitelpruefung.Pruefe(roh);

        Assert.That(ergebnis, Is.EqualTo(new Boardtitel(titel, slug)));
        Assert.That(((Boardtitel)ergebnis).Slug, Does.Match("^[a-z0-9](?:[a-z0-9-]{0,38}[a-z0-9])?$"));
    }

    [Test]
    public void Wenn_die_Kuerzung_auf_einem_Bindestrich_endet_dann_faellt_er_weg()
    {
        var rand = new string('a', 39);
        var titel = rand + " b";

        var ergebnis = Boardtitelpruefung.Pruefe(titel);

        Assert.That(ergebnis, Is.EqualTo(new Boardtitel(titel, rand)));
    }

    [TestCase("", Titelgrund.Leer)]
    [TestCase("   ", Titelgrund.Leer)]
    [TestCase("!!!", Titelgrund.OhneAdresse)]
    [TestCase("日本語", Titelgrund.OhneAdresse)]
    public void Wenn_der_Titel_ungueltig_ist_dann_liefert_die_Pruefung_den_Grund(string titel, Titelgrund grund)
    {
        var ergebnis = Boardtitelpruefung.Pruefe(titel);

        Assert.That(ergebnis, Is.EqualTo(new TitelUngueltig(grund)));
    }

    [Test]
    public void Wenn_der_Titel_Nicht_BMP_Zeichen_enthaelt_dann_zaehlt_er_Codepunkte()
    {
        const string zeichenAusErgaenzungsebene = "\U0001F6E0";
        var grenzwert = "A" + string.Concat(Enumerable.Repeat(zeichenAusErgaenzungsebene, 99));

        var gueltig = Boardtitelpruefung.Pruefe($" {grenzwert} ");
        var zuLang = Boardtitelpruefung.Pruefe(grenzwert + zeichenAusErgaenzungsebene);

        Assert.That(gueltig, Is.EqualTo(new Boardtitel(grenzwert, "a")));
        Assert.That(zuLang, Is.EqualTo(new TitelUngueltig(Titelgrund.ZuLang)));
    }
}
