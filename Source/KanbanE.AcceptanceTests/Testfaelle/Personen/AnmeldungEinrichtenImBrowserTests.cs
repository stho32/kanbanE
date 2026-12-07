using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Treiber;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

// B0679, B0680, B0681 (R00059 US-1 bis US-3, Artboard D0015 #anmeldung-einrichten-*, Angriffsmatrix I0206 O1–O3, O7–O9, F2, W8, H4): nur Browser-Eigenes —
// Zeilenaktion je Recht, Dialog mit Fokus, Senden genau einmal, Abbrechen und Esc ohne Anfrage, Abweisungen am Feld und im Dialog, Fremdtext,
// Erstpasswort nirgends, Ausweg und Verlauf. Die Fachregeln selbst laufen über den Interactor und die API (AnmeldungEinrichtenApiTests).
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class AnmeldungEinrichtenImBrowserTests
{
    private const string Fremdtext = "<img src=x onerror=\"window.__x=1\">";
    private const string Marke = "Marke-199-Erstpasswort-x";

    [Test]
    public async Task US1_Hot_Path_Wenn_der_Superadmin_bei_Paula_Koch_die_Anmeldung_einrichtet_dann_steht_die_Zeile_auf_mit_und_pkoch_meldet_sich_an()
    {
        await using var welt = await AnmeldungEinrichten.GegebenDerAbgebildeteMenschPkAsync();
        await using var browser = await welt.ImBrowserAsync(true);
        var personen = browser.Personen;
        var dialog = browser.Einrichten;
        await Expect(personen.AnmeldungDerZeile("pk")).ToContainTextAsync("ohne");
        var zeilenVorher = await personen.Zeilen.CountAsync();

        await dialog.OeffneAsync("pk");

        await Expect(dialog.Titel).ToHaveTextAsync("Anmeldung einrichten");
        await Expect(dialog.Person).ToHaveTextAsync("Paula Koch (pk)");
        await Expect(dialog.Wechselhinweis).ToHaveTextAsync("Paula Koch muss beim ersten Anmelden ein eigenes Passwort wählen.");
        await Expect(dialog.Anmeldename).ToBeFocusedAsync();
        await Expect(dialog.Passwort).ToHaveAttributeAsync("autocomplete", "new-password");
        await dialog.Anmeldename.FillAsync("pkoch");
        await dialog.VorschlagKnopf.ClickAsync();
        var erstpasswort = await dialog.Passwort.InputValueAsync();
        Assert.That(erstpasswort, Has.Length.EqualTo(20), "der Vorschlag entsteht im Browser");
        await Expect(dialog.PasswortHilfe).ToHaveTextAsync("20 Zeichen erzeugt. Kopiere das Erstpasswort, bevor du die Anmeldung einrichtest.");
        await Expect(dialog.KopierenKnopf).ToBeVisibleAsync();

        await dialog.EinrichtenKnopf.ClickAsync();

        await Expect(dialog.Dialog).ToBeHiddenAsync();
        await Expect(personen.Status).ToHaveTextAsync("Anmeldung für Paula Koch (pk) eingerichtet.");
        await Expect(personen.AnmeldungDerZeile("pk")).ToContainTextAsync("mit");
        await Expect(personen.AnmeldungDerZeile("pk")).Not.ToContainTextAsync("ohne");
        Assert.That(await personen.Zeilen.CountAsync(), Is.EqualTo(zeilenVorher), "keine neue Person");
        Assert.That(await personen.AktionenDerZeileAsync("pk"), Is.EqualTo(new[] { "kuerzel", "passwort", "verlauf", "loeschen" }),
            "nach dem Einrichten die Verwaltung statt „Anmeldung einrichten“, beide Gruppen nie in einer Zeile");
        Assert.That(await dialog.FokusKuerzelAsync(), Is.EqualTo("pk"), "der Fokus steht auf der Zeile von pk, nicht auf der verschwundenen Aktion");
        Assert.That(await dialog.Passwort.InputValueAsync(), Is.Empty, "das Erstpasswort ist nach dem Erfolg geleert");
        await personen.Filter("Ohne Anmeldung").ClickAsync();
        await Expect(personen.ZeileMitKuerzel("pk")).ToHaveCountAsync(0);
        await personen.Filter("Mit Anmeldung").ClickAsync();
        await Expect(personen.ZeileMitKuerzel("pk")).ToHaveCountAsync(1);

        var anmeldung = await welt.AnmeldungAsync("pkoch", erstpasswort);
        Assert.That(anmeldung.Status, Is.EqualTo(200), "Positivkontrolle: das Erstpasswort aus dem Dialog gilt");
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task O1_F2_Wenn_Superadmin_und_mi_alle_Zeilen_ansehen_dann_traegt_nur_bei_dem_Superadmin_jeder_aktive_abgebildete_Mensch_die_Aktion()
    {
        await using var welt = await AnmeldungEinrichten.GegebenDerAbgebildeteMenschPkAsync();
        await welt.RichteEinAsync("k4", "k4name", AnmeldungEinrichten.Erstpasswort, welt.Superadmin);

        await using (var mi = await welt.ImBrowserAsync(false))
        {
            await Expect(mi.Personen.Zeilen).ToHaveCountAsync(15);
            Assert.That(await mi.Einrichten.AlleAktionen.CountAsync(), Is.Zero, "mi: keine Zeile trägt die Aktion");
        }

        await using var superadmin = await welt.ImBrowserAsync(true);
        await Expect(superadmin.Personen.Zeilen).ToHaveCountAsync(15);
        Assert.That((await superadmin.Einrichten.KuerzelMitAktionAsync()).Order(), Is.EqualTo(new[] { "k1", "k2", "k3", "pk", "qa" }),
            "aktive Menschen ohne Anmeldung; nie Agent, Benutzer, Stillgelegte (hk), gelöschter Benutzer (tk) oder k4 mit Anmeldung");
        Assert.That(await superadmin.Personen.AktionenDerZeileAsync("pk"), Is.EqualTo(new[] { "kuerzel", "einrichten", "zustand" }),
            "Reihenfolge: Kürzel ändern, Anmeldung einrichten, Stilllegen");
        Assert.That(await superadmin.Personen.AktionenDerZeileAsync("k4"), Is.EqualTo(new[] { "kuerzel", "passwort", "verlauf", "loeschen" }));
        Assert.That(await superadmin.Personen.AktionenDerZeileAsync("hk"), Is.EqualTo(new[] { "kuerzel", "zustand" }));
        Assert.That(await superadmin.Personen.AktionenDerZeileAsync("entw"), Is.EqualTo(new[] { "kuerzel", "zustand" }));
        foreach (var filter in new[] { "Alle", "Ohne Anmeldung", "Mit Anmeldung", "Agenten", "Stillgelegte" })
        {
            await superadmin.Personen.Filter(filter).ClickAsync();
            await Expect(superadmin.Personen.Seite).ToBeVisibleAsync();
            var zeilen = await superadmin.Einrichten.KuerzelMitAktionAsync();
            Assert.That(zeilen, Is.SubsetOf(new[] { "k1", "k2", "k3", "pk", "qa" }), filter);
        }
    }

    [Test]
    public async Task O3_Wenn_Esc_oder_Abbrechen_gedrueckt_wird_dann_geht_nichts_an_den_Server_der_Fokus_kehrt_zurueck_und_das_Erstpasswort_ist_weg()
    {
        await using var welt = await AnmeldungEinrichten.GegebenDerAbgebildeteMenschPkAsync();
        await using var browser = await welt.ImBrowserAsync(true);
        var dialog = browser.Einrichten;

        var anfragen = await dialog.SammleAnfragenAsync(async () =>
        {
            await dialog.OeffneAsync("qa");
            await dialog.FuelleAusAsync("qaname", Marke);
            await browser.Personen.DrueckeAsync("Escape");
            await Expect(dialog.Dialog).ToBeHiddenAsync();
            Assert.That(await dialog.FokusKuerzelAsync(), Is.EqualTo("qa"), "Esc gibt den Fokus an den Auslöser zurück");
            Assert.That(await dialog.FokusAktionAsync(), Is.EqualTo("einrichten"));
            await dialog.OeffneAsync("qa");
            Assert.That(await dialog.Anmeldename.InputValueAsync(), Is.Empty);
            Assert.That(await dialog.Passwort.InputValueAsync(), Is.Empty, "ein geschlossener Dialog behält kein Erstpasswort");
            await dialog.FuelleAusAsync("qaname", Marke);
            await dialog.AbbrechenKnopf.ClickAsync();
            await Expect(dialog.Dialog).ToBeHiddenAsync();
            Assert.That(await dialog.FokusKuerzelAsync(), Is.EqualTo("qa"));
        });

        Assert.That(anfragen, Is.Empty, "Esc und Abbrechen senden nichts");
        var gespeichert = await browser.Personen.SpeicherUndVerlaufAsync();
        Assert.That(gespeichert, Does.Not.Contain(Marke).And.Not.Contain("Marke-199"), "das Erstpasswort steht in keinem Speicher, keiner Adresse, keinem Verlaufszustand");
        Assert.That(await welt.AnzahlBenutzerzeilenAsync("qa"), Is.Zero);
    }

    [Test]
    public async Task W8_O3_Wenn_Einrichten_doppelt_geklickt_und_per_Enter_gesendet_wird_dann_geht_genau_eine_Anfrage_raus_und_waehrend_des_Sendens_ist_alles_gesperrt()
    {
        await using var welt = await AnmeldungEinrichten.GegebenDerAbgebildeteMenschPkAsync();
        await using var browser = await welt.ImBrowserAsync(true);
        var dialog = browser.Einrichten;
        await dialog.VerzoegereAntwortAsync(1500);
        await dialog.OeffneAsync("pk");
        await dialog.FuelleAusAsync("pkoch", AnmeldungEinrichten.Erstpasswort);

        var anfragen = await dialog.SammleAnfragenAsync(async () =>
        {
            await dialog.EinrichtenKnopf.DblClickAsync();
            await Expect(dialog.Sendestatus).ToHaveTextAsync("Anmeldung wird eingerichtet …");
            await dialog.Passwort.PressAsync("Enter");
            await dialog.VorschlagKnopf.ClickAsync(new() { Force = true });
            Assert.That(await dialog.Passwort.InputValueAsync(), Is.EqualTo(AnmeldungEinrichten.Erstpasswort), "während des Sendens ändert der Vorschlag das Feld nicht");
            await Expect(dialog.Dialog).ToBeHiddenAsync();
        });

        Assert.That(anfragen, Has.Count.EqualTo(1), "Doppelklick und Enter senden genau einmal");
        Assert.That(await welt.AnzahlBenutzerzeilenAsync("pk"), Is.EqualTo(1));
    }

    [Test]
    public async Task US3_Wenn_der_Anmeldename_vergeben_oder_das_Passwort_falsch_ist_dann_steht_die_Meldung_am_Feld_und_die_Eingaben_bleiben()
    {
        await using var welt = await AnmeldungEinrichten.GegebenDerAbgebildeteMenschPkAsync();
        await using var browser = await welt.ImBrowserAsync(true);
        var dialog = browser.Einrichten;
        await dialog.OeffneAsync("pk");

        await dialog.FuelleAusAsync("jb", Marke);
        await dialog.EinrichtenKnopf.ClickAsync();

        await Expect(dialog.AnmeldenameFehler).ToHaveTextAsync("Dieser Anmeldename ist schon vergeben. Wähle einen anderen.");
        await Expect(dialog.Anmeldename).ToBeFocusedAsync();
        await Expect(dialog.Anmeldename).ToHaveAttributeAsync("aria-invalid", "true");
        Assert.That(await dialog.Passwort.InputValueAsync(), Is.EqualTo(Marke), "die Eingaben bleiben stehen");
        await Expect(dialog.EinrichtenKnopf).ToBeVisibleAsync();
        Assert.That(await welt.AnzahlBenutzerzeilenAsync("pk"), Is.Zero, "pk bleibt ohne Anmeldung");

        await dialog.Anmeldename.FillAsync("p koch");
        await dialog.EinrichtenKnopf.ClickAsync();
        await Expect(dialog.AnmeldenameFehler).ToContainTextAsync("1 bis 64 Zeichen");
        await dialog.Anmeldename.FillAsync("pkoch");
        await dialog.Passwort.FillAsync("kurz");
        await dialog.EinrichtenKnopf.ClickAsync();
        await Expect(dialog.PasswortFehler).ToHaveTextAsync("Das Erstpasswort ist zu kurz. Verwende mindestens 12 Zeichen.");
        await Expect(dialog.Passwort).ToBeFocusedAsync();
        await Expect(dialog.AnmeldenameFehler).ToBeHiddenAsync();
        await dialog.Passwort.FillAsync(new string('x', 129));
        await dialog.EinrichtenKnopf.ClickAsync();
        await Expect(dialog.PasswortFehler).ToHaveTextAsync("Das Erstpasswort ist zu lang. Verwende höchstens 128 Zeichen.");
        await dialog.Passwort.FillAsync(AnmeldungEinrichten.Erstpasswort);
        await dialog.EinrichtenKnopf.ClickAsync();
        await Expect(dialog.Dialog).ToBeHiddenAsync();
        Assert.That(await welt.AnzahlBenutzerzeilenAsync("pk"), Is.EqualTo(1), "Positivkontrolle: derselbe Dialog gelingt nach der Korrektur");
    }

    [TestCase("hat-benutzer", "Diese Person hat bereits eine Anmeldung. Schließe den Dialog.")]
    [TestCase("stillgelegt", "Diese Person ist stillgelegt. Schließe den Dialog und prüfe ihren Status in der Liste.")]
    [TestCase("geloescht", "Der Benutzer dieser Person wurde gelöscht. Hier lässt sich keine Anmeldung einrichten.")]
    [TestCase("unbekannt", "Diese Person wurde nicht gefunden. Prüfe die Personenliste.")]
    public async Task O9_Wenn_sich_der_Stand_der_Person_hinter_der_Liste_aendert_dann_meldet_der_Dialog_es_und_Schliessen_laedt_die_Liste_neu(string stand, string meldung)
    {
        await using var welt = await AnmeldungEinrichten.GegebenDerAbgebildeteMenschPkAsync();
        await using var browser = await welt.ImBrowserAsync(true);
        var dialog = browser.Einrichten;
        await Expect(dialog.Aktion("k1")).ToBeVisibleAsync();
        switch (stand)
        {
            case "hat-benutzer":
                Assert.That((await welt.RichteEinAsync("k1", "andere", AnmeldungEinrichten.Erstpasswort, welt.Superadmin)).Status, Is.EqualTo(201));
                break;
            case "stillgelegt":
                Assert.That((await welt.LegeStillAsync("k1")).Status, Is.EqualTo(200));
                break;
            case "geloescht":
                Assert.That((await welt.RichteEinAsync("k1", "andere", AnmeldungEinrichten.Erstpasswort, welt.Superadmin)).Status, Is.EqualTo(201));
                Assert.That((await welt.LoescheBenutzerAsync("k1")).Status, Is.EqualTo(200));
                break;
            default:
                Assert.That((await welt.BenenneKuerzelUmAsync("k1", "kx")).Status, Is.EqualTo(200));
                break;
        }

        await dialog.OeffneAsync("k1");
        await dialog.FuelleAusAsync("kname", AnmeldungEinrichten.Erstpasswort);
        await dialog.EinrichtenKnopf.ClickAsync();

        await Expect(dialog.Meldung).ToHaveTextAsync(meldung);
        await Expect(dialog.Meldung).ToBeFocusedAsync();
        await Expect(dialog.EinrichtenKnopf).ToBeHiddenAsync();
        await Expect(dialog.AbbrechenKnopf).ToHaveTextAsync("Schließen");
        Assert.That(await dialog.Passwort.InputValueAsync(), Is.EqualTo(AnmeldungEinrichten.Erstpasswort), "die Eingaben bleiben bis zum Schließen");
        await dialog.AbbrechenKnopf.ClickAsync();
        await Expect(dialog.Dialog).ToBeHiddenAsync();
        await Expect(dialog.Aktion("k1")).ToHaveCountAsync(0);
        Assert.That(await dialog.Passwort.InputValueAsync(), Is.Empty, "nach dem Schließen ist das Erstpasswort weg");
        if (stand == "hat-benutzer")
        {
            await Expect(browser.Personen.AnmeldungDerZeile("k1")).ToContainTextAsync("mit");
        }
    }

    [Test]
    public async Task O9_Wenn_der_Server_jeden_Code_der_Beschreibung_des_Wegs_antwortet_dann_steht_im_Dialog_ein_Text_mit_Wortlaut_und_ein_unbekannter_Code_mit_seinem_Code()
    {
        await using var welt = await AnmeldungEinrichten.GegebenDerAbgebildeteMenschPkAsync();
        var dokument = await new BeschreibungApi(welt.Instanz).DokumentAsync();
        var antworten = dokument.GetProperty("paths").GetProperty("/api/personen/{kuerzel}/anmeldung").GetProperty("post").GetProperty("responses");
        var faelle = new List<(int Status, string Code)>();
        foreach (var antwort in antworten.EnumerateObject().Where(eintrag => eintrag.Name is not ("201" or "401")))
        {
            var beschreibung = antwort.Value.GetProperty("description").GetString() ?? "";
            // passwort.wechsel-erforderlich fängt die Seite selbst ab (seite.frage führt zur Pflichtseite, Prüfliste Oberfläche); die Codes „einrichtung.…“ gelten für die ganze
            // Instanz vor ihrer Einrichtung, in der es keine angemeldete Seite gibt. Der Dialog zeigt sie nie.
            faelle.AddRange(beschreibung.Split(" | ").Where(code => code != "passwort.wechsel-erforderlich" && !code.StartsWith("einrichtung.", StringComparison.Ordinal)).Select(code => (int.Parse(antwort.Name, System.Globalization.CultureInfo.InvariantCulture), code)));
        }

        Assert.That(faelle.Select(fall => fall.Code), Is.SupersetOf(new[]
        {
            "anfrage.ungueltig", "anmeldename.ungueltig", "passwort.zu-kurz", "passwort.zu-lang", "recht.fehlt", "person.unbekannt", "person.ist-agent",
            "person.hat-benutzer", "benutzer.geloescht", "person.stillgelegt", "benutzer.anmeldename-vergeben", "anfrage.zu-gross", "anfrage.kein-json"
        }), "Positivkontrolle: die Beschreibung nennt die Codes des Wegs");
        faelle.Add((409, "noch.unbekannt"));
        await using var browser = await welt.ImBrowserAsync(true);
        var dialog = browser.Einrichten;
        var meldungsstellen = dialog.Dialog.Locator("#einrichten-meldung:not([hidden]), #einrichten-anmeldename-fehler:not([hidden]), #einrichten-passwort-fehler:not([hidden])");

        foreach (var (status, code) in faelle)
        {
            await dialog.BeantworteAsync(status, $$"""{"fehler":"{{code}}"}""");
            await dialog.OeffneAsync("k1");
            await dialog.FuelleAusAsync("kname", AnmeldungEinrichten.Erstpasswort);
            await dialog.EinrichtenKnopf.ClickAsync();

            try
            {
                await Expect(meldungsstellen).ToHaveCountAsync(1);
            }
            catch (Microsoft.Playwright.PlaywrightException fehler)
            {
                throw new AssertionException($"{status} {code}: {fehler.Message}");
            }

            var text = (await meldungsstellen.InnerTextAsync()).Trim();
            Assert.That(text, Is.Not.Empty, $"{status} {code}: nie leer");
            Assert.That(text, Does.Not.Contain("undefined").And.Not.Contain("null"), $"{status} {code}");
            if (code == "noch.unbekannt")
            {
                Assert.That(text, Does.Contain("Fehlercode: noch.unbekannt"), "ein unbekannter Code steht mit seinem Code im Dialog");
            }
            else
            {
                Assert.That(text, Does.Not.Contain("Fehlercode:"), $"{status} {code}: jeder beschriebene Code hat einen eigenen Wortlaut");
            }

            Assert.That(await dialog.Passwort.InputValueAsync(), Is.EqualTo(AnmeldungEinrichten.Erstpasswort), $"{status} {code}: die Eingaben bleiben");
            await dialog.AbbrechenKnopf.ClickAsync();
            await Expect(dialog.Dialog).ToBeHiddenAsync();
            await dialog.EntferneRoutenAsync();
        }

        await dialog.BeantworteAsync(401, """{"fehler":"anmeldung.erforderlich"}""");
        await dialog.OeffneAsync("k1");
        await dialog.FuelleAusAsync("kname", AnmeldungEinrichten.Erstpasswort);
        await dialog.EinrichtenKnopf.ClickAsync();
        await Expect(dialog.Dialog).ToBeHiddenAsync();
        await Expect(browser.Personen.Anmeldeseite).ToBeVisibleAsync();
        Assert.That(await dialog.Passwort.InputValueAsync(), Is.Empty, "401: das Erstpasswort ist mit dem Dialog weg");
        Assert.That(await welt.AnzahlBenutzerzeilenAsync("k1"), Is.Zero, "keine Antwort war echt: nichts geschrieben");
    }

    [Test]
    public async Task US1_Wenn_die_Einrichtung_nicht_bestaetigt_wird_dann_gibt_es_kein_zweites_Senden_und_Schliessen_laedt_die_Liste_neu()
    {
        await using var welt = await AnmeldungEinrichten.GegebenDerAbgebildeteMenschPkAsync();
        await using var browser = await welt.ImBrowserAsync(true);
        var dialog = browser.Einrichten;
        await dialog.BrichAbAsync();
        await dialog.OeffneAsync("pk");
        await dialog.FuelleAusAsync("pkoch", AnmeldungEinrichten.Erstpasswort);

        var anfragen = await dialog.SammleAnfragenAsync(async () =>
        {
            await dialog.EinrichtenKnopf.ClickAsync();
            await Expect(dialog.Meldung).ToHaveTextAsync("Die Einrichtung konnte nicht bestätigt werden. Schließe den Dialog und prüfe in der Liste, ob die Anmeldung eingerichtet wurde.");
            await Expect(dialog.EinrichtenKnopf).ToBeHiddenAsync();
            await dialog.Passwort.PressAsync("Enter");
        });

        Assert.That(anfragen, Has.Count.EqualTo(1), "kein erneutes Senden");
        await dialog.EntferneRoutenAsync();
        Assert.That((await welt.RichteEinAsync("pk", "pkoch", AnmeldungEinrichten.Erstpasswort, welt.Superadmin)).Status, Is.EqualTo(201), "die Einrichtung ging doch durch");
        await dialog.AbbrechenKnopf.ClickAsync();
        await Expect(dialog.Dialog).ToBeHiddenAsync();
        await Expect(browser.Personen.AnmeldungDerZeile("pk")).ToContainTextAsync("mit");
    }

    [Test]
    public async Task O2_Wenn_der_Name_Markup_enthaelt_dann_steht_er_in_Dialog_und_Statuszeile_nur_als_Text()
    {
        await using var welt = await AnmeldungEinrichten.GegebenDerAbgebildeteMenschPkAsync();
        await welt.GegebenEinePersonAsync("xs", Fremdtext, "human");
        await using var browser = await welt.ImBrowserAsync(true);
        var dialog = browser.Einrichten;

        await dialog.OeffneAsync("xs");
        await Expect(dialog.Person).ToHaveTextAsync($"{Fremdtext} (xs)");
        await Expect(dialog.Wechselhinweis).ToContainTextAsync(Fremdtext);
        await dialog.FuelleAusAsync("xsname", AnmeldungEinrichten.Erstpasswort);
        await dialog.EinrichtenKnopf.ClickAsync();

        await Expect(dialog.Dialog).ToBeHiddenAsync();
        await Expect(browser.Personen.Status).ToHaveTextAsync($"Anmeldung für {Fremdtext} (xs) eingerichtet.");
        Assert.That(await browser.Personen.MarkeGesetztAsync(), Is.False, "das Markup lief nie");
        Assert.That(await browser.Personen.ElementeAusServertextAsync(), Is.Zero);
    }
}
