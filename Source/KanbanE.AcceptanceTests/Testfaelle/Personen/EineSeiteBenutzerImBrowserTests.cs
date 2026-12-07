using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

// R00093 K3 und K4 im Browser (Artboard D0015, Abschnitt „Benutzer“, Wortlaute bindend): eine Seite für alle, Filter und Adresse, alte Adressen führen weiter.
[TestFixture]
[Category("Akzeptanz")]
public class EineSeiteBenutzerImBrowserTests
{
    [TestCase(false, 1120)]
    [TestCase(true, 360)]
    public async Task Wenn_mi_im_kontomenue_benutzer_waehlt_dann_zeigt_die_seite_alle_sechs_mit_art_und_anmeldung_und_die_filter_zerlegen_sie(bool dunkel, int breite)
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(false, dunkel, breite);
        var maske = browser.Personen;

        await maske.OeffneKontomenueAsync();
        await Expect(maske.Kontoeintraege.Filter(new() { HasText = "Benutzer" })).ToHaveCountAsync(1);
        await Expect(maske.Kontoeintraege.Filter(new() { HasText = "Personen" })).ToHaveCountAsync(0);
        await maske.OeffneKontomenueAsync();
        await maske.OeffneUeberKontomenueAsync();

        await Expect(maske.Ueberschrift).ToHaveTextAsync("Benutzer");
        await maske.ErwarteFenstertitelAsync("kanbanE – Benutzer");
        Assert.That(maske.Adresse, Does.EndWith("#/benutzer"));
        await Expect(maske.Zeilen).ToHaveCountAsync(6);
        if (breite >= 600)
        {
            await Expect(maske.Spaltenkoepfe).ToHaveTextAsync(["Name", "Kürzel", "Art", "Anmeldung", "Aktionen"]);
        }

        foreach (var (kuerzel, art, anmeldung) in new[]
        {
            ("sa", "Mensch", "mit"), ("mi", "Mensch", "mit"), ("jb", "Mensch", "mit"), ("pk", "Mensch", "ohne"), ("entw", "Agent", "Nicht anwendbar für Agenten"),
            ("al", "Mensch", "gelöscht")
        })
        {
            await Expect(maske.ArtDerZeile(kuerzel)).ToHaveTextAsync(art);
            await Expect(maske.AnmeldungDerZeile(kuerzel)).ToContainTextAsync(anmeldung);
        }

        await Expect(maske.ZeileMitKuerzel("al").Locator(".personen-still")).ToHaveTextAsync("stillgelegt");
        var sichtbar = await maske.SichtbarerSeitentextAsync();
        Assert.That(sichtbar, Does.Not.Contain("jbauer").And.Not.Contain("alind").And.Not.Contain("Anlegedatum").And.Not.Contain("muss Passwort ändern"),
            "für mi steht keine Anmeldeangabe auf der Seite");

        foreach (var (filter, adresse, erwartet) in new[]
        {
            ("Mit Anmeldung", "#/benutzer?filter=mit-anmeldung", new[] { "jb", "mi", "sa" }), ("Ohne Anmeldung", "#/benutzer?filter=ohne-anmeldung", new[] { "pk" }),
            ("Agenten", "#/benutzer?filter=agenten", new[] { "entw" }), ("Stillgelegte", "#/benutzer?filter=stillgelegte", new[] { "al" })
        })
        {
            await maske.Filter(filter).ClickAsync();
            await Expect(maske.Filter(filter)).ToHaveAttributeAsync("aria-pressed", "true");
            await Expect(maske.KuerzelDerZeilen).ToHaveTextAsync(erwartet);
            await Expect(maske.Filter(filter)).ToBeFocusedAsync();
            await maske.ErwarteAdresseMitEndeAsync(adresse);
        }

        await maske.Filter("Alle").ClickAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(6);
        Assert.That(maske.Adresse, Does.EndWith("#/benutzer"));
        foreach (var schmal in new[] { 360, 320 })
        {
            await maske.StellBreiteEinAsync(schmal);
            Assert.That(await maske.ScrolltWaagerechtAsync(), Is.False, $"{schmal} px");
        }

        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task Wenn_mi_agenten_und_suchtext_setzt_und_neu_laedt_dann_steht_dieselbe_ansicht_da_und_zurueck_stellt_sie_her()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync();
        var maske = browser.Personen;
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(6);

        await maske.Filter("Agenten").ClickAsync();
        await maske.Suchfeld.PressSequentiallyAsync("ent", new() { Delay = 120 });
        // Angepasst (Matrix D3, Nacharbeit 2 von B0915): der Suchtext steht nie in der Adresse, Neuladen verliert die Suche; der Filter bleibt.
        await maske.ErwarteAdresseMitEndeAsync("#/benutzer?filter=agenten");
        await Expect(maske.Zeilen).ToHaveCountAsync(1);
        await Expect(maske.Namen).ToHaveTextAsync("Entwickler");
        await browser.NeuLadenAsync();

        await Expect(maske.Zeilen).ToHaveCountAsync(1);
        await Expect(maske.Namen).ToHaveTextAsync("Entwickler");
        await Expect(maske.Filter("Agenten")).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(maske.Suchfeld).ToHaveValueAsync("");
        await maske.Suchfeld.PressSequentiallyAsync("ent", new() { Delay = 120 });
        await Expect(maske.Zeilen).ToHaveCountAsync(1);
        await maske.Filter("Alle").ClickAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(1);
        await maske.ErwarteAdresseMitEndeAsync("#/benutzer");
        await Expect(maske.Suchfeld).ToHaveValueAsync("ent");
        await browser.ZurueckAsync();
        await Expect(maske.Filter("Agenten")).ToHaveAttributeAsync("aria-pressed", "true");
        await Expect(maske.Zeilen).ToHaveCountAsync(1);
        await Expect(maske.Namen).ToHaveTextAsync("Entwickler");
    }

    [Test]
    public async Task Wenn_mi_ein_altes_lesezeichen_oeffnet_dann_fuehrt_es_ohne_neuen_verlaufseintrag_auf_die_seite_benutzer_mit_dem_passenden_filter()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync();
        var maske = browser.Personen;
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(6);

        var verlauf = await maske.VerlaufslaengeAsync();
        await maske.OeffneAdresseAsync("#/personen?art=agent");
        await Expect(maske.Zeilen).ToHaveCountAsync(1);
        await Expect(maske.Namen).ToHaveTextAsync("Entwickler");
        await maske.ErwarteFenstertitelAsync("kanbanE – Benutzer");
        await Expect(maske.Filter("Agenten")).ToHaveAttributeAsync("aria-pressed", "true");
        Assert.That(maske.Adresse, Does.EndWith("#/benutzer?filter=agenten"));
        Assert.That(await maske.VerlaufslaengeAsync(), Is.EqualTo(verlauf + 1), "genau ein Eintrag für den Hashwechsel, keiner für die Weiterleitung");

        await maske.OeffneAdresseAsync("#/personen?art=agent&q=ent&seite=3");
        await Expect(maske.Zeilen).ToHaveCountAsync(1);
        await Expect(maske.Namen).ToHaveTextAsync("Entwickler");
        Assert.That(maske.Adresse, Does.EndWith("#/benutzer?filter=agenten"), "der Suchtext bleibt im Feld und verlässt die Adresse, die Seitenzahl entfällt");
        await Expect(maske.Suchfeld).ToHaveValueAsync("ent");

        await maske.OeffneAdresseAsync("#/personen?art=human");
        await Expect(maske.Zeilen).ToHaveCountAsync(6);
        await Expect(maske.Filter("Alle")).ToHaveAttributeAsync("aria-pressed", "true");
        Assert.That(maske.Adresse, Does.EndWith("#/benutzer"), "„human“ hat kein Gegenstück und wird „Alle“");
        await Expect(maske.Suchfeld).ToHaveValueAsync(""); // ein alter Link ohne Suchtext ist ein Stand ohne Suche

        await maske.OeffneAdresseAsync("#/personen?q=a%26filter%3Dstillgelegte&seite=2&next=//boese.example&art=agent&art=human");
        await Expect(maske.Suchfeld).ToHaveValueAsync("a&filter=stillgelegte");
        Assert.That(maske.Adresse, Does.EndWith("#/benutzer"), "die Adresse wird aus erlaubten Teilen neu gebaut, ein Fremdwert wirkt nie als Filter, und der Suchtext steht nicht in ihr");
        Assert.That(maske.Adresse, Does.Not.Contain("boese"));
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task Wenn_der_superadmin_die_seite_oeffnet_dann_sieht_er_in_dieser_stufe_dieselben_spalten_wie_mi()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var maske = browser.Personen;

        await maske.OeffneUeberKontomenueAsync();

        await Expect(maske.Zeilen).ToHaveCountAsync(6);
        await Expect(maske.AnmeldungDerZeile("al")).ToContainTextAsync("gelöscht");
        await Expect(maske.AnmeldungDerZeile("pk")).ToContainTextAsync("ohne");
        await Expect(maske.Kontoeintraege.Filter(new() { HasText = "Benutzer" })).ToHaveCountAsync(1);
    }

    [Test]
    public async Task Wenn_die_liste_laedt_leer_ist_oder_scheitert_dann_stehen_die_wortlaute_des_artboards_und_erneut_laden_traegt_den_fokus()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync();
        var maske = browser.Personen;
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(6);

        await maske.VerzoegereListeAsync(1500);
        await maske.Filter("Agenten").ClickAsync();
        await Expect(maske.Laedt).ToHaveTextAsync("Benutzer werden geladen …");
        await Expect(maske.Liste).ToBeHiddenAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(1);
        await maske.HebeAbfangenAufAsync();

        await maske.SucheAsync("zzz");
        await Expect(maske.Leer).ToHaveTextAsync("Keine Personen gefunden.");
        await Expect(maske.Liste).ToBeHiddenAsync();
        await maske.SucheAsync("");
        await Expect(maske.Zeilen).ToHaveCountAsync(1);

        await maske.BeantworteListeAsync(500, "{}");
        await maske.Filter("Stillgelegte").ClickAsync();
        await Expect(maske.Ladefehler).ToContainTextAsync("Die Benutzerliste konnte nicht geladen werden.");
        await Expect(maske.Filter("Stillgelegte")).ToBeFocusedAsync();
        await maske.HebeAbfangenAufAsync();
        await maske.Erneutladen.ClickAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(1);

        await maske.BeantworteListeAsync(500, "{}");
        await browser.NeuLadenAsync();
        await Expect(maske.Ladefehler).ToBeVisibleAsync();
        await Expect(maske.Erneutladen).ToBeFocusedAsync();
        Assert.That(await maske.SichtbarerSeitentextAsync(), Does.Not.Contain("jbauer"));
    }

    [Test]
    public async Task Wenn_ein_Altlink_Randleerraum_traegt_dann_wird_nur_der_gekuerzte_Suchtext_angefragt()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var maske = browser.Personen;
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(6);

        foreach (var (link, suchtext, kuerzel) in new[]
        {
            ("#/instanz/benutzer?q=%09bauer", "bauer", "jb"),
            ("#/personen?q=%09imhof", "imhof", "mi")
        })
        {
            var abrufe = await maske.SammleListenabrufeAsync(async () =>
            {
                await maske.OeffneAdresseAsync(link);
                await Expect(maske.Suchfeld).ToHaveValueAsync(suchtext);
                await Expect(maske.KuerzelDerZeilen).ToHaveTextAsync(new[] { kuerzel });
            });
            Assert.That(abrufe, Has.Count.EqualTo(1));
            Assert.That(abrufe[0], Does.EndWith($"&q={suchtext}"));
            Assert.That(maske.Adresse, Does.EndWith("#/benutzer"));
        }

        foreach (var link in new[] { "#/instanz/benutzer?q=bau%09er", "#/instanz/benutzer?q=bauer&q=jonas", "#/personen?q=%0A" })
        {
            await maske.OeffneAdresseAsync(link);
            await maske.ErwarteAdresseMitEndeAsync("#/benutzer");
            await Expect(maske.Suchfeld).ToHaveValueAsync("");
            await Expect(maske.Zeilen).ToHaveCountAsync(6);
            await Expect(maske.Ladefehler).ToBeHiddenAsync();
        }
    }

    [Test]
    public async Task Wenn_ein_alter_link_einen_ungueltigen_suchtext_traegt_dann_geht_er_an_den_server_und_die_seite_zeigt_den_suchfehler_statt_alle()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync();
        var maske = browser.Personen;
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(6);
        var ueberlang = new string('q', 65);

        foreach (var (altlink, gesendet) in new[]
        {
            ("#/personen?q=" + ueberlang, "q=" + ueberlang), ("#/personen?q=a%0Ab", "q=a%0Ab"),
            ("#/personen?art=agent&q=" + ueberlang, "q=" + ueberlang)
        })
        {
            var abrufe = await maske.SammleListenabrufeAsync(async () =>
            {
                await maske.OeffneAdresseAsync(altlink);
                await Expect(maske.Ladefehler).ToBeVisibleAsync();
            });

            Assert.That(abrufe, Has.Count.EqualTo(1), altlink);
            Assert.That(abrufe[0], Does.Contain(gesendet), "der ungültige Suchtext geht unverändert an den Server, der ihn abweist: " + altlink);
            await Expect(maske.Ladefehler).ToContainTextAsync("Die Benutzerliste konnte nicht geladen werden.");
            await Expect(maske.Liste).ToBeHiddenAsync();
            Assert.That(maske.Adresse, Does.Contain("#/benutzer").And.Not.Contain("#/personen").And.Not.Contain("q="), altlink);
            // Die Adresse trägt den Suchtext nicht mehr; eine andere Schreibweise derselben Seite (kein Hashwechsel sonst) ist die nächste Adresse.
            await maske.OeffneAdresseAsync("#/benutzer?seite=1");
            await Expect(maske.Zeilen).ToHaveCountAsync(6);
        }

        await maske.OeffneAdresseAsync("#/personen?q=" + new string('q', 64));
        await Expect(maske.Leer).ToHaveTextAsync("Keine Personen gefunden.");
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task Wenn_der_suchfehler_eines_alten_links_steht_dann_sendet_erneut_laden_dieselbe_suche_erneut_und_das_neuladen_verliert_sie()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync();
        var maske = browser.Personen;
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(6);
        var ueberlang = new string('q', 65);

        foreach (var (altlink, gesendet) in new[]
        {
            ("#/personen?q=" + ueberlang, "q=" + ueberlang), ("#/personen?q=a%0Ab", "q=a%0Ab"),
            ("#/personen?art=agent&q=" + ueberlang, "q=" + ueberlang)
        })
        {
            await maske.OeffneAdresseAsync(altlink);
            await Expect(maske.Ladefehler).ToBeVisibleAsync();

            for (var wiederholung = 1; wiederholung <= 2; wiederholung++)
            {
                var abrufe = await maske.SammleListenabrufeAsync(async () =>
                {
                    await maske.Erneutladen.ClickAsync();
                    await Expect(maske.Ladefehler).ToBeVisibleAsync();
                });

                Assert.That(abrufe, Has.Count.EqualTo(1), altlink + " · Erneut laden Nr. " + wiederholung);
                Assert.That(abrufe[0], Does.Contain(gesendet), "Erneut laden sendet dieselbe Suche: " + altlink);
                await Expect(maske.Liste).ToBeHiddenAsync();
            }

            // Angepasst (Matrix D3, Nacharbeit 2 von B0915): die Suche steht nie in der Adresse; das Neuladen verliert die abgewiesene Suche und zeigt den Stand der Adresse.
            Assert.That(maske.Adresse, Does.Not.Contain("q="), altlink);
            await browser.NeuLadenAsync();
            await Expect(maske.Ladefehler).ToBeHiddenAsync();
            await Expect(maske.Liste).ToBeVisibleAsync();
            await Expect(maske.Suchfeld).ToHaveValueAsync("");
            await maske.OeffneAdresseAsync("#/benutzer");
            await Expect(maske.Zeilen).ToHaveCountAsync(6);
        }

        // Dieselbe Adresse, von Hand geschrieben, ist kein Altlink: sie fällt auf „Alle“ zurück.
        await maske.OeffneAdresseAsync("#/benutzer?q=" + ueberlang);
        await Expect(maske.Zeilen).ToHaveCountAsync(6);

        var kanonischerSuchtext = new string('q', 64);
        var mitRand = Uri.EscapeDataString(" " + kanonischerSuchtext + " ");
        var abrufeMitKanonischemSuchtext = await maske.SammleListenabrufeAsync(async () =>
        {
            await maske.OeffneAdresseAsync("#/personen?q=" + mitRand);
            await Expect(maske.Leer).ToHaveTextAsync("Keine Personen gefunden.");
            await Expect(maske.Suchfeld).ToHaveValueAsync(kanonischerSuchtext);
        });
        Assert.That(abrufeMitKanonischemSuchtext, Has.Count.EqualTo(1));
        Assert.That(abrufeMitKanonischemSuchtext[0], Does.EndWith("&q=" + kanonischerSuchtext));
        Assert.That(maske.Adresse, Does.Not.Contain("q=").And.Not.Contain("#/personen"));
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task Wenn_ein_alter_link_kein_gueltiges_ziel_hat_dann_baut_die_seite_die_adresse_aus_erlaubten_teilen_neu()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync();
        var maske = browser.Personen;
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(6);

        await maske.OeffneAdresseAsync("#/personen?art=agent&q=Mira%20Imhof&proSeite=100000&next=//boese.example");

        await Expect(maske.Suchfeld).ToHaveValueAsync("Mira Imhof");
        await maske.ErwarteAdresseMitEndeAsync("#/benutzer?filter=agenten");
        Assert.That(maske.Adresse, Does.Not.Contain("boese").And.Not.Contain("proSeite"));
    }

    [TestCase(0)]
    [TestCase(100)]
    [TestCase(500)]
    public async Task Wenn_mi_pk_tippt_und_vor_oder_nach_der_eingabepause_stillgelegte_waehlt_dann_passen_feld_adresse_filter_und_liste_zusammen(int wartezeit)
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync();
        var maske = browser.Personen;
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(6);

        await maske.Suchfeld.PressSequentiallyAsync("pk");
        await maske.WarteAsync(wartezeit);
        await maske.Filter("Stillgelegte").ClickAsync();
        await maske.WarteAsync(600);

        await AssertZusammenAsync(maske, "pk", "Stillgelegte", "#/benutzer?filter=stillgelegte");
        // Angepasst (Matrix D3, Nacharbeit 2 von B0915): das Neuladen behält den Filter und verliert die Suche, die nie in der Adresse stand.
        await browser.NeuLadenAsync();
        await Expect(maske.Suchfeld).ToHaveValueAsync("");
        await Expect(maske.Filter("Stillgelegte")).ToHaveAttributeAsync("aria-pressed", "true");
        await maske.ErwarteAdresseMitEndeAsync("#/benutzer?filter=stillgelegte");
        await maske.Suchfeld.PressSequentiallyAsync("pk");
        await AssertZusammenAsync(maske, "pk", "Stillgelegte", "#/benutzer?filter=stillgelegte");
        await maske.Filter("Alle").ClickAsync();
        await maske.ErwarteAdresseMitEndeAsync("#/benutzer");
        await Expect(maske.Suchfeld).ToHaveValueAsync("pk");
        await Expect(maske.KuerzelDerZeilen).ToHaveTextAsync(["pk"]);
    }

    [Test]
    public async Task Wenn_die_seite_schmal_ist_dann_bleiben_die_spaltenkoepfe_fuer_beide_rollen_im_barrierefreiheitsbaum_und_sind_nur_optisch_weg()
    {
        foreach (var alsSuperadmin in new[] { false, true })
        {
            await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
            await using var browser = await verzeichnis.MeldeImBrowserAnAsync(alsSuperadmin, false, 360);
            var maske = browser.Personen;
            await maske.OeffneUeberKontomenueAsync();
            await Expect(maske.Zeilen).ToHaveCountAsync(6);

            // Der Superadmin mit Sitzung hat seit I0233 drei Spalten der Anmeldung mehr (Matrix D1: für mi gibt es sie nicht).
            string[] erwartet = ["Name", "Kürzel", "Art", "Anmeldung", "Aktionen"];
            if (alsSuperadmin)
            {
                erwartet = ["Name", "Kürzel", "Art", "Anmeldung", "Anmeldename", "Zustand", "Anlegedatum", "Aktionen"];
            }

            await Expect(maske.SpaltenkoepfeImBaum).ToHaveTextAsync(erwartet);
            Assert.That(await maske.BreiteDerKopfzeileAsync(), Is.LessThanOrEqualTo(1), "die Köpfe sind optisch nicht zu sehen");
            await Expect(maske.ZellenMitText("entw", "Nicht anwendbar für Agenten")).ToHaveCountAsync(1);
            await Expect(maske.ZellenMitText("pk", "ohne")).ToHaveCountAsync(1);
            // Der Superadmin hat zusätzlich die Zelle „Zustand“ mit demselben Wort: gezählt wird die Zelle der Spalte „Anmeldung“.
            await Expect(maske.AnmeldungDerZeile("al").Filter(new() { HasText = "gelöscht" })).ToHaveCountAsync(1);
            Assert.That(await maske.ScrolltWaagerechtAsync(), Is.False);
        }
    }

    [Test]
    public async Task Wenn_die_liste_laedt_dann_sagt_die_bestehende_ansageregion_den_ladehinweis_und_danach_einmal_trefferzahl_oder_leertext_ohne_den_fokus_zu_bewegen()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync();
        var maske = browser.Personen;
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(6);
        await Expect(maske.Ansage).ToHaveAttributeAsync("role", "status");
        await Expect(maske.Ansage).ToHaveTextAsync("6 Personen gefunden.");
        await maske.BeobachteAnsagenAsync();

        await maske.VerzoegereListeAsync(1500);
        await maske.Filter("Agenten").ClickAsync();
        await Expect(maske.Ansage).ToHaveTextAsync("Benutzer werden geladen …");
        await Expect(maske.Ansage).ToHaveTextAsync("1 Person gefunden.");
        await Expect(maske.Filter("Agenten")).ToBeFocusedAsync();
        await maske.HebeAbfangenAufAsync();

        await maske.SucheAsync("zzz");
        await Expect(maske.Ansage).ToHaveTextAsync("Keine Personen gefunden.");
        await Expect(maske.Filter("Agenten")).Not.ToBeFocusedAsync();
        Assert.That(await maske.AnsagenAsync(), Is.EqualTo(new[]
        {
            "Benutzer werden geladen …", "1 Person gefunden.", "Benutzer werden geladen …", "Keine Personen gefunden."
        }), "jede Ladung wird genau einmal angekündigt und einmal aufgelöst");
        await Expect(maske.Suchfeld).ToBeFocusedAsync();
    }

    [Test]
    public async Task Wenn_erneut_laden_die_liste_holt_dann_wartet_der_fokus_auf_der_ueberschrift_und_nie_auf_body()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync();
        var maske = browser.Personen;
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(6);
        await maske.BeantworteListeAsync(500, "{}");
        await maske.Filter("Agenten").ClickAsync();
        await Expect(maske.Ladefehler).ToBeVisibleAsync();
        await maske.HebeAbfangenAufAsync();

        await maske.Erneutladen.ClickAsync();

        await Expect(maske.Zeilen).ToHaveCountAsync(1);
        Assert.That(await maske.FokusIdAsync(), Is.EqualTo("personen-titel"));
    }

    private static async Task AssertZusammenAsync(Personenmaske maske, string suchtext, string filter, string adresse)
    {
        await Expect(maske.Suchfeld).ToHaveValueAsync(suchtext);
        await Expect(maske.Filter(filter)).ToHaveAttributeAsync("aria-pressed", "true");
        await maske.ErwarteAdresseMitEndeAsync(adresse);
        await Expect(maske.Leer).ToHaveTextAsync("Keine Personen gefunden.");
        await Expect(maske.Liste).ToBeHiddenAsync();
    }
}
