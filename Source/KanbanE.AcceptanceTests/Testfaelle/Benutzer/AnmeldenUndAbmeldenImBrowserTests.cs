using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzer;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public class AnmeldenUndAbmeldenImBrowserTests
{
    private const string Fehlschlag = "Anmeldung fehlgeschlagen.";
    private const string Abmeldefehler = "Abmelden hat nicht geklappt. Deine Sitzung ist möglicherweise noch aktiv.";
    private const string Startseitentext = "Die Instanz läuft";
    private const string Board = "#/boards/entwicklung";

    [Test]
    public async Task Wenn_mi_sich_im_browser_anmeldet_dann_sieht_er_die_startseite_mit_seinem_namen_auch_nach_dem_neuladen()
    {
        await using var anmelden = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        await using var seite = await anmelden.WennEinMenschDieOberflaecheOeffnetAsync("/");
        var zustandVorher = await seite.ZustandAsync();
        var textVorher = await seite.SichtbarerTextAsync();
        var titelVorher = await seite.TitelAsync();
        var fokusVorher = await seite.FokussiertesElementAsync();

        await seite.MeldeAnAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi);

        Assert.That(zustandVorher, Is.EqualTo("anmelden"));
        Assert.That(textVorher, Does.Contain("Passwort vergessen? Der Superadmin setzt dir ein neues.").And.Not.Contain(Startseitentext));
        Assert.That(titelVorher, Is.EqualTo("kanbanE – Anmelden"));
        Assert.That(fokusVorher, Is.EqualTo("Anmeldename"));
        Assert.That(await seite.ZustandAsync(), Is.EqualTo("angemeldet"));
        Assert.That(await seite.AnmeldenameInDerKopfzeileAsync(), Is.EqualTo("mi"));
        Assert.That(await seite.SichtbarerTextAsync(), Does.Contain(Startseitentext));
        Assert.That((await seite.FormularAsync()).IstSichtbar, Is.False);
        Assert.That(seite.Anmeldeanfragen, Is.EqualTo(1));
        await PruefeOhneWaagrechtesScrollenAsync(seite);

        await seite.NeuLadenAsync();

        Assert.That(await seite.ZustandAsync(), Is.EqualTo("angemeldet"));
        Assert.That(await seite.AnmeldenameInDerKopfzeileAsync(), Is.EqualTo("mi"));
        Assert.That(await seite.SichtbarerTextAsync(), Does.Contain(Startseitentext));
        Assert.That(await seite.TitelAsync(), Is.EqualTo("kanbanE"));
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    [TestCase("mi", "mi-passwort-0816")]
    [TestCase("xy", "mi-passwort-0815")]
    public async Task Wenn_ein_mensch_falsches_passwort_oder_unbekannten_namen_eingibt_dann_dieselbe_meldung_name_bleibt_passwort_leer(string anmeldename, string passwort)
    {
        await using var anmelden = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        await using var seite = await anmelden.WennEinMenschDieOberflaecheOeffnetAsync("/");

        await seite.MeldeAnAsync(anmeldename, passwort);

        var formular = await seite.FormularAsync();
        Assert.That(await seite.ZustandAsync(), Is.EqualTo("anmelden-fehlgeschlagen"));
        Assert.That(await seite.WarnmeldungAsync(), Is.EqualTo(Fehlschlag));
        Assert.That(formular.Anmeldename, Is.EqualTo(anmeldename));
        Assert.That(formular.Passwort, Is.Empty);
        Assert.That(formular.IstSichtbar, Is.True);
        Assert.That(await seite.FokussiertesElementAsync(), Is.EqualTo("Passwort"));
        Assert.That(await seite.AnmeldenameInDerKopfzeileAsync(), Is.Empty);
        Assert.That(await seite.SichtbarerTextAsync(), Does.Not.Contain(Startseitentext));
        Assert.That(await seite.SitzungscookieAsync(), Is.Null);
        Assert.That(await seite.WerBinIchStatusAsync(), Is.EqualTo(401));
        await PruefeOhneWaagrechtesScrollenAsync(seite);

        await seite.MeldeAnAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi);

        Assert.That(await seite.ZustandAsync(), Is.EqualTo("angemeldet"), "Positivkontrolle: dieselbe Seite meldet mit dem richtigen Passwort an");
    }

    [TestCase(Ausfall.Netzfehler)]
    [TestCase(Ausfall.Serverfehler)]
    public async Task Wenn_das_abmelden_scheitert_dann_bleibt_die_seite_mit_mi_und_erst_204_meldet_abgemeldet(Ausfall ausfall)
    {
        await using var anmelden = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        await using var seite = await anmelden.WennEinMenschDieOberflaecheOeffnetAsync("/");
        await seite.MeldeAnAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi);
        await seite.LasseAbmeldenScheiternAsync(ausfall);

        await seite.MeldeAbAsync();

        Assert.That(await seite.ZustandAsync(), Is.EqualTo("abmelden-fehlgeschlagen"));
        Assert.That(await seite.WarnmeldungAsync(), Does.StartWith(Abmeldefehler));
        Assert.That(await seite.SichtbarerTextAsync(), Does.Not.Contain("Abgemeldet.").And.Contain(Startseitentext));
        Assert.That(await seite.AnmeldenameInDerKopfzeileAsync(), Is.EqualTo("mi"));
        Assert.That(await seite.FokussiertesElementAsync(), Is.EqualTo("Erneut versuchen"));
        Assert.That(await seite.IstAbmeldenBedienbarAsync(), Is.True);
        Assert.That(await seite.WerBinIchStatusAsync(), Is.EqualTo(200));
        Assert.That(seite.Abmeldeanfragen, Is.EqualTo(1));
        await PruefeOhneWaagrechtesScrollenAsync(seite);

        await seite.NeuLadenAsync();

        Assert.That(await seite.ZustandAsync(), Is.EqualTo("angemeldet"));
        Assert.That(await seite.AnmeldenameInDerKopfzeileAsync(), Is.EqualTo("mi"));

        await seite.MeldeAbAsync();
        Assert.That(await seite.ZustandAsync(), Is.EqualTo("abmelden-fehlgeschlagen"));
        await seite.HebeAbfangenAufAsync();
        await seite.KlickeErneutVersuchenAsync();

        Assert.That(await seite.ZustandAsync(), Is.EqualTo("abgemeldet"));
        Assert.That(await seite.StatusmeldungAsync(), Does.StartWith("Abgemeldet."));
        Assert.That(await seite.WarnmeldungAsync(), Is.Empty);
        Assert.That(await seite.AnmeldenameInDerKopfzeileAsync(), Is.Empty);
        Assert.That(await seite.SichtbarerTextAsync(), Does.Not.Contain(Startseitentext));
        Assert.That(await seite.WerBinIchStatusAsync(), Is.EqualTo(401));
        Assert.That(seite.Abmeldeanfragen, Is.EqualTo(3));
    }

    [Test]
    public async Task Wenn_mi_sich_auf_dem_board_abmeldet_dann_fuehren_zurueck_startseite_und_board_zur_anmeldung_und_die_anmeldung_kehrt_zum_board_zurueck()
    {
        await using var anmelden = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        await using var seite = await anmelden.WennEinMenschDieOberflaecheOeffnetAsync("/");
        await seite.MeldeAnAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi);
        await seite.OeffneAsync("/" + Board);
        Assert.That(await seite.ZustandAsync(), Is.EqualTo("angemeldet"));

        await seite.MeldeAbAsync();

        Assert.That(await seite.ZustandAsync(), Is.EqualTo("abgemeldet"));
        Assert.That(await seite.StatusmeldungAsync(), Does.StartWith("Abgemeldet."));
        Assert.That(await seite.FokussiertesElementAsync(), Is.EqualTo("Anmeldename"));
        Assert.That(await seite.SitzungscookieAsync(), Is.Null);

        await seite.ZurueckAsync();
        await PruefeAnmeldeseiteOhneDatenAsync(seite, "Zurück");

        await seite.OeffneAsync("/");
        await PruefeAnmeldeseiteOhneDatenAsync(seite, "Startseite");

        await seite.OeffneAsync("/" + Board);
        await PruefeAnmeldeseiteOhneDatenAsync(seite, "Board");

        await seite.MeldeAnAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi);

        Assert.That(await seite.ZustandAsync(), Is.EqualTo("angemeldet"));
        Assert.That(seite.Adresse, Does.EndWith("/" + Board));
        Assert.That(await seite.AnmeldenameInDerKopfzeileAsync(), Is.EqualTo("mi"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_eine_eingerichtete_instanz_nach_dem_update_ohne_sitzung_geoeffnet_wird_dann_erscheint_nur_die_anmeldeseite_und_passwort_anzeigen_schaltet_einmal(bool alteDateiImCache)
    {
        await using var anmelden = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        await using var seite = await OeffneNachDemUpdateAsync(anmelden, alteDateiImCache);

        var zustand = await seite.ZustandAsync();
        var text = await seite.SichtbarerTextAsync();
        await seite.KlickePasswortAnzeigenAsync();
        var nachEinemKlick = await seite.PasswortfeldzustandAsync();
        await seite.KlickePasswortAnzeigenAsync();
        var nachZweiKlicks = await seite.PasswortfeldzustandAsync();

        Assert.That(zustand, Is.EqualTo("anmelden"));
        Assert.That(text, Does.Contain("Passwort vergessen?").And.Not.Contain(Startseitentext));
        Assert.That(await seite.WerBinIchStatusAsync(), Is.EqualTo(401));
        Assert.That(nachEinemKlick.Typ, Is.EqualTo("text"));
        Assert.That(nachEinemKlick.Gedrueckt, Is.EqualTo("true"));
        Assert.That(nachZweiKlicks.Typ, Is.EqualTo("password"));
        Assert.That(nachZweiKlicks.Gedrueckt, Is.EqualTo("false"));
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task Wenn_die_alte_einrichtungsdatei_im_cache_liegt_dann_fragt_die_seite_sie_unter_der_alten_adresse_nicht_ab()
    {
        await using var anmelden = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        await using var seite = await OeffneNachDemUpdateAsync(anmelden, alteDateiImCache: true);

        Assert.That(seite.AlteEinrichtungsdateiAusDemCacheAusgeliefert, Is.Zero, "die Seite verlässt sich nicht auf die Adresse, unter der der Browser die alte Datei noch frisch hält");
    }

    public static IEnumerable<TestCaseData> AbmeldeVarianten()
    {
        yield return new TestCaseData(false, false, Darstellung.Desktop).SetName("ohne Anzeige, ohne 401, Desktop hell");
        yield return new TestCaseData(true, false, Darstellung.Desktop).SetName("mit Anzeige, ohne 401, Desktop hell");
        yield return new TestCaseData(false, true, Darstellung.Desktop).SetName("ohne Anzeige, mit 401, Desktop hell");
        yield return new TestCaseData(true, true, Darstellung.Desktop).SetName("mit Anzeige, mit 401, Desktop hell");
        yield return new TestCaseData(true, false, new Darstellung(IstTouch: true, IstDunkel: false)).SetName("mit Anzeige, ohne 401, Touch hell");
        yield return new TestCaseData(true, false, new Darstellung(IstTouch: false, IstDunkel: true)).SetName("mit Anzeige, ohne 401, Desktop dunkel");
        yield return new TestCaseData(true, true, new Darstellung(IstTouch: true, IstDunkel: true)).SetName("mit Anzeige, mit 401, Touch dunkel");
    }

    [TestCaseSource(nameof(AbmeldeVarianten))]
    public async Task Wenn_mi_sich_abmeldet_dann_ist_das_passwortfeld_leer_maskiert_und_ohne_alte_beschreibung(bool anzeigeAktiv, bool vorherigerFehlversuch, Darstellung darstellung)
    {
        await using var anmelden = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        await using var seite = await anmelden.WennEinMenschDieOberflaecheOeffnetAsync("/", darstellung);
        if (vorherigerFehlversuch)
        {
            await seite.MeldeAnAsync(AnmeldenUndAbmelden.Mi, "mi-passwort-0816");
            Assert.That(await seite.BeschreibtDasPasswortfeldAsync(Fehlschlag), Is.True, "Positivkontrolle: nach dem 401 beschreibt die Meldung das Feld");
        }

        if (anzeigeAktiv)
        {
            await seite.KlickePasswortAnzeigenAsync();
            Assert.That((await seite.PasswortfeldzustandAsync()).Typ, Is.EqualTo("text"), "Positivkontrolle: die Anzeige war aktiv");
        }

        await seite.MeldeAnAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi);
        Assert.That(await seite.ZustandAsync(), Is.EqualTo("angemeldet"));

        await seite.MeldeAbAsync();
        var nachDemAbmelden = await seite.PasswortfeldzustandAsync();
        await seite.TippePruefwortAsync("Pruefwort-4711");
        var mitPruefwort = await seite.PasswortfeldzustandAsync();

        Assert.That(await seite.ZustandAsync(), Is.EqualTo("abgemeldet"));
        Assert.That(nachDemAbmelden.Wert, Is.Empty);
        Assert.That(nachDemAbmelden.Typ, Is.EqualTo("password"));
        Assert.That(nachDemAbmelden.Gedrueckt, Is.EqualTo("false"));
        Assert.That(nachDemAbmelden.Knopftext, Is.EqualTo("Passwort anzeigen"));
        Assert.That(nachDemAbmelden.BeschriebenDurch, Is.Empty);
        Assert.That(await seite.HatDasPasswortfeldKeineBeschreibungAsync(), Is.True);
        Assert.That(mitPruefwort.Wert, Is.EqualTo("Pruefwort-4711"), "Positivkontrolle: das Prüfwort steht im Feld");
        Assert.That(mitPruefwort.Typ, Is.EqualTo("password"));
        Assert.That(mitPruefwort.Gedrueckt, Is.EqualTo("false"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_der_menueeintrag_per_tastatur_fokussiert_ist_dann_hebt_sich_der_ring_mit_mindestens_3_zu_1_von_der_menueflaeche_ab(bool dunkel)
    {
        await using var anmelden = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        await using var seite = await anmelden.WennEinMenschDieOberflaecheOeffnetAsync("/", new Darstellung(IstTouch: false, IstDunkel: dunkel));
        await seite.MeldeAnAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi);

        var ring = await seite.RingkontrastDesMenueeintragsAsync();

        Assert.That(ring.IstSichtbar, Is.True);
        Assert.That(ring.Breite, Is.GreaterThanOrEqualTo(2));
        Assert.That(ring.Verhaeltnis, Is.GreaterThanOrEqualTo(3.0), $"Ringkontrast {ring.Verhaeltnis:F2}:1");
    }

    [Test]
    public async Task Wenn_mi_sich_abmeldet_dann_steht_die_ansage_in_einer_dauerhaften_live_region_ausserhalb_von_aria_busy()
    {
        await using var anmelden = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        await using var seite = await anmelden.WennEinMenschDieOberflaecheOeffnetAsync("/");
        await seite.MeldeAnAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi);
        var vorDemAbmelden = await seite.AnsageregionAsync();

        await seite.MeldeAbAsync();
        var nachDemAbmelden = await seite.AnsageregionAsync();

        Assert.That(vorDemAbmelden.Existiert, Is.True, "die Region steht schon vor dem Abmelden im Baum");
        Assert.That(vorDemAbmelden.Rolle, Is.EqualTo("status"));
        Assert.That(vorDemAbmelden.Lage, Is.EqualTo("im-baum"));
        Assert.That(vorDemAbmelden.Text, Is.Empty);
        Assert.That(nachDemAbmelden.Lage, Is.EqualTo("im-baum"));
        Assert.That(nachDemAbmelden.Text, Is.EqualTo("Abgemeldet. Deine Sitzung ist beendet."));
        Assert.That(await seite.StatusmeldungAsync(), Does.StartWith("Abgemeldet."), "Positivkontrolle: der sichtbare Hinweis bleibt");
    }

    private static async Task<Anmeldeseite> OeffneNachDemUpdateAsync(AnmeldenUndAbmelden anmelden, bool alteDateiImCache)
    {
        if (alteDateiImCache)
        {
            return await anmelden.WennEinMenschNachDemUpdateMitAlterEinrichtungsdateiImCacheOeffnetAsync("/");
        }

        return await anmelden.WennEinMenschDieOberflaecheOeffnetAsync("/");
    }

    private static async Task PruefeOhneWaagrechtesScrollenAsync(Anmeldeseite seite)
    {
        foreach (var messung in await seite.MissBreitenAsync(320, 375, 414, 768, 1280))
        {
            Assert.That(messung.OhneWaagrechtesScrollen, Is.True, messung.ToString());
        }
    }

    private static async Task PruefeAnmeldeseiteOhneDatenAsync(Anmeldeseite seite, string weg)
    {
        Assert.That(await seite.ZustandAsync(), Is.AnyOf("anmelden", "abgemeldet"), weg);
        Assert.That((await seite.FormularAsync()).IstSichtbar, Is.True, weg);
        Assert.That(await seite.SichtbarerTextAsync(), Does.Not.Contain(Startseitentext), weg);
        Assert.That(await seite.AnmeldenameInDerKopfzeileAsync(), Is.Empty, weg);
        Assert.That(await seite.WerBinIchStatusAsync(), Is.EqualTo(401), weg);
    }
}
