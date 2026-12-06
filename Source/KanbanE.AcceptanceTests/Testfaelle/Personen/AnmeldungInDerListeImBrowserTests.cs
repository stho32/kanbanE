using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

// R00093 K8, Angriffsmatrix-I0233 Zeilen D1 bis D3, S6: der Superadmin sieht die Spalten der Anmeldung (Artboard D0015 „Benutzer · Superadmin“),
// mi sieht sie nicht — sie werden für mi nie erzeugt, auch nicht leer oder versteckt.
[TestFixture]
[Category("Akzeptanz")]
public class AnmeldungInDerListeImBrowserTests
{
    [Test]
    public async Task Wenn_der_superadmin_die_seite_oeffnet_dann_zeigt_sie_anmeldename_zustand_und_anlegedatum_der_vier_benutzer_und_keinen_wert_bei_den_anderen()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var maske = browser.Personen;

        await maske.OeffneUeberKontomenueAsync();

        await Expect(maske.Zeilen).ToHaveCountAsync(6);
        await Expect(maske.Spaltenkoepfe).ToHaveTextAsync(["Name", "Kürzel", "Art", "Anmeldung", "Anmeldename", "Zustand", "Anlegedatum", "Aktionen"]);
        await Expect(maske.Anmeldespaltenkoepfe).ToHaveCountAsync(3);
        foreach (var (kuerzel, anmeldename, zustand) in new[]
        {
            ("sa", "superadmin", "aktiv"), ("mi", "mi", "aktiv"), ("jb", "jbauer", "muss Passwort ändern"), ("al", "alind", "gelöscht")
        })
        {
            var zellen = maske.AnmeldezellenDerZeile(kuerzel);
            await Expect(zellen).ToHaveCountAsync(3);
            await Expect(zellen.Nth(0)).ToContainTextAsync(anmeldename);
            await Expect(zellen.Nth(1)).ToHaveTextAsync(new System.Text.RegularExpressions.Regex("Zustand\\s*" + System.Text.RegularExpressions.Regex.Escape(zustand)));
            await Expect(zellen.Nth(2)).ToHaveTextAsync(new System.Text.RegularExpressions.Regex("Anlegedatum\\s*\\d{2}\\.\\d{2}\\.\\d{4}"));
        }

        await Expect(maske.AnmeldezellenDerZeile("sa").Nth(0)).ToContainTextAsync("Superadmin");
        await Expect(maske.AnmeldezellenDerZeile("mi").Nth(0)).Not.ToContainTextAsync("Superadmin");
        foreach (var kuerzel in new[] { "pk", "entw" })
        {
            var zellen = maske.AnmeldezellenDerZeile(kuerzel);
            await Expect(zellen).ToHaveCountAsync(3);
            await Expect(zellen).ToContainTextAsync(["Kein Wert", "Kein Wert", "Kein Wert"]);
        }

        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    [TestCase(1120)]
    [TestCase(360)]
    public async Task Wenn_mi_die_seite_oeffnet_dann_gibt_es_die_spalten_der_anmeldung_nicht_und_kein_angabe_steht_im_dokument(int breite)
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(false, false, breite);
        var maske = browser.Personen;

        await maske.OeffneUeberKontomenueAsync();

        await Expect(maske.Zeilen).ToHaveCountAsync(6);
        await Expect(maske.Anmeldespaltenkoepfe).ToHaveCountAsync(0);
        await Expect(maske.Anmeldezellen).ToHaveCountAsync(0);
        await Expect(maske.SpaltenkoepfeImBaum).ToHaveCountAsync(5);
        var behalten = await maske.BehaltenesAsync();
        Assert.That(Gefundene(behalten, "jbauer", "alind", "muss-passwort", "muss Passwort", "geloescht"), Is.Empty, "weder sichtbar noch versteckt noch im Speicher");
        var seitentext = await maske.SeitenquelltextAsync();
        Assert.That(Gefundene(seitentext, "Anmeldename", "Anlegedatum", "Zustand der Anmeldung", "data-anmeldespalte", "personen-anmeldedaten"), Is.Empty,
            "die Seite „Benutzer“ kennt die Spalten nicht");
        Assert.That(await browser.Personen.Suchfeld.GetAttributeAsync("placeholder"), Is.EqualTo("Name oder Kürzel"));
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task Wenn_nach_dem_anmeldenamen_gesucht_wird_dann_findet_ihn_der_superadmin_und_mi_bekommt_keine_treffer()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();

        await using (var alsSuperadmin = await verzeichnis.MeldeImBrowserAnAsync(true))
        {
            var maske = alsSuperadmin.Personen;
            await maske.OeffneUeberKontomenueAsync();
            await Expect(maske.Zeilen).ToHaveCountAsync(6);
            Assert.That(await maske.Suchfeld.GetAttributeAsync("placeholder"), Is.EqualTo("Name, Kürzel oder Anmeldename"));

            await maske.SucheAsync("jbauer");

            await Expect(maske.KuerzelDerZeilen).ToHaveTextAsync(["jb"]);
            await Expect(maske.AnmeldezellenDerZeile("jb").Nth(0)).ToContainTextAsync("jbauer");
        }

        await using (var alsMi = await verzeichnis.MeldeImBrowserAnAsync())
        {
            var maske = alsMi.Personen;
            await maske.OeffneUeberKontomenueAsync();
            await Expect(maske.Zeilen).ToHaveCountAsync(6);

            await maske.SucheAsync("jbauer");

            await Expect(maske.Leer).ToBeVisibleAsync();
            await Expect(maske.Leer).ToHaveTextAsync("Keine Personen gefunden.");
            await Expect(maske.Liste).ToBeHiddenAsync();
        }
    }

    // Matrix D3: derselbe Browser, erst der Superadmin, dann mi — vom Superadmin bleibt nichts zurück.
    [Test]
    public async Task Wenn_im_selben_browser_erst_der_superadmin_und_dann_mi_die_seite_oeffnet_dann_bleibt_keine_anmeldeangabe_zurueck()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var maske = browser.Personen;
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.AnmeldezellenDerZeile("jb")).ToHaveCountAsync(3);

        await browser.MeldeAbAsync();
        await browser.MeldeAnAsync(Personenverzeichnis.Mi, Personenverzeichnis.PasswortVonMi);
        await maske.OeffneUeberKontomenueAsync();

        await Expect(maske.Zeilen).ToHaveCountAsync(6);
        await Expect(maske.Anmeldespaltenkoepfe).ToHaveCountAsync(0);
        await Expect(maske.Anmeldezellen).ToHaveCountAsync(0);
        var behalten = await maske.BehaltenesAsync();
        Assert.That(Gefundene(behalten, "jbauer", "alind", "muss Passwort", "muss-passwort"), Is.Empty);
    }

    // Matrix D3 (Nacharbeit B0915): der Anmeldename ist ein Suchtext wie jeder — nach Abmelden und Kontowechsel trägt weder Adresse noch Verlauf noch Suchfeld ihn.
    [Test]
    public async Task Wenn_der_superadmin_nach_dem_anmeldenamen_gesucht_hat_dann_tragen_nach_abmelden_und_kontowechsel_weder_adresse_noch_verlauf_noch_suchfeld_den_suchtext()
    {
        const string marker = "jbauer";
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var maske = browser.Personen;
        await maske.OeffneUeberKontomenueAsync();
        await maske.SucheAsync(marker);
        await Expect(maske.Zeilen).ToHaveCountAsync(1);
        await Expect(maske.AnmeldezellenDerZeile("jb").Nth(0)).ToContainTextAsync(marker);
        await maske.Filter("Mit Anmeldung").ClickAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(1);
        await maske.Filter("Alle").ClickAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(1);
        await maske.Seite.Page.Locator("#kontoknopf").ClickAsync();
        await maske.Seite.Page.Locator("#keys-link").ClickAsync();
        await Expect(maske.Liste).ToBeHiddenAsync();

        await browser.MeldeAbAsync();
        await Expect(maske.Anmeldeseite).ToBeVisibleAsync();
        Assert.That(maske.Adresse, Does.Not.Contain(marker), "Adresse nach dem Abmelden");

        await browser.MeldeAnAsync(Personenverzeichnis.Mi, Personenverzeichnis.PasswortVonMi);
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(6);
        await Expect(maske.Suchfeld).ToHaveValueAsync("");
        var spuren = await maske.VerlaufsspurenAsync(5);
        Assert.That(spuren, Does.Not.Contain(marker), "Adresse und Verlaufszustand der Einträge");
        Assert.That(await maske.BehaltenesAsync(), Does.Not.Contain(marker));
    }

    // Matrix D3 (Nacharbeit 2 von B0915): ein Suchtext, der nach dem Anmeldenamen suchen kann, steht nie in der Adresse und nie im Verlaufszustand —
    // auch nicht in den Einträgen, die Zurück und Vor erreichen und die Abmelden nicht ersetzt.
    [Test]
    public async Task Wenn_der_superadmin_nach_dem_anmeldenamen_gesucht_und_im_verlauf_navigiert_hat_dann_traegt_kein_eintrag_nach_abmelden_und_kontowechsel_den_suchtext()
    {
        const string marker = "jbauer";
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var maske = browser.Personen;
        await maske.OeffneUeberKontomenueAsync();
        await maske.SucheAsync(marker);
        await Expect(maske.KuerzelDerZeilen).ToHaveTextAsync(["jb"]);
        await Expect(maske.AnmeldezellenDerZeile("jb").Nth(0)).ToContainTextAsync(marker);
        await maske.Filter("Mit Anmeldung").ClickAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(1);
        await maske.Filter("Ohne Anmeldung").ClickAsync();
        await Expect(maske.Liste).ToBeHiddenAsync();
        await maske.Filter("Alle").ClickAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(1);

        await browser.ZurueckAsync();
        await Expect(maske.Filter("Ohne Anmeldung")).ToHaveAttributeAsync("aria-pressed", "true");
        await browser.ZurueckAsync();
        await Expect(maske.Filter("Mit Anmeldung")).ToHaveAttributeAsync("aria-pressed", "true");
        await maske.Seite.Page.GoForwardAsync();
        await Expect(maske.Filter("Ohne Anmeldung")).ToHaveAttributeAsync("aria-pressed", "true");
        await maske.Seite.Page.GoForwardAsync();
        await Expect(maske.Filter("Alle")).ToHaveAttributeAsync("aria-pressed", "true");
        Assert.That(await maske.AlleVerlaufseintraegeAsync(), Does.Not.Contain(marker), "Adresse und Verlaufszustand aller Einträge vor dem Abmelden");

        await browser.MeldeAbAsync();
        await Expect(maske.Anmeldeseite).ToBeVisibleAsync();
        await browser.MeldeAnAsync(Personenverzeichnis.Mi, Personenverzeichnis.PasswortVonMi);
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(6);

        await Expect(maske.Suchfeld).ToHaveValueAsync("");
        Assert.That(await maske.AlleVerlaufseintraegeAsync(), Does.Not.Contain(marker), "Adresse und Verlaufszustand aller Einträge nach dem Kontowechsel");
        Assert.That(await maske.BehaltenesAsync(), Does.Not.Contain(marker), "Dokument, Speicher, Adresse, Verlaufszustand");
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    // Die Namenssuche und der Filter bleiben benutzbar; die Adresse mit Filter lädt neu, die Namenssuche steht nicht in ihr.
    [Test]
    public async Task Wenn_ein_filter_und_ein_namenstext_gewaehlt_sind_dann_traegt_die_adresse_den_filter_und_das_neuladen_stellt_ihn_wieder_her()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var maske = browser.Personen;
        await maske.OeffneUeberKontomenueAsync();
        await maske.Filter("Mit Anmeldung").ClickAsync();
        await maske.SucheAsync("Mira");
        await Expect(maske.Zeilen).ToHaveCountAsync(1);

        Assert.That(maske.Adresse, Does.Contain("filter=mit-anmeldung").And.Not.Contain("Mira"), "der Namenstext steht nicht in der Adresse");

        await maske.LadeNeuAsync();

        // Angepasst (Matrix D3, Nacharbeit 2 von B0915): das Neuladen behält den Filter und verliert die Suche.
        await Expect(maske.Filter("Mit Anmeldung")).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(maske.Suchfeld).ToHaveValueAsync("");
        await Expect(maske.Zeilen).Not.ToHaveCountAsync(1);
        Assert.That(maske.Adresse, Does.Contain("filter=mit-anmeldung"));
    }

    // Matrix D2 und A8: der Name eines Agenten mit Markup (von mi angelegt) steht für den Superadmin neben den Anmeldeangaben nur als Text.
    [Test]
    public async Task Wenn_ein_name_markup_traegt_dann_steht_er_in_der_sicht_des_superadmin_nur_als_text_und_laeuft_kein_skript()
    {
        const string name = "<img src=x onerror=\"window.__x=1\">";
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await verzeichnis.GegebenDiePersonenUeberDieAnwendungAsync(new Verzeichnisperson("x1", name, "agent"));
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var maske = browser.Personen;

        await maske.OeffneUeberKontomenueAsync();

        await Expect(maske.Zeilen).ToHaveCountAsync(7);
        await Expect(maske.ZeileMitKuerzel("x1")).ToContainTextAsync(name);
        Assert.That(await maske.ElementeAusServertextAsync(), Is.Zero);
        Assert.That(await maske.AttributeMitMarkeAsync("window.__x"), Is.Empty);
        Assert.That(await browser.Personen.SeitenquelltextAsync(), Does.Not.Contain("<img"));
        await Expect(maske.AnmeldezellenDerZeile("x1")).ToHaveCountAsync(3);
    }

    private static List<string> Gefundene(string text, params string[] begriffe) =>
        begriffe.Where(begriff => text.Contains(begriff, StringComparison.Ordinal)).ToList();
}
