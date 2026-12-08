using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

[TestFixture]
[Category("Akzeptanz")]
public class PersonenImBrowserTests
{
    private const string Markenname = "<img src=x onerror=\"window.__x=1\">";

    [TestCase(false, 1120)]
    [TestCase(true, 360)]
    public async Task Wenn_mi_die_personen_ueber_das_kontomenue_oeffnet_blaettert_filtert_sucht_und_neu_laedt_dann_folgt_die_liste_der_adresse(
        bool dunkel, int breite)
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await verzeichnis.Gegeben45PersonenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(false, dunkel, breite);
        var maske = browser.Personen;

        await maske.OeffneKontomenueAsync();
        await Expect(maske.Kontoeintraege.Filter(new() { HasText = "Benutzer" })).ToHaveCountAsync(1);
        await maske.OeffneKontomenueAsync();
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(40);
        await Expect(maske.Namen.First).ToHaveTextAsync("Architekt");
        await Expect(maske.ZeileMitName("Mira Imhof").Locator(".personen-chip")).ToHaveTextAsync("Mensch");
        await Expect(maske.ZeileMitName("Entwickler").Locator(".personen-chip")).ToHaveTextAsync("Agent");
        await Expect(maske.ZeileMitName("Person 01").Locator(".personen-chip")).ToHaveTextAsync("Mensch");
        await Expect(maske.Seitenangabe).ToHaveTextAsync("Seite 1 von 2 · 1–40 von 45 Personen");

        await maske.BlaettereWeiterAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(5);
        Assert.That(maske.Adresse, Does.EndWith("#/benutzer?seite=2"));
        await browser.NeuLadenAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(5);
        await Expect(maske.Namen.Last).ToHaveTextAsync("Superadmin");
        await browser.ZurueckAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(40);

        await maske.Filter("Agenten").ClickAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(3);
        await Expect(maske.Filter("Agenten")).ToHaveAttributeAsync("aria-pressed", "true");
        Assert.That(maske.Adresse, Does.EndWith("#/benutzer?filter=agenten"));
        await maske.Filter("Alle").ClickAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(40);
        var verlaufVorDemTippen = await maske.VerlaufslaengeAsync();
        await maske.Suchfeld.PressSequentiallyAsync("imhof", new() { Delay = 120 });
        await Expect(maske.Zeilen).ToHaveCountAsync(1);
        await Expect(maske.Namen).ToHaveTextAsync("Mira Imhof");
        // Angepasst (Matrix D3, Nacharbeit 2 von B0915): der Suchtext steht nie in der Adresse; Neuladen verliert die Suche, Filter und Seite bleiben.
        Assert.That(maske.Adresse, Does.EndWith("#/benutzer"));
        Assert.That(await maske.VerlaufslaengeAsync(), Is.EqualTo(verlaufVorDemTippen), "Tippen legt keinen Verlaufseintrag an");
        await browser.NeuLadenAsync();
        await Expect(maske.Suchfeld).ToHaveValueAsync("");
        await Expect(maske.Zeilen).ToHaveCountAsync(40);
        await maske.SucheAsync("zzz");
        // Sichtbar, nicht nur der (immer vorhandene) Text: erst die Antwort der Suche zeigt „keine Treffer“; Zeilen und Hinweis stehen schon vor der Antwort da.
        await Expect(maske.Leer).ToBeVisibleAsync();
        await Expect(maske.Leer).ToHaveTextAsync("Keine Personen gefunden.");
        await Expect(maske.Liste).ToBeHiddenAsync();
        // Eine gültige Suche bleibt über einen Adresswechsel von Hand bestehen (sie steht nicht in der Adresse); die Schleife beginnt ohne sie.
        // Die Schleife beginnt erst, wenn die leere Suche beantwortet ist: ein Adresswechsel in der Eingabepause verwirft die ausstehende Suche, und das Feld folgt wieder dem Speicher.
        await maske.SucheAsync("");
        await Expect(maske.Liste).ToBeVisibleAsync();
        await Expect(maske.Leer).ToBeHiddenAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(40);

        var abrufe = await maske.SammleListenabrufeAsync(async () =>
        {
            foreach (var adresse in new[] { "#/benutzer?seite=0", "#/benutzer?filter=xyz", "#/benutzer?q=" + new string('q', 65),
                         "#/benutzer?q=%E0%A4%A", "#/benutzer?filter=agenten&filter=ohne-anmeldung", "#/benutzer?seite=1e9&q=a%00b" })
            {
                await maske.OeffneAdresseAsync(adresse);
                await Expect(maske.Zeilen).ToHaveCountAsync(40);
                await Expect(maske.Suchfeld).ToHaveValueAsync("");
                await Expect(maske.Filter("Alle")).ToHaveAttributeAsync("aria-pressed", "true");
                Assert.That(maske.Adresse, Does.EndWith("#/benutzer"), adresse);
            }
        });
        Assert.That(abrufe.Where(abruf => abruf.Contains("seite=0", StringComparison.Ordinal) || abruf.Contains("filter=xyz", StringComparison.Ordinal)
            || abruf.Contains("seite=1e9", StringComparison.Ordinal) || abruf.Contains("qqq", StringComparison.Ordinal)), Is.Empty,
            "kein Aufruf mit einem ungültigen Wert");
        Assert.That(abrufe, Is.Not.Empty, "Positivkontrolle: die Liste wurde abgerufen");
        Assert.That(await maske.ScrolltWaagerechtAsync(), Is.False);
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task Wenn_waehrend_der_eingabepause_im_suchfeld_zurueck_gedrueckt_wird_dann_bleiben_adresse_feld_und_liste_auf_dem_wiederhergestellten_stand()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await verzeichnis.GegebenNummeriertePersonenAsync("Person", "p", 45, "human");
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync();
        var maske = browser.Personen;
        await maske.OeffneAdresseAsync("#/benutzer?filter=ohne-anmeldung&q=Person");
        await Expect(maske.Zeilen).ToHaveCountAsync(40);
        await maske.BlaettereWeiterAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(5);
        Assert.That(maske.Adresse, Does.EndWith("#/benutzer?filter=ohne-anmeldung&seite=2"), "der Suchtext des Links wanderte in den Speicher und verließ die Adresse");

        var abrufe = await maske.SammleListenabrufeAsync(async () =>
        {
            await maske.Suchfeld.PressAsync("End");
            await maske.Suchfeld.PressSequentiallyAsync("warte");
            await maske.ZurueckImVerlaufAsync();
            await Expect(maske.Zeilen).ToHaveCountAsync(40);
            await maske.WarteAsync(700);
        });

        Assert.That(maske.Adresse, Does.EndWith("#/benutzer?filter=ohne-anmeldung"), "die ausstehende Suche überschreibt den Stand nicht");
        await Expect(maske.Suchfeld).ToHaveValueAsync("Person");
        await Expect(maske.Zeilen).ToHaveCountAsync(40);
        await Expect(maske.Seitenangabe).ToHaveTextAsync("Seite 1 von 2 · 1–40 von 45 Personen");
        Assert.That(abrufe.Where(abruf => abruf.Contains("warte", StringComparison.Ordinal)), Is.Empty, "nach dem Zurück läuft keine Suche nach „Personwarte“");
        Assert.That(abrufe, Is.Not.Empty, "Positivkontrolle: das Zurück lud die Liste neu");
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task Wenn_eine_aeltere_suche_langsamer_antwortet_als_die_neuere_dann_bleibt_die_liste_der_neueren_suche()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await verzeichnis.Gegeben45PersonenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync();
        var maske = browser.Personen;
        await maske.OeffneAdresseAsync(Personenmaske.Route);
        await Expect(maske.Zeilen).ToHaveCountAsync(40);

        var abrufe = await maske.SammleListenabrufeAsync(async () =>
        {
            await maske.VerzoegereListeMitSuchtextAsync("p", 1500);
            await maske.SucheAsync("p");
            await Expect(maske.Laedt).ToBeVisibleAsync();
            await maske.SucheAsync("imhof");
            await Expect(maske.Zeilen).ToHaveCountAsync(1);
            await Expect(maske.Namen).ToHaveTextAsync("Mira Imhof");
            await maske.WarteAsync(1800);
        });

        Assert.That(abrufe.Count(abruf => abruf.EndsWith("&q=p", StringComparison.Ordinal)), Is.EqualTo(1), "Positivkontrolle: die verzögerte Anfrage lief");
        await Expect(maske.Zeilen).ToHaveCountAsync(1);
        await Expect(maske.Namen).ToHaveTextAsync("Mira Imhof");
        await Expect(maske.Suchfeld).ToHaveValueAsync("imhof");
        Assert.That(maske.Adresse, Does.EndWith("#/benutzer"));
    }

    [Test]
    public async Task Wenn_Browser_und_Server_Adressgrenzen_lesen_dann_gilt_dieselbe_Leseform()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync();
        var maske = browser.Personen;
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(2);

        (string Abfrage, int Seite, bool Gueltig)[] seiten =
        [
            ("", 1, true), ("seite=1", 1, true), ("seite=2147483647", int.MaxValue, true), ("SEITE=2", 2, true),
            ("seite=2147483648", 1, false), ("seite=0", 1, false), ("seite=01", 1, false), ("seite=%2B1", 1, false),
            ("seite=%D9%A1", 1, false), ("seite=1.0", 1, false), ("seite=1%0A", 1, false),
            ("seite=1&seite=2", 1, false), ("seite=2&SEITE=3", 1, false)
        ];
        foreach (var (abfrage, seite, gueltig) in seiten)
        {
            var gelesen = await maske.LiesAdresswerteAsync(abfrage);
            var antwort = await verzeichnis.WennMiDieListeLiestAsync("?" + abfrage);
            Assert.That(gelesen.Seite, Is.EqualTo(seite), abfrage);
            if (gueltig)
            {
                Assert.That(antwort.Status, Is.EqualTo(200), abfrage);
                Assert.That(PersonenApi.Zahl(antwort, "seite"), Is.EqualTo(gelesen.Seite), abfrage);
            }
            else
            {
                Assert.That(antwort.Status, Is.EqualTo(400), abfrage);
            }
        }

        var grenze = new string('a', 64);
        (string Abfrage, string Suchtext, bool Gueltig)[] suchtexte =
        [
            ("q=%09imhof%20", "imhof", true), ("q=%C2%85imhof%E3%80%80", "imhof", true), ("q=%0A", "", true),
            ("Q=imhof", "imhof", true), ("q=im%09hof", "", false), ("q=a%07b", "", false), ("q=a&q=b", "", false),
            ("q=imhof&Q=bau", "", false),
            ("q=" + grenze, grenze, true), ("q=" + grenze + "a", "", false)
        ];
        foreach (var (abfrage, suchtext, gueltig) in suchtexte)
        {
            var gelesen = await maske.LiesAdresswerteAsync(abfrage);
            var antwort = await verzeichnis.WennMiDieListeLiestAsync("?" + abfrage);
            Assert.That(gelesen.Suchtext, Is.EqualTo(suchtext), abfrage);
            if (gueltig)
            {
                var kanonisch = await verzeichnis.WennMiDieListeLiestAsync("?q=" + Uri.EscapeDataString(gelesen.Suchtext));
                Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((200, kanonisch.Inhalt)), abfrage);
            }
            else
            {
                Assert.That(antwort.Status, Is.EqualTo(400), abfrage);
            }
        }
    }

    [Test]
    public async Task Wenn_eine_spaete_Seite_als_Lesezeichen_kommt_dann_fragt_der_Browser_genau_diese_Seite_an()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await verzeichnis.Gegeben45PersonenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync();
        var maske = browser.Personen;
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(40);

        foreach (var seite in new[] { 2147483647, 1001 })
        {
            var abrufe = await maske.SammleListenabrufeAsync(async () =>
            {
                await maske.OeffneAdresseAsync($"#/benutzer?seite={seite}");
                await Expect(maske.Ausserhalb).ToHaveTextAsync($"Seite {seite} gibt es nicht. Es gibt 2 Seiten.");
            });
            Assert.That(abrufe, Has.Count.EqualTo(1));
            Assert.That(abrufe[0], Does.Contain($"seite={seite}&"));
            await Expect(maske.ZurLetztenSeite).ToBeVisibleAsync();
        }

        foreach (var ungueltig in new[] { "2147483648", "01", "%2B1", "2&seite=3" })
        {
            var abrufe = await maske.SammleListenabrufeAsync(async () =>
            {
                await maske.OeffneAdresseAsync($"#/benutzer?seite={ungueltig}");
                await maske.ErwarteAdresseMitEndeAsync("#/benutzer");
                await Expect(maske.Zeilen).ToHaveCountAsync(40);
                await Expect(maske.Ladefehler).ToBeHiddenAsync();
            });
            Assert.That(abrufe, Has.Count.EqualTo(1));
            Assert.That(abrufe[0], Does.Contain("seite=1&"));
        }

        await maske.OeffneAdresseAsync("#/personen?seite=1001");
        await maske.ErwarteAdresseMitEndeAsync("#/benutzer");
        await Expect(maske.Zeilen).ToHaveCountAsync(40);
    }

    [Test]
    public async Task Wenn_die_adresse_eine_seite_hinter_der_letzten_nennt_dann_steht_ein_hinweis_mit_weg_zur_letzten_seite()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await verzeichnis.Gegeben45PersonenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync();
        var maske = browser.Personen;

        await maske.OeffneAdresseAsync("#/benutzer?seite=9");
        await Expect(maske.Ausserhalb).ToHaveTextAsync("Seite 9 gibt es nicht. Es gibt 2 Seiten.");
        await Expect(maske.Liste).ToBeHiddenAsync();
        await Expect(maske.Leer).ToBeHiddenAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(0);
        await maske.ZurLetztenSeite.ClickAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(5);
        await Expect(maske.Seitenangabe).ToHaveTextAsync("Seite 2 von 2 · 41–45 von 45 Personen");
        Assert.That(maske.Adresse, Does.EndWith("#/benutzer?seite=2"));

        await maske.OeffneAdresseAsync("#/benutzer?filter=agenten&seite=3");
        await Expect(maske.Ausserhalb).ToHaveTextAsync("Seite 3 gibt es nicht. Es gibt 1 Seite.");
        await maske.ZurLetztenSeite.ClickAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(3);
        await Expect(maske.Ausserhalb).ToBeHiddenAsync();
        Assert.That(maske.Adresse, Does.EndWith("#/benutzer?filter=agenten"), "der Filter bleibt, Seite 1 steht nicht in der Adresse");
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task Wenn_namen_markup_bidi_oder_sehr_lang_sind_dann_stehen_sie_ueberall_als_isolierter_text_ohne_waagerechtes_scrollen()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        string[] namen = [Markenname, "<script>window.__x=1</script>", "\"><svg onload=window.__x=1>", "'><b onmouseover=window.__x=1>x</b>",
            "javascript:window.__x=1", "{{7*7}}", "${7*7}", "</td><td>", "&lt;img&gt;", "&amp;", "\u05D0\u05D1 12 b", new string('L', 200), new string('W', 200),
            string.Concat(Enumerable.Repeat("\U0001F600", 100))];
        await verzeichnis.GegebenDiePersonenAsync(namen.Select((name, nummer) => new Verzeichnisperson($"x{nummer}", name, "agent")).ToArray());
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true, false, 360);
        var maske = browser.Personen;

        await maske.OeffneAdresseAsync(Personenmaske.Route);
        await Expect(maske.Zeilen).ToHaveCountAsync(16);
        var texte = await maske.Namen.AllTextContentsAsync();
        Assert.That(texte, Is.SupersetOf(namen));
        Assert.That(await maske.ElementeAusServertextAsync(), Is.EqualTo(0));
        Assert.That(await maske.MarkeGesetztAsync(), Is.False);
        Assert.That(await maske.AttributeMitMarkeAsync("__x"), Is.Empty);
        Assert.That(await maske.Zeilen.Locator("bdi.personen-name").CountAsync(), Is.EqualTo(16), "jeder Name steht isoliert in bdi");
        await Expect(maske.Zeilen.Filter(new() { HasText = "\u05D0\u05D1 12 b" }).Locator(".personen-kuerzel")).ToHaveTextAsync("Kürzelx10");
        foreach (var breite in new[] { 360, 320 })
        {
            await maske.StellBreiteEinAsync(breite);
            Assert.That(await maske.ScrolltWaagerechtAsync(), Is.False, $"{breite} px");
        }

        await maske.BeantworteListeAsync(200, """
            {"eintraege":[{"kuerzel":"r1","name":"Robo","art":"\"><img src=x onerror=window.__x=1>","mitBenutzer":true},
              {"kuerzel":"r2","name":"Robo Zwei","art":"robot","mitBenutzer":false},{"kuerzel":"r3","name":"Leer","art":"","mitBenutzer":false},
              {"kuerzel":"r4","name":"Ja","art":"human","mitBenutzer":"yes","html":"<img src=x onerror=window.__x=1>"}],
             "seite":1,"proSeite":40,"gesamt":4}
            """);
        await maske.SucheAsync("robo");
        await Expect(maske.Zeilen).ToHaveCountAsync(4);
        Assert.That(await maske.Chips.AllTextContentsAsync(), Is.EqualTo(new[] { "\"><img src=x onerror=window.__x=1>", "robot", "", "Mensch" }));
        Assert.That(await maske.ElementeAusServertextAsync(), Is.EqualTo(0));
        Assert.That(await maske.AttributeMitMarkeAsync("onerror"), Is.Empty, "art steht nie in class, id oder einem anderen Attribut");
        Assert.That(await maske.AttributeMitMarkeAsync("robot"), Is.Empty);
        Assert.That(await maske.MarkeGesetztAsync(), Is.False);

        await maske.HebeAbfangenAufAsync();
        await maske.OeffneAdresseAsync("#/benutzer?q=" + Uri.EscapeDataString("<img src=x onerror=window.__x=1>"));
        await Expect(maske.Suchfeld).ToHaveValueAsync("<img src=x onerror=window.__x=1>");
        await Expect(maske.Leer).ToBeVisibleAsync();
        Assert.That(await maske.MarkeGesetztAsync(), Is.False);
    }

    [Test]
    public async Task Wenn_der_server_langsam_ist_scheitert_oder_die_sitzung_endet_dann_laedt_fehler_mit_erneut_laden_und_anmeldeseite_ohne_eintraege()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await verzeichnis.Gegeben45PersonenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync();
        var maske = browser.Personen;
        await maske.OeffneAdresseAsync(Personenmaske.Route);
        await Expect(maske.Zeilen).ToHaveCountAsync(40);

        await maske.VerzoegereListeAsync(1500);
        await maske.Filter("Agenten").ClickAsync();
        await Expect(maske.Laedt).ToHaveTextAsync("Benutzer werden geladen …");
        await Expect(maske.Liste).ToBeHiddenAsync();
        await Expect(maske.Leer).ToBeHiddenAsync();
        await browser.NeuLadenAsync();
        await Expect(maske.Laedt).ToBeVisibleAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(3);
        await Expect(maske.Laedt).ToBeHiddenAsync();
        await maske.HebeAbfangenAufAsync();

        await maske.BeantworteListeAsync(500, "{}");
        await maske.Filter("Ohne Anmeldung").ClickAsync();
        await Expect(maske.Ladefehler).ToContainTextAsync("Die Benutzerliste konnte nicht geladen werden.");
        await Expect(maske.Leer).ToBeHiddenAsync();
        await Expect(maske.Liste).ToBeHiddenAsync();
        await maske.HebeAbfangenAufAsync();
        await maske.Ladefehler.GetByRole(AriaRole.Button, new() { Name = "Erneut laden" }).ClickAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(40);
        Assert.That(maske.Adresse, Does.EndWith("#/benutzer?filter=ohne-anmeldung"));

        await maske.BeantworteListeAsync(403, "{\"fehler\":\"recht.fehlt\"}");
        await maske.SucheAsync("p");
        await Expect(maske.Ladefehler).ToBeVisibleAsync();
        await Expect(maske.Leer).ToBeHiddenAsync();
        await maske.HebeAbfangenAufAsync();

        await maske.BeantworteListeAsync(401, "{\"fehler\":\"anmeldung.erforderlich\"}");
        await maske.SucheAsync("pe");
        await Expect(maske.Anmeldeseite).ToBeVisibleAsync();
        await Expect(maske.Seite).ToBeHiddenAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(0);
    }

    [Test]
    public async Task Wenn_mi_einen_agenten_und_einen_abgebildeten_menschen_in_der_maske_anlegt_dann_stehen_sie_mit_chip_in_der_liste_und_der_fokus_kehrt_zurueck()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync();
        var maske = browser.Personen;
        await maske.OeffneAdresseAsync(Personenmaske.Route);
        await Expect(maske.Zeilen).ToHaveCountAsync(2);

        await maske.OeffneAnlegenAsync();
        await Expect(maske.Art("Mensch ohne Anmeldung")).ToBeFocusedAsync();
        await Expect(maske.Dialog.GetByText("Kürzel später nur mit Folgen änderbar; ein früheres Kürzel wird nie wieder frei.")).ToBeVisibleAsync();
        await Expect(maske.Artgruppe.GetByRole(AriaRole.Radio)).ToHaveCountAsync(2);
        await Expect(maske.Art("Agent")).ToBeVisibleAsync();
        await Expect(maske.Artauswahl).ToHaveValueAsync("human");
        await maske.FuelleAusAsync("entw", "Entwickler", "agent");
        await maske.KlickeAnlegenAsync();
        await Expect(maske.Dialog).ToBeHiddenAsync();
        await Expect(maske.ZeileMitName("Entwickler").Locator(".personen-chip")).ToHaveTextAsync("Agent");
        await Expect(maske.Status).ToHaveTextAsync("Benutzer angelegt. „Entwickler“ (entw)");
        await Expect(maske.Status).ToHaveAttributeAsync("role", "status");
        Assert.That(await maske.FokusIdAsync(), Is.EqualTo("personen-neu"));

        await maske.OeffneAnlegenAsync();
        await Expect(maske.Feld("kuerzel")).ToHaveValueAsync("");
        await maske.FuelleAusAsync("pk", "Petra Klein", "human");
        await maske.Feld("name").PressAsync("Enter");
        await Expect(maske.Dialog).ToBeHiddenAsync();
        await Expect(maske.ZeileMitName("Petra Klein").Locator(".personen-chip")).ToHaveTextAsync("Mensch");
        await browser.NeuLadenAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(4);
        Assert.That((await verzeichnis.PersonenMitKuerzelAsync("entw")).Select(person => person.Art), Is.EqualTo(new byte[] { 2 }));
        Assert.That(await maske.SpeicherUndVerlaufAsync(), Does.Not.Contain("Petra"));
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task Wenn_mi_einen_markennamen_anlegt_und_doppelt_sendet_dann_steht_er_in_liste_status_und_meldung_als_text()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync();
        var maske = browser.Personen;
        await maske.OeffneAdresseAsync(Personenmaske.Route);
        await Expect(maske.Zeilen).ToHaveCountAsync(2);

        var koerper = await maske.SammleGesendeteKoerperAsync(async () =>
        {
            await maske.OeffneAnlegenAsync();
            await maske.FuelleAusAsync("bild", Markenname, "agent");
            await maske.KlickeAnlegenAsync();
            await Expect(maske.Dialog).ToBeHiddenAsync();
            await Expect(maske.Status).ToHaveTextAsync($"Benutzer angelegt. „{Markenname}“ (bild)");
            await maske.OeffneAnlegenAsync();
            await maske.FuelleAusAsync("bild", Markenname, "agent");
            await maske.KlickeAnlegenAsync();
            await Expect(maske.Feldfehler("kuerzel")).ToHaveTextAsync(
                "Dieses Kürzel ist bereits vergeben. Auch frühere Kürzel bleiben vergeben.");
        });

        Assert.That(koerper.Count(inhalt => inhalt.Contains("onerror", StringComparison.Ordinal)), Is.EqualTo(2), "Positivkontrolle: die Marke stand im gesendeten Körper");
        await Expect(maske.Feld("kuerzel")).ToBeFocusedAsync();
        await Expect(maske.Feld("name")).ToHaveValueAsync(Markenname);
        await Expect(maske.ZeileMitName(Markenname)).ToHaveCountAsync(1);
        Assert.That(await maske.ElementeAusServertextAsync(), Is.EqualTo(0));
        Assert.That(await maske.MarkeGesetztAsync(), Is.False);
        Assert.That(await maske.AttributeMitMarkeAsync("onerror"), Is.Empty);
        Assert.That(await verzeichnis.PersonenMitKuerzelAsync("bild"), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Wenn_der_server_jeden_fehlercode_des_anlegens_liefert_dann_steht_eine_meldung_in_worten_am_feld_oder_im_dialog_und_die_eingaben_bleiben()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync();
        var maske = browser.Personen;
        await maske.OeffneAdresseAsync(Personenmaske.Route);
        await Expect(maske.Zeilen).ToHaveCountAsync(2);
        var erwartet = new Dictionary<string, (string Ort, string Text)>
        {
            ["kuerzel.ungueltig"] = ("kuerzel", "Das Kürzel braucht 1 bis 8 Kleinbuchstaben oder Ziffern (a–z, 0–9)."),
            ["name.ungueltig"] = ("name", "Gib einen Namen mit 1 bis 200 Zeichen ohne Steuerzeichen ein."),
            ["art.ungueltig"] = ("art", "Wähle „Mensch ohne Anmeldung“ oder „Agent“."),
            ["anfrage.ungueltig"] = ("", "Die Angaben konnten nicht verarbeitet werden. Prüfe deine Eingaben und versuche es erneut."),
            ["anfrage.zu-langsam"] = ("", "Die Übertragung hat zu lange gedauert. Sende die Angaben erneut."),
            ["person.kuerzel-vergeben"] = ("kuerzel",
                "Dieses Kürzel ist bereits vergeben. Auch frühere Kürzel bleiben vergeben."),
            ["person.zu-viele"] = ("", "Es gibt bereits 1.000 oder mehr Personen. Über diese Maske kann keine weitere Person angelegt werden."),
            ["anfrage.zu-gross"] = ("", "Die Angaben sind zu umfangreich. Kürze den Namen und versuche es erneut."),
            ["anfrage.kein-json"] = ("", "Die Angaben konnten nicht gelesen werden. Versuche es erneut."),
            ["anmeldung.sitzung-erforderlich"] = ("", "Melde dich im Browser an, um eine Person anzulegen.")
        };
        var beschrieben = await verzeichnis.FehlercodesDesAnlegensAsync();
        Assert.That(beschrieben.Select(eintrag => eintrag.Code), Is.SupersetOf(erwartet.Keys), "Positivkontrolle: die Beschreibung nennt die Codes");
        Assert.That(beschrieben, Does.Contain((408, "anfrage.zu-langsam")));
        // 403 passwort.wechsel-erforderlich führt über den zentralen Haken auf die Pflichtseite statt in den Dialog
        // (ADR-0045, R00039); diesen Weg prüft VergebenesPasswortBrowserTests.
        Assert.That(beschrieben.Select(eintrag => eintrag.Code), Does.Contain("passwort.wechsel-erforderlich"), "Positivkontrolle: der Code ist beschrieben");
        Assert.That(beschrieben, Does.Contain((403, "herkunft.unzulaessig")));
        Assert.That(beschrieben, Does.Contain((403, "anmeldung.sitzung-erforderlich")));
        var faelle = beschrieben.Where(eintrag => eintrag.Status != 401 && eintrag.Code != "passwort.wechsel-erforderlich")
            .Append((418, "<b>person.unbekannt</b>")).Append((500, "")).ToList();

        foreach (var (status, code) in faelle)
        {
            var inhalt = $$"""{"fehler":"{{code}}"}""";
            if (code == "")
            {
                inhalt = "<html><body>Fehler</body></html>";
            }

            await maske.BeantworteAnlegenAsync(status, inhalt);
            await maske.OeffneAnlegenAsync();
            await maske.FuelleAusAsync("entw", "Entwickler", "agent");
            await maske.KlickeAnlegenAsync();
            var hatFeste = erwartet.TryGetValue(code, out var fest);
            var meldungsort = maske.Dialogmeldung;
            if (hatFeste && fest.Ort != "")
            {
                meldungsort = maske.Feldfehler(fest.Ort);
                var fehlerfeld = maske.Feld(fest.Ort);
                if (fest.Ort == "art")
                {
                    fehlerfeld = maske.Artauswahl;
                }

                await Expect(fehlerfeld).ToBeFocusedAsync();
                await Expect(fehlerfeld).ToHaveAttributeAsync("aria-invalid", "true");
            }

            var text = UnbekannterText(code);
            if (hatFeste)
            {
                text = fest.Text;
            }

            // Die Meldung der Runde davor behält ihren Text, wenn der Dialog schließt (nur `hidden`): erst ihre Sichtbarkeit beweist, dass die Antwort dieser Runde angekommen ist.
            // Ohne diese Bedingung stimmt der Text bei gleichem Wortlaut (418 nach einem unbekannten Code) schon vor der Antwort, und Escape trifft die noch sendende Maske.
            await Expect(meldungsort).ToBeVisibleAsync();
            await Expect(meldungsort).ToHaveTextAsync(text);
            await Expect(meldungsort).ToHaveAttributeAsync("role", "alert");
            await Expect(maske.AnlegenKnopf, $"Anlegen bleibt nach {status} {code} sichtbar.").ToBeVisibleAsync();
            await Expect(maske.AnlegenKnopf).ToBeEnabledAsync();
            await Expect(maske.Feld("kuerzel")).ToHaveValueAsync("entw");
            await Expect(maske.Feld("name")).ToHaveValueAsync("Entwickler");
            await Expect(maske.Art("Agent")).ToBeCheckedAsync();
            Assert.That(await maske.ElementeAusServertextAsync(), Is.EqualTo(0), code);
            await maske.DrueckeAsync("Escape");
            await Expect(maske.Dialog).ToBeHiddenAsync();
            await maske.HebeAbfangenAufAsync();
        }

        await Expect(maske.Zeilen).ToHaveCountAsync(2);
        await maske.BeantworteAnlegenAsync(401, "{\"fehler\":\"anmeldung.erforderlich\"}");
        await maske.OeffneAnlegenAsync();
        await maske.FuelleAusAsync("entw", "Entwickler", "agent");
        await maske.KlickeAnlegenAsync();
        await Expect(maske.Anmeldeseite).ToBeVisibleAsync();
        await Expect(maske.Dialog).ToBeHiddenAsync();
        await Expect(maske.Feld("name")).ToHaveValueAsync("");
    }

    [Test]
    public async Task Wenn_das_kuerzel_echt_vergeben_ist_dann_meldet_die_maske_es_am_feld_und_ein_freies_kuerzel_gelingt()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync();
        var maske = browser.Personen;
        await maske.OeffneAdresseAsync(Personenmaske.Route);
        await Expect(maske.Zeilen).ToHaveCountAsync(2);

        await maske.OeffneAnlegenAsync();
        await maske.FuelleAusAsync("sa", "Zweiter Superadmin", "human");
        await maske.KlickeAnlegenAsync();
        await Expect(maske.Feldfehler("kuerzel")).ToContainTextAsync("Auch frühere Kürzel bleiben vergeben.");
        await maske.Feld("kuerzel").FillAsync("Entwickler1");
        await maske.KlickeAnlegenAsync();
        await Expect(maske.Feldfehler("kuerzel")).ToContainTextAsync("1 bis 8 Kleinbuchstaben oder Ziffern");
        await maske.Feld("kuerzel").FillAsync("zs");
        await maske.KlickeAnlegenAsync();
        await Expect(maske.Dialog).ToBeHiddenAsync();
        Assert.That(await verzeichnis.PersonenMitKuerzelAsync("sa"), Has.Count.EqualTo(1));
        Assert.That(await verzeichnis.PersonenMitKuerzelAsync("zs"), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Wenn_mi_bei_langsamem_server_doppelt_sendet_oder_die_verbindung_abbricht_dann_genau_eine_anfrage_eine_person_und_keine_meldung_vergeben()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync();
        var maske = browser.Personen;
        await maske.OeffneAdresseAsync(Personenmaske.Route);
        await Expect(maske.Zeilen).ToHaveCountAsync(2);

        await maske.BrichAnlegenAbAsync();
        await maske.OeffneAnlegenAsync();
        await maske.FuelleAusAsync("entw", "Entwickler", "agent");
        await maske.KlickeAnlegenAsync();
        await Expect(maske.Dialogmeldung).ToHaveTextAsync(
            "Das Anlegen ist fehlgeschlagen. Prüfe bei einem Verbindungsabbruch zuerst, ob die Person schon in der Liste steht.");
        await Expect(maske.Feld("kuerzel")).ToHaveValueAsync("entw");
        await Expect(maske.AnlegenKnopf).ToBeEnabledAsync();
        await maske.HebeAbfangenAufAsync();

        await maske.VerzoegereAnlegenAsync(2000);
        var anfragen = await maske.ZaehleAnfragenAsync("/api/personen", async () =>
        {
            await maske.AnlegenKnopf.DblClickAsync();
            await Expect(maske.AnlegenKnopf).ToHaveAttributeAsync("aria-disabled", "true");
            await Expect(maske.Sendestatus).ToHaveTextAsync("Wird angelegt …");
            await maske.Feld("name").PressAsync("Enter");
            await maske.Feld("name").PressAsync("Enter");
            await maske.Artauswahl.PressAsync("Enter");
            await Expect(maske.Dialog).ToBeHiddenAsync(new() { Timeout = 8000 });
        });

        Assert.That(anfragen, Is.EqualTo(2), "genau eine Anlegeanfrage und danach das Neuladen der Liste");
        await Expect(maske.ZeileMitName("Entwickler")).ToHaveCountAsync(1);
        await Expect(maske.Feldfehler("kuerzel")).ToBeHiddenAsync();
        Assert.That(await verzeichnis.PersonenMitKuerzelAsync("entw"), Has.Count.EqualTo(1));
    }

    [TestCase(false, 1120)]
    [TestCase(true, 320)]
    public async Task Wenn_der_dialog_offen_ist_dann_bleibt_der_fokus_im_dialog_esc_schliesst_ohne_anlegen_und_enter_im_letzten_feld_sendet(bool dunkel, int breite)
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(false, dunkel, breite);
        var maske = browser.Personen;
        await maske.OeffneAdresseAsync(Personenmaske.Route);
        await Expect(maske.Zeilen).ToHaveCountAsync(2);
        var vorher = await verzeichnis.ZaehleBestandAsync();
        await maske.OeffneAnlegenAsync();
        await maske.FuelleAusAsync("tast", "Tastatur", "agent");
        Assert.That(await maske.ScrolltWaagerechtAsync(), Is.False);

        var ausserhalb = new List<string>();
        foreach (var taste in Enumerable.Repeat("Tab", 8).Concat(Enumerable.Repeat("Shift+Tab", 8)))
        {
            await maske.DrueckeAsync(taste);
            if (!await maske.FokusLiegtImDialogAsync())
            {
                ausserhalb.Add(taste);
            }
        }

        await maske.DrueckeAsync("Escape");
        Assert.That(ausserhalb, Is.Empty);
        await Expect(maske.Dialog).ToBeHiddenAsync();
        Assert.That(await maske.FokusIdAsync(), Is.EqualTo("personen-neu"));
        Assert.That(await verzeichnis.ZaehleBestandAsync(), Is.EqualTo(vorher));

        await maske.OeffneAnlegenAsync();
        await maske.FuelleAusAsync("tast", "Tastatur", "agent");
        await maske.Artauswahl.FocusAsync();
        await maske.DrueckeAsync("Enter");
        await Expect(maske.Dialog).ToBeHiddenAsync();
        await Expect(maske.ZeileMitName("Tastatur")).ToHaveCountAsync(1);
    }

    [Test]
    public async Task Wenn_jemand_ohne_anmeldung_die_adresse_der_personen_oeffnet_dann_sieht_er_die_anmeldeseite_und_keinen_eintrag()
    {
        await using var verzeichnis = await Personenverzeichnis.GegebenEineEingerichteteInstanzMitMiAsync();
        await verzeichnis.Gegeben45PersonenAsync();
        await using var browser = await verzeichnis.OeffneBrowserOhneAnmeldungAsync("/" + Personenmaske.Route);
        var maske = browser.Personen;

        await Expect(maske.Anmeldeseite).ToBeVisibleAsync();
        await Expect(maske.Seite).ToBeHiddenAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(0);
        await Expect(maske.NeuKnopf).ToBeHiddenAsync();
    }

    private static string UnbekannterText(string code)
    {
        if (code == "")
        {
            return "Das Anlegen ist fehlgeschlagen. Prüfe bei einem Verbindungsabbruch zuerst, ob die Person schon in der Liste steht.";
        }

        return "Das Anlegen ist fehlgeschlagen.";
    }
}
