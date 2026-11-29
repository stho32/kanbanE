using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzer;

[TestFixture]
[Category("Akzeptanz")]
public class BenutzerAnlegenTests
{
    private const string Marke = "Marke-7f3a-Passwort";
    private const string AnmeldenameMarke = "markeanmeldename5d2c";
    private const string PasswortMarke = "Marke-Erstpasswort-9e41";
    private const string CookieMarke = "UngueltigerCookieWert-Marke-77b1";

    [Test]
    public async Task Wenn_der_superadmin_jb_anlegt_dann_201_mit_genau_den_vier_feldern_und_jb_meldet_sich_an_und_wer_nennt_jb_mit_kuerzel_jb()
    {
        await using var anlegen = await BenutzerAnlegen.GegebenDerAngemeldeteSuperadminUndMiAsync();

        var antwort = await anlegen.WennDerSuperadminJbAnlegtAsync();
        var anmeldung = await anlegen.WennSichEinBenutzerAnmeldetAsync(BenutzerAnlegen.Jb, BenutzerAnlegen.PasswortVonJb);
        var wer = await anlegen.WerBinIchAsync(SuperadminFestlegen.SitzungscookieAus(anmeldung));

        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        Assert.That(BenutzerAnlegen.FeldnamenAus(antwort), Is.EquivalentTo(new[] { "anmeldename", "kuerzel", "name", "art" }));
        Assert.That(new[] { "anmeldename", "kuerzel", "name", "art" }.Select(feld => BenutzerAnlegen.TextfeldAus(antwort, feld)), Is.EqualTo(new[] { "jb", "jb", "Jonas Bauer", "human" }));
        Assert.That(antwort.Kopfzeilen, Has.None.StartWith("location:"));
        Assert.That(antwort.Kopfzeilen, Has.Some.StartWith("content-type:"), "Positivkontrolle: die Köpfe wurden gelesen");
        Assert.That(anmeldung.Status, Is.EqualTo(200), anmeldung.Inhalt);
        Assert.That(wer.Status, Is.EqualTo(200), wer.Inhalt);
        Assert.That(BenutzerAnlegen.TextfeldAus(wer, "anmeldename"), Is.EqualTo("jb"));
        Assert.That(BenutzerAnlegen.TextfeldAus(wer, "kuerzel"), Is.EqualTo("jb"));
    }

    [Test]
    public async Task Wenn_der_superadmin_jb_angelegt_hat_dann_gibt_es_genau_eine_person_jb_der_art_mensch_und_einen_benutzer_jb_der_sein_passwort_ersetzen_muss()
    {
        await using var anlegen = await BenutzerAnlegen.GegebenDerAngemeldeteSuperadminUndMiAsync();
        var personenVorher = await anlegen.PersonenMitKuerzelAsync(BenutzerAnlegen.Jb);

        var antwort = await anlegen.WennDerSuperadminJbAnlegtAsync();

        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        Assert.That(personenVorher, Is.Empty);
        Assert.That(await anlegen.PersonenMitKuerzelAsync(BenutzerAnlegen.Jb), Is.EqualTo(new[] { new Personenzeile("jb", "Jonas Bauer", 1, BenutzerAnlegen.Superadmin) }));
        Assert.That(await anlegen.BenutzerMitAnmeldenameAsync(BenutzerAnlegen.Jb), Is.EqualTo(new[] { new Benutzerzeile("jb", "jb", false, true, BenutzerAnlegen.Superadmin) }));
    }

    [Test]
    public async Task Wenn_kanbanE_auf_einer_datenbank_vor_den_personen_startet_dann_ist_der_superadmin_die_person_sa_und_meldet_sich_mit_seinem_passwort_an()
    {
        await using var anlegen = await BenutzerAnlegen.GegebenEineDatenbankVorDenPersonenMitEingerichtetemSuperadminAsync();

        var anmeldung = await anlegen.WennSichEinBenutzerAnmeldetAsync(BenutzerAnlegen.Superadmin, SuperadminFestlegen.Beispielpasswort);
        var wer = await anlegen.WerBinIchAsync(SuperadminFestlegen.SitzungscookieAus(anmeldung));

        Assert.That(anmeldung.Status, Is.EqualTo(200), anmeldung.Inhalt);
        Assert.That(BenutzerAnlegen.TextfeldAus(wer, "kuerzel"), Is.EqualTo("sa"));
        Assert.That(await anlegen.PersonenMitKuerzelAsync("sa"), Is.EqualTo(new[] { new Personenzeile("sa", "Superadmin", 1, null) }));
        var spalten = await anlegen.SpaltenDerBenutzerAsync();
        Assert.That(spalten, Does.Contain("PersonId"), "Positivkontrolle: die Spalten wurden gelesen");
        Assert.That(spalten, Does.Not.Contain("Kuerzel").And.Not.Contain("Name"));
    }

    [Test]
    public async Task Wenn_kuerzel_oder_anmeldename_schon_vergeben_sind_dann_409_mit_dem_richtigen_code_und_es_entsteht_nichts()
    {
        await using var anlegen = await BenutzerAnlegen.GegebenDerAngemeldeteSuperadminUndMiAsync();
        var jb = await anlegen.WennDerSuperadminJbAnlegtAsync();

        var gleichesKuerzel = await anlegen.WennDerSuperadminAnlegtAsync("jonas", "jb", "Jonas Berger", BenutzerAnlegen.PasswortVonJb);
        var gleicherAnmeldename = await anlegen.WennDerSuperadminAnlegtAsync("JB", "jb2", "Jonas Berger", BenutzerAnlegen.PasswortVonJb);
        var beidesVergeben = await anlegen.WennDerSuperadminAnlegtAsync("JB", "jb", "Jonas Berger", BenutzerAnlegen.PasswortVonJb);

        Assert.That(jb.Status, Is.EqualTo(201), jb.Inhalt);
        Assert.That((gleichesKuerzel.Status, BenutzerAnlegen.FehlercodeAus(gleichesKuerzel)), Is.EqualTo((409, "benutzer.kuerzel-vergeben")));
        Assert.That((gleicherAnmeldename.Status, BenutzerAnlegen.FehlercodeAus(gleicherAnmeldename)), Is.EqualTo((409, "benutzer.anmeldename-vergeben")));
        Assert.That((beidesVergeben.Status, BenutzerAnlegen.FehlercodeAus(beidesVergeben)), Is.EqualTo((409, "benutzer.kuerzel-vergeben")));
        Assert.That(await anlegen.BenutzerMitAnmeldenameAsync("jb"), Has.Count.EqualTo(1));
        Assert.That(await anlegen.PersonenMitKuerzelAsync("jb"), Has.Count.EqualTo(1));
        Assert.That(await anlegen.BenutzerMitAnmeldenameAsync("jonas"), Is.Empty);
        Assert.That(await anlegen.PersonenMitKuerzelAsync("jb2"), Is.Empty);
        var ohneKonflikt = await anlegen.WennDerSuperadminAnlegtAsync("jonas", "jb2", "Jonas Berger", BenutzerAnlegen.PasswortVonJb);
        Assert.That(ohneKonflikt.Status, Is.EqualTo(201), "Positivkontrolle: dasselbe Anlegen ohne Konflikt gelingt");
    }

    [Test]
    public async Task Wenn_ohne_sitzung_oder_als_mi_angelegt_werden_soll_dann_401_bzw_403_auch_bei_1_mib_gestueckelt_und_es_entsteht_kein_jb()
    {
        await using var anlegen = await BenutzerAnlegen.GegebenDerAngemeldeteSuperadminUndMiAsync();
        var grosserKoerper = BenutzerAnlegen.AngabenAlsJson("jb", "jb", new string('x', 1024 * 1024), BenutzerAnlegen.PasswortVonJb);

        var ohneSitzung = await anlegen.WennOhneSitzungJbAngelegtWerdenSollAsync();
        var alsMi = await anlegen.WennMiJbAnlegenWillAsync();
        var alsMiMitGrossemKoerper = await anlegen.WennMiDenKoerperSendetAsync("application/json", grosserKoerper, gestueckelt: true);

        Assert.That((ohneSitzung.Status, BenutzerAnlegen.FehlercodeAus(ohneSitzung)), Is.EqualTo((401, "anmeldung.erforderlich")));
        Assert.That((alsMi.Status, BenutzerAnlegen.FehlercodeAus(alsMi)), Is.EqualTo((403, "recht.fehlt")));
        Assert.That((alsMiMitGrossemKoerper.Status, BenutzerAnlegen.FehlercodeAus(alsMiMitGrossemKoerper)), Is.EqualTo((403, "recht.fehlt")));
        Assert.That(await anlegen.BenutzerMitAnmeldenameAsync("jb"), Is.Empty);
        Assert.That(await anlegen.PersonenMitKuerzelAsync("jb"), Is.Empty);
        var alsSuperadmin = await anlegen.WennDerSuperadminJbAnlegtAsync();
        Assert.That(alsSuperadmin.Status, Is.EqualTo(201), "Positivkontrolle: dieselben Angaben legt der Superadmin an");
    }

    [Test]
    public async Task Wenn_ein_feld_der_form_nach_falsch_ist_dann_400_mit_dem_ersten_fehler_und_die_grenzwerte_werden_angelegt()
    {
        await using var anlegen = await BenutzerAnlegen.GegebenDerAngemeldeteSuperadminUndMiAsync();
        var benutzerVorher = await anlegen.AnzahlBenutzerAsync();
        var personenVorher = await anlegen.AnzahlPersonenAsync();
        var passwort = BenutzerAnlegen.PasswortVonJb;
        var nameMit200Einheiten = new string('a', 196) + "𝄞𝄞";

        var abweisungen = new[]
        {
            (await anlegen.WennDerSuperadminAnlegtAsync("jb", "JB", "Jonas Bauer", passwort), "kuerzel.ungueltig"),
            (await anlegen.WennDerSuperadminAnlegtAsync("müller", "mu", "Jonas Bauer", passwort), "anmeldename.ungueltig"),
            (await anlegen.WennDerSuperadminAnlegtAsync("jb", "jb", "   ", passwort), "name.ungueltig"),
            (await anlegen.WennDerSuperadminAnlegtAsync("jb", "jb", "Jonas Bauer", "elf-zeichen"), "passwort.zu-kurz"),
            (await anlegen.WennDerSuperadminAnlegtAsync("müller", "JB", "Jonas Bauer", passwort), "anmeldename.ungueltig"),
            (await anlegen.WennDerSuperadminAnlegtAsync("jb", "abcdefghi", "Jonas Bauer", passwort), "kuerzel.ungueltig"),
            (await anlegen.WennDerSuperadminAnlegtAsync(new string('a', 65), "jb", "Jonas Bauer", passwort), "anmeldename.ungueltig"),
            (await anlegen.WennDerSuperadminAnlegtAsync("jb", "jb", nameMit200Einheiten + "a", passwort), "name.ungueltig")
        };
        var benutzerNachAbweisungen = await anlegen.AnzahlBenutzerAsync();
        var personenNachAbweisungen = await anlegen.AnzahlPersonenAsync();
        var grenzwerte = await anlegen.WennDerSuperadminAnlegtAsync(new string('a', 64), "abcdefgh", nameMit200Einheiten, "zwoelf-zeich");

        foreach (var (antwort, code) in abweisungen)
        {
            Assert.That((antwort.Status, BenutzerAnlegen.FehlercodeAus(antwort)), Is.EqualTo((400, code)));
        }

        Assert.That(benutzerNachAbweisungen, Is.EqualTo(benutzerVorher));
        Assert.That(personenNachAbweisungen, Is.EqualTo(personenVorher));
        Assert.That(grenzwerte.Status, Is.EqualTo(201), grenzwerte.Inhalt);
        Assert.That(BenutzerAnlegen.TextfeldAus(grenzwerte, "name"), Is.EqualTo(nameMit200Einheiten));
        Assert.That(await anlegen.PersonenMitKuerzelAsync("abcdefgh"), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Wenn_der_koerper_zu_gross_kein_json_oder_ohne_passwort_ist_dann_413_415_bzw_400_und_es_entsteht_kein_benutzer()
    {
        await using var anlegen = await BenutzerAnlegen.GegebenDerAngemeldeteSuperadminUndMiAsync();
        var benutzerVorher = await anlegen.AnzahlBenutzerAsync();
        var gueltig = BenutzerAnlegen.AngabenAlsJson("jb", "jb", "Jonas Bauer", BenutzerAnlegen.PasswortVonJb);
        var zuGross = KoerperMitGenauBytes(16 * 1024 + 1);

        var antwortZuGross = await anlegen.WennDerSuperadminDenKoerperSendetAsync("application/json", zuGross);
        var antwortKeinJson = await anlegen.WennDerSuperadminDenKoerperSendetAsync("text/plain", gueltig);
        var antwortOhnePasswort = await anlegen.WennDerSuperadminDenKoerperSendetAsync("application/json", "{\"anmeldename\":\"jb\",\"kuerzel\":\"jb\",\"name\":\"Jonas Bauer\"}");

        Assert.That(System.Text.Encoding.UTF8.GetByteCount(zuGross), Is.EqualTo(16385));
        Assert.That((antwortZuGross.Status, BenutzerAnlegen.FehlercodeAus(antwortZuGross)), Is.EqualTo((413, "anfrage.zu-gross")));
        Assert.That((antwortKeinJson.Status, BenutzerAnlegen.FehlercodeAus(antwortKeinJson)), Is.EqualTo((415, "anfrage.kein-json")));
        Assert.That((antwortOhnePasswort.Status, BenutzerAnlegen.FehlercodeAus(antwortOhnePasswort)), Is.EqualTo((400, "anfrage.ungueltig")));
        Assert.That(await anlegen.AnzahlBenutzerAsync(), Is.EqualTo(benutzerVorher));
        var richtig = await anlegen.WennDerSuperadminDenKoerperSendetAsync("application/json", gueltig);
        Assert.That(richtig.Status, Is.EqualTo(201), "Positivkontrolle: derselbe Körper als JSON legt an");
    }

    [Test]
    public async Task Wenn_jb_mit_der_marke_angelegt_und_danach_doppelt_und_als_mi_versucht_wird_dann_steht_die_marke_nirgends_und_das_protokoll_nennt_nur_kennungen()
    {
        await using var anlegen = await BenutzerAnlegen.GegebenDerAngemeldeteSuperadminUndMiAsync();

        var angelegt = await anlegen.WennDerSuperadminJbAnlegtAsync(Marke);
        var doppelt = await anlegen.WennDerSuperadminJbAnlegtAsync(Marke);
        var alsMi = await anlegen.WennMiJbAnlegenWillAsync(Marke);
        var zeilenStehen = await anlegen.ProtokollEnthaeltBinnenSekundenAsync(zeile => zeile.Ereignis == "benutzer.anlegen-abgewiesen" && zeile.Text("grund") == "kein-recht", 10);

        Assert.That((angelegt.Status, doppelt.Status, alsMi.Status), Is.EqualTo((201, 409, 403)));
        Assert.That(zeilenStehen, Is.True);
        Assert.That(anlegen.AlleGesendetenInhalte.Count(inhalt => inhalt.Contains(Marke, StringComparison.Ordinal)), Is.EqualTo(3), "Positivkontrolle: die Marke steht im gesendeten Körper");
        Assert.That(anlegen.AlleAntworten.Where(antwort => antwort.Inhalt.Contains(Marke, StringComparison.Ordinal)), Is.Empty);
        var protokoll = anlegen.Konsolenprotokoll();
        Assert.That(anlegen.Konsolenausgabe().Where(zeile => zeile.Contains(Marke, StringComparison.Ordinal)), Is.Empty);
        var angelegtZeilen = protokoll.Where(zeile => zeile.Ereignis == "benutzer.angelegt").ToList();
        Assert.That(angelegtZeilen.Select(zeile => zeile.Text("kuerzel")), Is.EqualTo(new[] { "jb" }));
        var abweisungen = protokoll.Where(zeile => zeile.Ereignis == "benutzer.anlegen-abgewiesen").ToList();
        Assert.That(abweisungen.Select(zeile => zeile.Text("grund")), Is.EqualTo(new[] { "kuerzel-vergeben", "kein-recht" }));
        Assert.That(abweisungen.Where(zeile => zeile.Hat("kuerzel") || zeile.Hat("anmeldename") || zeile.Hat("name") || zeile.Hat("passwort")), Is.Empty);
        var anfragen = protokoll.Where(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Text("pfad") == "/api/benutzer").ToList();
        Assert.That(anfragen.Select(zeile => (zeile.Zahl("status"), zeile.Text("grund"))), Is.EqualTo(new[] { ((int?)409, "benutzer.kuerzel-vergeben"), (403, "recht.fehlt") }));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_ohne_oder_mit_ungueltiger_sitzung_angelegt_werden_soll_dann_401_eine_zeile_anfrage_abgewiesen_ohne_marken_und_es_entsteht_nichts(bool mitUngueltigemCookie)
    {
        await using var anlegen = await BenutzerAnlegen.GegebenDerAngemeldeteSuperadminUndMiAsync();
        var cookie = mitUngueltigemCookie ? "__Host-kanbanE-sitzung=" + CookieMarke : null;
        var benutzerVorher = await anlegen.AnzahlBenutzerAsync();
        var personenVorher = await anlegen.AnzahlPersonenAsync();

        var antwort = await anlegen.WennMitCookieAngelegtWerdenSollAsync(cookie, AnmeldenameMarke, "mkz", "Marken Name", PasswortMarke);
        var gezaehlt = await anlegen.ProtokollEnthaeltBinnenSekundenAsync(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Text("pfad") == "/api/benutzer", 10);

        Assert.That((antwort.Status, BenutzerAnlegen.FehlercodeAus(antwort)), Is.EqualTo((401, "anmeldung.erforderlich")));
        Assert.That(gezaehlt, Is.True, "die Zeile anfrage.abgewiesen steht");
        Assert.That(await anlegen.AnzahlBenutzerAsync(), Is.EqualTo(benutzerVorher));
        Assert.That(await anlegen.AnzahlPersonenAsync(), Is.EqualTo(personenVorher));
        var zeilen = anlegen.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Text("pfad") == "/api/benutzer").ToList();
        Assert.That(zeilen, Has.Count.EqualTo(1));
        Assert.That((zeilen[0].Zahl("status"), zeilen[0].Text("grund")), Is.EqualTo(((int?)401, "anmeldung.erforderlich")));
        Assert.That(anlegen.Konsolenausgabe().Where(zeile => zeile.Contains(AnmeldenameMarke) || zeile.Contains(PasswortMarke) || zeile.Contains(CookieMarke)), Is.Empty);
        var alsSuperadmin = await anlegen.WennMitCookieAngelegtWerdenSollAsync(anlegen.CookieDesSuperadmins, AnmeldenameMarke, "mkz", "Marken Name", PasswortMarke);
        Assert.That(alsSuperadmin.Status, Is.EqualTo(201), "Positivkontrolle: derselbe Körper mit Superadmin-Sitzung legt an");
        var angelegt = await anlegen.ProtokollEnthaeltBinnenSekundenAsync(zeile => zeile.Ereignis == "benutzer.angelegt" && zeile.Text("kuerzel") == "mkz", 10);
        Assert.That(angelegt, Is.True, "Positivkontrolle: benutzer.angelegt steht im Protokoll");
    }

    private static string KoerperMitGenauBytes(int anzahlBytes)
    {
        var rahmen = BenutzerAnlegen.AngabenAlsJson("jb", "jb", "", BenutzerAnlegen.PasswortVonJb);
        var fuellung = new string('x', anzahlBytes - System.Text.Encoding.UTF8.GetByteCount(rahmen));
        return BenutzerAnlegen.AngabenAlsJson("jb", "jb", fuellung, BenutzerAnlegen.PasswortVonJb);
    }
}
