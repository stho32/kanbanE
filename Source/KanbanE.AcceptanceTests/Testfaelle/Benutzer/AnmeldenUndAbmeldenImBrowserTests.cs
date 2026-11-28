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
