using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzer;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public class SuperadminFestlegenImBrowserTests
{
    private const string FehlschlagMeldung = "Das Festlegen hat nicht geklappt. Bitte erneut versuchen.";
    private static readonly int[] Breiten = [320, 375, 414, 768, 1280];

    [Test]
    public async Task Wenn_ein_mensch_die_startseite_auf_leerer_datenbank_oeffnet_dann_sieht_er_erst_den_ladetext_und_dann_nur_die_einrichtung()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        await using var seite = await einrichtung.WennEinMenschDieStartseiteOeffnetAsync(Seitenbreite.Breit);

        var freigabe = await seite.OeffneMitZurueckgehaltenerInstanzAsync();
        var ladetext = await seite.StatuszeileAsync();
        var eingabefelderBeimLaden = await seite.AnzahlSichtbarerEingabefelderAsync();
        var textBeimLaden = await seite.SichtbarerTextAsync();
        freigabe.SetResult();
        await seite.WarteAufZustandAsync("leer");

        Assert.That(ladetext, Is.EqualTo("kanbanE wird geladen …"), "D0003: der Start der Seite weiß noch nicht, ob die Einrichtung offen ist");
        Assert.That(eingabefelderBeimLaden, Is.EqualTo(0));
        Assert.That(textBeimLaden, Does.Not.Contain("Superadmin anlegen").And.Not.Contain("Die Instanz läuft"));

        var formular = await seite.FormularAsync();
        var text = await seite.SichtbarerTextAsync();
        Assert.That(formular.Anmeldename, Is.EqualTo("superadmin"));
        Assert.That(formular.AnmeldenameIstNurLesbar, Is.True);
        Assert.That(formular.TypPasswort, Is.EqualTo("password"));
        Assert.That(formular.TypWiederholung, Is.EqualTo("password"));
        Assert.That(text, Does.Contain("Erster Start").And.Contain("Superadmin anlegen").And.Contain("wartet auf Schritt 1"));
        Assert.That(text, Does.Not.Contain("Die Instanz läuft"));
        Assert.That(await seite.FokussiertesElementAsync(), Is.EqualTo("Passwort"));
        Assert.That(await seite.ChipDesSchritts2Async(), Is.EqualTo("wartet auf Schritt 1"));
        Assert.That(await seite.IstAnlegeknopfBeiOffenerTastaturErreichbarAsync(), Is.True);
        await PruefeOhneWaagrechtesScrollenAsync(seite);
        Assert.That(seite.Konsolenfehler, Is.Empty);
        Assert.That(seite.Einrichtungsanfragen, Is.EqualTo(0));
    }

    [TestCase(Ausfall.Serverfehler)]
    [TestCase(Ausfall.Netzfehler)]
    public async Task Wenn_die_instanz_beim_laden_ausfaellt_dann_steht_eine_meldung_mit_seite_neu_laden_ohne_formular(Ausfall ausfall)
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        await using var seite = await einrichtung.WennEinMenschDieStartseiteOeffnetAsync(Seitenbreite.Breit);

        await seite.OeffneMitAusfallDerInstanzAsync(ausfall);

        Assert.That(await seite.MeldungAsync(), Does.Contain("Die Einrichtung konnte nicht geladen werden."));
        Assert.That(await seite.AnzahlSichtbarerEingabefelderAsync(), Is.EqualTo(0));
        Assert.That(await seite.SichtbarerTextAsync(), Does.Not.Contain("Superadmin anlegen"));
        Assert.That(await seite.FokussiertesElementAsync(), Is.EqualTo("Seite neu laden"));
        await PruefeOhneWaagrechtesScrollenAsync(seite);

        await seite.HebeAbfangenAufAsync();
        await seite.KlickeSeiteNeuLadenAsync();

        Assert.That(await seite.ZustandAsync(), Is.EqualTo("leer"));
    }

    [Test]
    public async Task Wenn_ein_mensch_das_passwort_zweimal_eingibt_und_anlegt_dann_ist_er_angemeldet_auch_nach_dem_neuladen_und_es_ging_genau_eine_anfrage()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        await using var seite = await einrichtung.WennEinMenschDieStartseiteOeffnetAsync(Seitenbreite.Breit);
        await seite.OeffneAsync();
        await seite.GibPasswoerterEinAsync(SuperadminFestlegen.Beispielpasswort, SuperadminFestlegen.Beispielpasswort);
        await seite.HalteFestlegenAnAsync();

        await seite.KlickeSuperadminAnlegenAsync();
        await seite.WarteAufZustandAsync("sendet");
        var knopfWaehrendDerAnfrage = await seite.AnlegeknopfAsync();
        await seite.KlickeDoppeltUndDrueckeEnterAsync();
        seite.GibFestlegenFrei();
        await seite.WarteAufZustandAsync("erledigt");

        Assert.That(knopfWaehrendDerAnfrage, Is.EqualTo(new Knopfzustand("Wird festgelegt …", false, true)));
        Assert.That(seite.Einrichtungsanfragen, Is.EqualTo(1));
        Assert.That(await seite.StatuszeileAsync(), Is.EqualTo("Angemeldet als superadmin"));
        var sichtbarerText = await seite.SichtbarerTextAsync();
        Assert.That(sichtbarerText, Does.Contain("Passwort festgelegt").And.Contain("als nächstes"));
        Assert.That(sichtbarerText, Does.Not.Match("I\\d{4}"), "keine Kennung im sichtbaren Text");
        Assert.That(sichtbarerText, Does.Not.Contain("folgt mit"));
        Assert.That(await seite.ChipDesSchritts2Async(), Is.EqualTo("als nächstes"));
        Assert.That(await seite.FokussiertesElementAsync(), Is.EqualTo("Passwort festgelegt"));
        var cookie = await seite.SitzungscookieAsync();
        Assert.That(cookie, Is.Not.Null);
        Assert.That(cookie!.HttpOnly, Is.True);
        Assert.That(cookie.Secure, Is.True);
        Assert.That(cookie.SameSite, Is.EqualTo("Lax"));
        Assert.That(cookie.Pfad, Is.EqualTo("/"));
        await PruefeOhneWaagrechtesScrollenAsync(seite);

        await seite.NeuLadenAsync();

        Assert.That(await seite.ZustandAsync(), Is.EqualTo("angemeldet"));
        Assert.That(await seite.AnmeldenameInDerKopfzeileAsync(), Is.EqualTo("superadmin"));
        Assert.That(await seite.AnzahlSichtbarerEingabefelderAsync(), Is.EqualTo(0));
        Assert.That(await seite.SichtbarerTextAsync(), Does.Not.Contain("Superadmin anlegen").And.Not.Contain("Passwort wiederholen"));
        Assert.That(await seite.WerBinIchAnmeldenameAsync(), Is.EqualTo("superadmin"));
        Assert.That(await einrichtung.AnzahlSuperadminsAsync(), Is.EqualTo(1));
        Assert.That(seite.Einrichtungsanfragen, Is.EqualTo(1));
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    [TestCase("kurz-pferd1", "kurz-pferd1", "Passwort", "Zu kurz: 11 Zeichen. Nötig sind mindestens 12.", "zu-kurz")]
    [TestCase(Passwort129, Passwort129, "Passwort", "Zu lang: 129 Zeichen. Erlaubt sind höchstens 128.", "zu-lang")]
    [TestCase(ElfEmoji, ElfEmoji, "Passwort", "Zu kurz: 11 Zeichen. Nötig sind mindestens 12.", "zu-kurz")]
    [TestCase("korrekt-pferd-42", "korrekt-pferd-43", "Passwort wiederholen", "Die Eingaben stimmen nicht überein.", "ungleich")]
    public async Task Wenn_die_eingaben_die_regel_verletzen_dann_nennt_die_seite_den_grund_am_feld_ohne_anfrage_und_die_eingaben_bleiben(
        string passwort, string wiederholung, string fehlerhaftesFeld, string meldung, string zustand)
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        await using var seite = await einrichtung.WennEinMenschDieStartseiteOeffnetAsync(Seitenbreite.Breit);
        await seite.OeffneAsync();
        await seite.GibPasswoerterEinAsync(passwort, wiederholung);

        await seite.KlickeSuperadminAnlegenAsync();
        await seite.WarteAufZustandAsync(zustand);

        var anderesFeld = "Passwort wiederholen";
        if (fehlerhaftesFeld == anderesFeld)
        {
            anderesFeld = "Passwort";
        }

        var formular = await seite.FormularAsync();
        Assert.That(await seite.FeldmeldungAsync(fehlerhaftesFeld), Is.EqualTo(meldung));
        Assert.That(await seite.FeldmeldungAsync(anderesFeld), Is.Empty);
        Assert.That(await seite.FokussiertesElementAsync(), Is.EqualTo(fehlerhaftesFeld));
        Assert.That(formular.WertPasswort, Is.EqualTo(passwort));
        Assert.That(formular.WertWiederholung, Is.EqualTo(wiederholung));
        Assert.That(seite.Einrichtungsanfragen, Is.EqualTo(0));
        Assert.That(await einrichtung.WennDieInstanzNachDerEinrichtungGefragtWirdAsync(), Is.EqualTo("offen"));
        await PruefeOhneWaagrechtesScrollenAsync(seite);
    }

    [Test]
    public async Task Wenn_ein_anderer_die_instanz_schon_eingerichtet_hat_dann_meldet_die_seite_bereits_festgelegt_sperrt_die_felder_und_zeigt_nach_dem_neuladen_keine_einrichtung()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        await using var seite = await einrichtung.WennEinMenschDieStartseiteOeffnetAsync(Seitenbreite.Breit);
        await seite.OeffneAsync();
        var anderer = await einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync("anderes-passwort-99");
        await seite.GibPasswoerterEinAsync(SuperadminFestlegen.Beispielpasswort, SuperadminFestlegen.Beispielpasswort);

        await seite.KlickeSuperadminAnlegenAsync();
        await seite.WarteAufZustandAsync("bereits-festgelegt");

        var formular = await seite.FormularAsync();
        Assert.That(anderer.Status, Is.EqualTo(200));
        Assert.That(await seite.MeldungAsync(), Does.Contain("Der Superadmin ist bereits festgelegt."));
        Assert.That(formular.PasswortIstAktiv, Is.False);
        Assert.That(formular.WiederholungIstAktiv, Is.False);
        Assert.That((await seite.AnlegeknopfAsync()).IstAktiv, Is.False);
        Assert.That(await seite.FokussiertesElementAsync(), Is.EqualTo("Seite neu laden"));
        Assert.That(await seite.ChipDesSchritts2Async(), Is.EqualTo("folgt"));
        Assert.That(await seite.SitzungscookieAsync(), Is.Null);
        await PruefeOhneWaagrechtesScrollenAsync(seite);

        await seite.KlickeSeiteNeuLadenAsync();

        Assert.That(await seite.ZustandAsync(), Is.EqualTo("anmelden"), "R00005: ohne Sitzung führt jede Seite zur Anmeldung");
        Assert.That(await seite.SichtbarerTextAsync(), Does.Not.Contain("Superadmin anlegen").And.Not.Contain("Passwort wiederholen").And.Not.Contain("Die Instanz läuft"));
        Assert.That(await einrichtung.AnzahlSuperadminsAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_ein_mensch_passwort_anzeigen_waehlt_dann_wird_nur_dieses_feld_sichtbar_und_ein_zweiter_klick_verbirgt_es_wieder()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        await using var seite = await einrichtung.WennEinMenschDieStartseiteOeffnetAsync(Seitenbreite.Breit);
        await seite.OeffneAsync();
        await seite.GibPasswoerterEinAsync("korrekt-pferd-42", "korrekt-pferd-43");

        var verborgen = await seite.FormularAsync();
        await seite.KlickePasswortAnzeigenAsync("Passwort");
        var erstesSichtbar = await seite.FormularAsync();
        await seite.KlickePasswortAnzeigenAsync("Passwort wiederholen");
        var beideSichtbar = await seite.FormularAsync();
        await seite.KlickePasswortAnzeigenAsync("Passwort");
        var erstesWiederVerborgen = await seite.FormularAsync();

        Assert.That((verborgen.TypPasswort, verborgen.TypWiederholung), Is.EqualTo(("password", "password")));
        Assert.That((erstesSichtbar.TypPasswort, erstesSichtbar.TypWiederholung), Is.EqualTo(("text", "password")));
        Assert.That((beideSichtbar.TypPasswort, beideSichtbar.TypWiederholung), Is.EqualTo(("text", "text")));
        Assert.That((erstesWiederVerborgen.TypPasswort, erstesWiederVerborgen.TypWiederholung), Is.EqualTo(("password", "text")));
        Assert.That(erstesWiederVerborgen.WertPasswort, Is.EqualTo("korrekt-pferd-42"));
        Assert.That(erstesWiederVerborgen.WertWiederholung, Is.EqualTo("korrekt-pferd-43"));
    }

    [TestCase(Ausfall.FalscherInhaltstyp)]
    [TestCase(Ausfall.Serverfehler)]
    [TestCase(Ausfall.Netzfehler)]
    public async Task Wenn_das_festlegen_mit_415_5xx_oder_netzfehler_scheitert_dann_bleiben_die_eingaben_und_ein_erneuter_versuch_gelingt(Ausfall ausfall)
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        await using var seite = await einrichtung.WennEinMenschDieStartseiteOeffnetAsync(Seitenbreite.Breit);
        await seite.OeffneAsync();
        await seite.GibPasswoerterEinAsync(SuperadminFestlegen.Beispielpasswort, SuperadminFestlegen.Beispielpasswort);
        await seite.LasseFestlegenScheiternAsync(ausfall);

        await seite.KlickeSuperadminAnlegenAsync();
        await seite.WarteAufZustandAsync("fehlgeschlagen");

        var formular = await seite.FormularAsync();
        Assert.That(await seite.MeldungAsync(), Is.EqualTo(FehlschlagMeldung));
        Assert.That(await seite.FokussiertesElementAsync(), Is.EqualTo("Passwort"), "der Fokus kehrt nach der Antwort ins Formular zurück");
        Assert.That(formular.WertPasswort, Is.EqualTo(SuperadminFestlegen.Beispielpasswort));
        Assert.That(formular.WertWiederholung, Is.EqualTo(SuperadminFestlegen.Beispielpasswort));
        Assert.That(await seite.AnlegeknopfAsync(), Is.EqualTo(new Knopfzustand("Superadmin anlegen", true, false)));
        Assert.That(await einrichtung.WennDieInstanzNachDerEinrichtungGefragtWirdAsync(), Is.EqualTo("offen"));
        Assert.That(await einrichtung.AnzahlSuperadminsAsync(), Is.EqualTo(0));
        await PruefeOhneWaagrechtesScrollenAsync(seite);

        await seite.HebeAbfangenAufAsync();
        await seite.KlickeSuperadminAnlegenAsync();
        await seite.WarteAufZustandAsync("erledigt");

        Assert.That(await seite.StatuszeileAsync(), Is.EqualTo("Angemeldet als superadmin"));
        Assert.That(seite.Einrichtungsanfragen, Is.EqualTo(2));
    }

    private const string ElfEmoji = "\U0001F600\U0001F600\U0001F600\U0001F600\U0001F600\U0001F600\U0001F600\U0001F600\U0001F600\U0001F600\U0001F600";

    private const string Passwort129 = "xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx";

    private static async Task PruefeOhneWaagrechtesScrollenAsync(Einrichtungsseite seite)
    {
        var messungen = await seite.MissBreitenAsync(Breiten);
        foreach (var messung in messungen)
        {
            Assert.That(messung.OhneWaagrechtesScrollen, Is.True, messung.ToString());
        }

        await seite.MissBreitenAsync(1280);
    }
}
