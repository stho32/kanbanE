using KanbanE.BL.Benutzer.Anlegen;

namespace KanbanE.BL.Tests.Benutzer.Anlegen;

[TestFixture]
public class BenutzerangabenregelTests
{
    private const string Passwort = "Startpasswort-2026";

    [Test]
    public void Wenn_jb_mit_kuerzel_jb_und_umrandetem_namen_kommt_dann_sind_die_angaben_gueltig_mit_getrimmtem_namen()
    {
        var pruefung = Benutzerangabenregel.Pruefe(new Benutzerrohangaben("jb", "jb", "  Jonas Bauer  ", Passwort));

        Assert.That(pruefung.Fehlercode, Is.Null);
        Assert.That(pruefung.Angaben, Is.EqualTo(new Benutzerangaben("jb", "jb", "Jonas Bauer")));
    }

    [TestCase("j")]
    [TestCase("jb")]
    [TestCase("superadmin")]
    [TestCase("Jonas.Bauer")]
    [TestCase("j_b-2")]
    [TestCase("JB")]
    public void Wenn_der_anmeldename_ascii_mit_alphanumerischem_rand_ist_dann_ist_er_gueltig(string anmeldename)
    {
        var pruefung = Benutzerangabenregel.Pruefe(new Benutzerrohangaben(anmeldename, "jb", "Jonas Bauer", Passwort));

        Assert.That(pruefung.Fehlercode, Is.Null);
    }

    [Test]
    public void Wenn_der_anmeldename_64_zeichen_hat_dann_ist_er_gueltig_und_mit_65_nicht()
    {
        var mit64 = Benutzerangabenregel.Pruefe(new Benutzerrohangaben(new string('a', 64), "jb", "Jonas Bauer", Passwort));
        var mit65 = Benutzerangabenregel.Pruefe(new Benutzerrohangaben(new string('a', 65), "jb", "Jonas Bauer", Passwort));

        Assert.That(mit64.Fehlercode, Is.Null);
        Assert.That(mit65.Fehlercode, Is.EqualTo("anmeldename.ungueltig"));
    }

    [TestCase("")]
    [TestCase("müller")]
    [TestCase("j b")]
    [TestCase(".jb")]
    [TestCase("jb-")]
    [TestCase("jb\n")]
    [TestCase("strauß")]
    [TestCase("jb@example")]
    public void Wenn_der_anmeldename_leer_mit_umlaut_leerraum_oder_falschem_rand_ist_dann_anmeldename_ungueltig(string anmeldename)
    {
        var pruefung = Benutzerangabenregel.Pruefe(new Benutzerrohangaben(anmeldename, "jb", "Jonas Bauer", Passwort));

        Assert.That(pruefung.Fehlercode, Is.EqualTo("anmeldename.ungueltig"));
        Assert.That(pruefung.Angaben, Is.Null);
    }

    [TestCase("abcdefghi")]
    [TestCase("JB")]
    [TestCase("j b")]
    [TestCase("ä1")]
    [TestCase("")]
    public void Wenn_das_kuerzel_der_form_nach_falsch_ist_dann_kuerzel_ungueltig(string kuerzel)
    {
        var pruefung = Benutzerangabenregel.Pruefe(new Benutzerrohangaben("jb", kuerzel, "Jonas Bauer", Passwort));

        Assert.That(pruefung.Fehlercode, Is.EqualTo("kuerzel.ungueltig"));
    }

    [Test]
    public void Wenn_der_name_200_utf16_einheiten_hat_auch_mit_zwei_zeichen_ausserhalb_der_basisebene_dann_gueltig_und_mit_201_nicht()
    {
        var mit200 = new string('a', 196) + "\U0001D11E\U0001D11E";
        var nur200a = new string('a', 200);

        var gueltig = Benutzerangabenregel.Pruefe(new Benutzerrohangaben("jb", "jb", mit200, Passwort));
        var gueltigOhneSurrogate = Benutzerangabenregel.Pruefe(new Benutzerrohangaben("jb", "jb", nur200a, Passwort));
        var zuLang = Benutzerangabenregel.Pruefe(new Benutzerrohangaben("jb", "jb", mit200 + "a", Passwort));

        Assert.That(mit200, Has.Length.EqualTo(200));
        Assert.That(gueltig.Angaben?.Name, Is.EqualTo(mit200));
        Assert.That(gueltigOhneSurrogate.Fehlercode, Is.Null);
        Assert.That(zuLang.Fehlercode, Is.EqualTo("name.ungueltig"));
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase("\t\n")]
    [TestCase("Jonas\u0007Bauer")]
    [TestCase("Jonas\nBauer")]
    public void Wenn_der_name_nach_dem_trimmen_leer_ist_oder_steuerzeichen_traegt_dann_name_ungueltig(string name)
    {
        var pruefung = Benutzerangabenregel.Pruefe(new Benutzerrohangaben("jb", "jb", name, Passwort));

        Assert.That(pruefung.Fehlercode, Is.EqualTo("name.ungueltig"));
    }

    [Test]
    public void Wenn_der_name_mit_leerraum_auf_201_einheiten_kommt_aber_getrimmt_200_hat_dann_ist_er_gueltig()
    {
        var pruefung = Benutzerangabenregel.Pruefe(new Benutzerrohangaben("jb", "jb", " " + new string('a', 200) + " ", Passwort));

        Assert.That(pruefung.Angaben?.Name, Is.EqualTo(new string('a', 200)));
    }

    [TestCase(11, "passwort.zu-kurz")]
    [TestCase(12, null)]
    [TestCase(128, null)]
    [TestCase(129, "passwort.zu-lang")]
    public void Wenn_das_passwort_n_codepunkte_hat_dann_gilt_die_passwortregel(int anzahl, string? erwartet)
    {
        var pruefung = Benutzerangabenregel.Pruefe(new Benutzerrohangaben("jb", "jb", "Jonas Bauer", new string('p', anzahl)));

        Assert.That(pruefung.Fehlercode, Is.EqualTo(erwartet));
    }

    [TestCase("müller", "JB", "   ", "kurz", "anmeldename.ungueltig")]
    [TestCase("jb", "JB", "   ", "kurz", "kuerzel.ungueltig")]
    [TestCase("jb", "jb", "   ", "kurz", "name.ungueltig")]
    [TestCase("jb", "jb", "Jonas Bauer", "kurz", "passwort.zu-kurz")]
    public void Wenn_mehrere_felder_falsch_sind_dann_nennt_die_pruefung_den_ersten_in_der_reihenfolge_anmeldename_kuerzel_name_passwort(string anmeldename, string kuerzel, string name, string passwort, string erwartet)
    {
        var pruefung = Benutzerangabenregel.Pruefe(new Benutzerrohangaben(anmeldename, kuerzel, name, passwort));

        Assert.That(pruefung.Fehlercode, Is.EqualTo(erwartet));
    }

    [Test]
    public void Wenn_die_rohangaben_als_text_ausgegeben_werden_dann_steht_das_passwort_nicht_darin()
    {
        var text = new Benutzerrohangaben("jb", "jb", "Jonas Bauer", "Marke-7f3a-Passwort").ToString();

        Assert.That(text, Does.Contain("jb"), "Positivkontrolle: die Kennung steht im Text");
        Assert.That(text, Does.Not.Contain("Marke-7f3a-Passwort"));
    }
}
