using System.Text.Json;
using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Treiber;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

// R00094 K1 bis K3, Angriffsmatrix-I0233 Zeilen A4 bis A6 und A8, Prüfliste Oberfläche: der Superadmin setzt in der Zeile ein Passwort, liest den Verlauf und löscht;
// die Aktionen stehen nur dort, wo Zustand und Recht sie erlauben — für mi gibt es sie nicht (nicht erzeugt, nicht versteckt), und der Server weist ab, was die Oberfläche nicht zeigt.
[TestFixture]
[Category("Akzeptanz")]
public class ZeilenverwaltungImBrowserTests
{
    private const string NeuesPasswort = "Neues-Erstpasswort-2026";

    // K1 (Tabelle aller sechs Zeilen beider Sichten) und A5: der Superadmin sieht die Aktionen genau in den Zeilen, in denen sie gelten.
    [TestCase(1120)]
    [TestCase(360)]
    public async Task Wenn_der_superadmin_die_seite_oeffnet_dann_stehen_passwort_verlauf_und_loeschen_genau_in_den_erlaubten_zeilen(int breite)
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true, false, breite);
        var maske = browser.Personen;

        await maske.OeffneUeberKontomenueAsync();

        await Expect(maske.Zeilen).ToHaveCountAsync(6);
        var erwartet = new Dictionary<string, string[]>
        {
            ["sa"] = ["verlauf"], ["mi"] = ["passwort", "verlauf", "loeschen"], ["jb"] = ["passwort", "verlauf", "loeschen"],
            ["al"] = ["verlauf"], ["pk"] = [], ["entw"] = []
        };
        foreach (var (kuerzel, soll) in erwartet)
        {
            var aktionen = (await maske.AktionenDerZeileAsync(kuerzel)).Where(aktion => aktion is "passwort" or "verlauf" or "loeschen");
            Assert.That(aktionen, Is.EqualTo(soll), kuerzel);
        }

        Assert.That(await maske.AktionenDerZeileAsync("mi"), Is.EqualTo(new[] { "kuerzel", "passwort", "verlauf", "loeschen" }), "Reihenfolge nach Artboard D0015");
        await Expect(maske.Aktionsknopf("jb", "passwort")).ToHaveAccessibleNameAsync("Passwort setzen · Jonas Bauer");
        await Expect(maske.Aktionsknopf("jb", "verlauf")).ToHaveAccessibleNameAsync("Verlauf · Jonas Bauer");
        await Expect(maske.Aktionsknopf("jb", "loeschen")).ToHaveAccessibleNameAsync("Löschen · Jonas Bauer");
        await Expect(maske.Aktionsknopf("jb", "passwort")).ToHaveAttributeAsync("aria-haspopup", "dialog");
        Assert.That(await maske.ScrolltWaagerechtAsync(), Is.False);
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    // K1 für mi und A5: kein Knopf in keiner Zeile — Elementzählung 0, nicht „gesperrt“, nicht „versteckt“; der Skriptaufruf scheitert am Server.
    [TestCase(1120)]
    [TestCase(360)]
    public async Task Wenn_mi_die_seite_oeffnet_dann_gibt_es_die_drei_aktionen_in_keiner_zeile_und_der_server_weist_den_skriptaufruf_ab(int breite)
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(false, false, breite);
        var maske = browser.Personen;

        await maske.OeffneUeberKontomenueAsync();

        await Expect(maske.Zeilen).ToHaveCountAsync(6);
        await Expect(maske.VerwaltungsknoepfeImDokument).ToHaveCountAsync(0);
        var dokument = await maske.BehaltenesAsync();
        Assert.That(dokument, Does.Not.Contain("data-aktion=\"passwort\"").And.Not.Contain("data-aktion=\"verlauf\"").And.Not.Contain("data-aktion=\"loeschen\""),
            "nicht erzeugt: weder gesperrt noch versteckt");
        Assert.That(await maske.Seite.Locator("#personen-zeilen").GetByText(new Regex("Passwort setzen|Verlauf|Löschen")).CountAsync(), Is.Zero);
        Assert.That(await maske.RufeAusDerKonsoleAsync("PUT", "/api/benutzer/jb/passwort", $$"""{"neues":"{{NeuesPasswort}}"}"""), Is.EqualTo(403));
        Assert.That(await maske.RufeAusDerKonsoleAsync("DELETE", "/api/benutzer/jb"), Is.EqualTo(403));
        Assert.That(await maske.RufeAusDerKonsoleAsync("GET", "/api/benutzer/jb/verlauf"), Is.EqualTo(403));
        Assert.That(browser.Konsolenfehler.Where(text => !text.Contains("403", StringComparison.Ordinal)), Is.Empty);
        await maske.LadeNeuAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(6);
        Assert.That((await verzeichnis.SendeAsync(PersonenApi.Liste("", verzeichnis.CookieDesSuperadmins))).Inhalt, Does.Contain("\"jb\""),
            "Positivkontrolle: jb gibt es weiter, der Aufruf hat nichts gelöscht");
    }

    // Die eine Regel der Zeile (fail-closed): ohne ausdrückliche Anmeldung gibt es nichts, ein unbekannter Zustand lässt nur den Verlauf zu, der Superadmin nie Passwort und Löschen, und nur ein ausdrückliches „kein Superadmin“ öffnet sie.
    [Test]
    public async Task Wenn_die_antwort_unbekannte_oder_fehlende_anmeldeangaben_nennt_dann_bietet_die_regel_nichts_oder_nur_den_verlauf_an()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var maske = browser.Personen;
        await maske.OeffneUeberKontomenueAsync();

        var angebote = await maske.Seite.Page.EvaluateAsync<string[][]>("""
            () => [
              { kuerzel: 'a', name: 'A' },
              { kuerzel: 'b', name: 'B', anmeldung: null },
              { kuerzel: 'c', name: 'C', anmeldung: [] },
              { kuerzel: 'd', name: 'D', anmeldung: 'aktiv' },
              { kuerzel: 'e', name: 'E', anmeldung: { zustand: 'aktiv', istSuperadmin: false } },
              { kuerzel: 'f', name: 'F', anmeldung: { zustand: 'unbekannt', istSuperadmin: false } },
              { kuerzel: 'g', name: 'G', anmeldung: { zustand: 'geloescht', istSuperadmin: false } },
              { kuerzel: 'h', name: 'H', anmeldung: { zustand: 'aktiv', istSuperadmin: true } },
              { kuerzel: 'i', name: 'I', anmeldung: { zustand: 'aktiv', istSuperadmin: 'false' } },
              { kuerzel: 'j', name: 'J', anmeldung: { zustand: 'muss-passwort-aendern', istSuperadmin: false } }
            ].map(eintrag => window.kanbanE.personenVerwaltung.aktionenFuer(eintrag).map(vorgabe => vorgabe.aktion))
            """);

        Assert.That(angebote.Select(zeile => string.Join(",", zeile)), Is.EqualTo(new[]
        {
            "", "", "", "", "passwort,verlauf,loeschen", "verlauf", "verlauf", "verlauf", "verlauf", "passwort,verlauf,loeschen"
        }));
    }

    // A4: die Ausnahmen gelten dem Merkmal Superadmin, nicht dem Text „sa“.
    [Test]
    public async Task Wenn_der_superadmin_ein_anderes_kuerzel_traegt_dann_fehlen_passwort_und_loeschen_an_seiner_zeile_und_nicht_an_anderen()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        var gewechselt = await verzeichnis.SendeAsync(KuerzelApi.Wechsel("sa", KuerzelApi.Bestaetigt("xx"), verzeichnis.CookieDesSuperadmins));
        Assert.That(gewechselt.Status, Is.EqualTo(200), gewechselt.Inhalt);
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var maske = browser.Personen;

        await maske.OeffneUeberKontomenueAsync();

        await Expect(maske.Zeilen).ToHaveCountAsync(6);
        Assert.That((await maske.AktionenDerZeileAsync("xx")).Where(aktion => aktion is "passwort" or "verlauf" or "loeschen"), Is.EqualTo(new[] { "verlauf" }));
        Assert.That((await maske.AktionenDerZeileAsync("mi")).Where(aktion => aktion is "passwort" or "verlauf" or "loeschen"),
            Is.EqualTo(new[] { "passwort", "verlauf", "loeschen" }));
    }

    // K2: neues Erstpasswort bei jb — Anmeldung damit mit Wechselpflicht, Zustand in der Zeile, Eintrag im Verlauf, Fokus zurück auf den Knopf.
    [TestCase(false, 1120)]
    [TestCase(true, 360)]
    public async Task Wenn_der_superadmin_bei_jb_ein_erstpasswort_setzt_dann_meldet_sich_jb_damit_an_muss_es_aendern_und_der_verlauf_nennt_es(bool dunkel, int breite)
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await new PasswortpflichtApi(verzeichnis.Instanz).MeldeAnUndErsetzeDasVergebenePasswortAsync("jbauer", BenutzerAnlegen.PasswortVonJb, PersonenApi.EigenesPasswort);
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true, dunkel, breite);
        var maske = browser.Personen;
        var dialoge = browser.Benutzer;
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.AnmeldezellenDerZeile("jb").Nth(1)).ToHaveTextAsync(new Regex(@"Zustand\s*aktiv"));

        await maske.Aktionsknopf("jb", "passwort").ClickAsync();
        await Expect(dialoge.Neusetzdialog).ToBeVisibleAsync();
        await Expect(dialoge.Neusetztitel).ToHaveTextAsync("Passwort neu setzen · Jonas Bauer (jb)");
        await dialoge.NeuesPasswortfeld.FillAsync(NeuesPasswort);
        await dialoge.NeuesPasswortfeld.PressAsync("Enter");

        await Expect(dialoge.Neusetzdialog).ToBeHiddenAsync();
        await Expect(maske.AnmeldezellenDerZeile("jb").Nth(1)).ToHaveTextAsync(new Regex(@"Zustand\s*muss Passwort ändern"));
        await Expect(maske.Status).ToHaveTextAsync("Das Passwort von Jonas Bauer wurde neu gesetzt.");
        await Expect(maske.Aktionsknopf("jb", "passwort")).ToBeFocusedAsync();
        var pflicht = new PasswortpflichtApi(verzeichnis.Instanz);
        var anmeldung = await pflicht.AnmeldungAsync("jbauer", NeuesPasswort);
        Assert.That(anmeldung.Status, Is.EqualTo(200), anmeldung.Inhalt);
        var wer = await pflicht.WerAsync(SuperadminFestlegen.SitzungscookieAus(anmeldung));
        Assert.That(PasswortpflichtApi.MussPasswortAendern(wer), Is.True, "jb muss das neue Passwort zuerst ändern");
        Assert.That((await pflicht.AnmeldungAsync("jbauer", PersonenApi.EigenesPasswort)).Status, Is.EqualTo(401), "das alte Passwort gilt nicht mehr");

        await maske.Aktionsknopf("jb", "verlauf").ClickAsync();
        await Expect(dialoge.Verlaufsdialog).ToBeVisibleAsync();
        await Expect(dialoge.Verlaufstitel).ToHaveTextAsync("Verlauf · Jonas Bauer (jb)");
        await Expect(dialoge.Verlaufszeilen.First).ToContainTextAsync("Passwort neu gesetzt");
        await Expect(dialoge.Verlaufszeilen.First).ToContainTextAsync("Superadmin (sa)");
        await dialoge.DrueckeAsync("Escape");
        await Expect(dialoge.Verlaufsdialog).ToBeHiddenAsync();
        await Expect(maske.Aktionsknopf("jb", "verlauf")).ToBeFocusedAsync();

        await maske.Aktionsknopf("al", "verlauf").ClickAsync();
        await Expect(dialoge.Verlaufstitel).ToHaveTextAsync("Verlauf · Alma Lind (al)");
        await Expect(dialoge.Verlaufszeilen.First).ToBeVisibleAsync();
        Assert.That(await maske.ScrolltWaagerechtAsync(), Is.False);
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    // K3: Abbrechen ändert nichts und gibt den Fokus zurück; Löschen beendet die Anmeldung von mi, die Zeile bleibt mit „gelöscht“, der Verlauf bleibt erreichbar.
    [Test]
    public async Task Wenn_der_superadmin_mi_loescht_dann_zeigt_ihre_zeile_geloescht_sie_steht_nur_unter_stillgelegte_und_mira_kann_sich_nicht_mehr_anmelden()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var maske = browser.Personen;
        var dialoge = browser.Benutzer;
        await maske.OeffneUeberKontomenueAsync();

        await maske.Aktionsknopf("mi", "loeschen").ClickAsync();
        await Expect(dialoge.Loeschtitel).ToHaveTextAsync("Mira Imhof (mi) löschen?");
        await Expect(dialoge.Loeschfolgen).ToContainTextAsync(["Alle Sitzungen enden.", "Alle API-Keys werden widerrufen.", "Alle Boardrechte werden entzogen.",
            "Die Person wird stillgelegt. Erfasste Zeiten und Zuständigkeiten bleiben lesbar."]);
        var beimAbbrechen = await maske.SammleVerwaltungsanfragenAsync("DELETE", () => dialoge.LoeschenAbbrechen.ClickAsync());
        Assert.That(beimAbbrechen, Is.Empty, "Abbrechen sendet nichts");
        await Expect(dialoge.Loeschdialog).ToBeHiddenAsync();
        await Expect(maske.Aktionsknopf("mi", "loeschen")).ToBeFocusedAsync();
        await Expect(maske.AnmeldungDerZeile("mi")).ToContainTextAsync("mit");
        Assert.That((await new PasswortpflichtApi(verzeichnis.Instanz).AnmeldungAsync("mi", Personenverzeichnis.PasswortVonMi)).Status, Is.EqualTo(200),
            "nach dem Abbrechen meldet sich mi weiter an");

        await maske.Aktionsknopf("mi", "loeschen").ClickAsync();
        await dialoge.LoeschenBestaetigen.ClickAsync();

        await Expect(dialoge.Loeschdialog).ToBeHiddenAsync();
        await Expect(maske.AnmeldungDerZeile("mi")).ToContainTextAsync("gelöscht");
        await Expect(maske.Status).ToHaveTextAsync("Mira Imhof wurde gelöscht.");
        await Expect(maske.Aktionsknopf("mi", "loeschen")).ToHaveCountAsync(0);
        await Expect(maske.Aktionsknopf("mi", "passwort")).ToHaveCountAsync(0);
        await Expect(maske.Aktionsknopf("mi", "verlauf")).ToBeFocusedAsync();
        Assert.That((await new PasswortpflichtApi(verzeichnis.Instanz).AnmeldungAsync("mi", Personenverzeichnis.PasswortVonMi)).Status, Is.EqualTo(401));

        // Jeder Wechsel wartet auf eine Zeile, die der Filter vorher nicht zeigte: erst dann ist die Antwort da und die Zählung gilt.
        await maske.Filter("Stillgelegte").ClickAsync();
        await Expect(maske.ZeileMitKuerzel("mi")).ToBeVisibleAsync();
        await Expect(maske.ZeileMitKuerzel("al")).ToBeVisibleAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(2);
        await maske.Filter("Mit Anmeldung").ClickAsync();
        await Expect(maske.ZeileMitKuerzel("jb")).ToBeVisibleAsync();
        await Expect(maske.ZeileMitKuerzel("sa")).ToBeVisibleAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(2);
        await maske.Filter("Stillgelegte").ClickAsync();
        await Expect(maske.ZeileMitKuerzel("mi")).ToBeVisibleAsync();
        await maske.Aktionsknopf("mi", "verlauf").ClickAsync();
        await Expect(dialoge.Verlaufstitel).ToHaveTextAsync("Verlauf · Mira Imhof (mi)");
        await Expect(dialoge.Verlaufszeilen.First).ToBeVisibleAsync();
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    // A6: das Ziel ist die Kennung der Zeile beim Öffnen, nicht die Stelle in der Liste; genau eine Anfrage, auch bei Doppelklick und langsamem Server.
    [Test]
    public async Task Wenn_die_liste_unter_dem_offenen_dialog_neu_laedt_dann_geht_genau_eine_anfrage_an_das_kuerzel_der_zeile_beim_oeffnen()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var maske = browser.Personen;
        var dialoge = browser.Benutzer;
        await maske.OeffneUeberKontomenueAsync();
        await maske.Aktionsknopf("jb", "passwort").ClickAsync();
        await Expect(dialoge.Neusetztitel).ToHaveTextAsync("Passwort neu setzen · Jonas Bauer (jb)");
        await dialoge.NeuesPasswortfeld.FillAsync(NeuesPasswort);

        await maske.OeffneAdresseAsync("#/benutzer?filter=stillgelegte");
        await Expect(maske.KuerzelDerZeilen).ToHaveTextAsync(["al"]);
        await dialoge.VerzoegerePasswortSetzenAsync(2000);
        var anfragen = await maske.SammleVerwaltungsanfragenAsync("PUT", async () =>
        {
            await dialoge.NeusetzenSendenKnopf.ClickAsync(new() { ClickCount = 2 });
            await Expect(dialoge.Neusetzdialog).ToBeHiddenAsync(new() { Timeout = 10000 });
        });

        Assert.That(anfragen, Is.EqualTo(new[] { "/api/benutzer/jb/passwort" }), "genau eine Anfrage, an jb");
        var pflicht = new PasswortpflichtApi(verzeichnis.Instanz);
        Assert.That((await pflicht.AnmeldungAsync("jbauer", NeuesPasswort)).Status, Is.EqualTo(200), "jb hat das neue Passwort, nicht die Zeile an der alten Stelle");
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    // A8 und D2: ein Name mit Markup steht in Zeile, Dialogen und Meldung nur als Text; Positivkontrolle: er steht dort wörtlich.
    [Test]
    public async Task Wenn_ein_name_markup_traegt_dann_steht_er_in_zeile_dialogen_und_meldung_nur_als_text_und_laeuft_kein_skript()
    {
        const string name = "<img src=x onerror=\"window.__x=1\">";
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await verzeichnis.GegebenEinBenutzerMitNameAsync("xone", "x1", name);
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var maske = browser.Personen;
        var dialoge = browser.Benutzer;
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.ZeileMitKuerzel("x1")).ToContainTextAsync(name);

        await maske.Aktionsknopf("x1", "passwort").ClickAsync();
        await Expect(dialoge.Neusetztitel).ToHaveTextAsync($"Passwort neu setzen · {name} (x1)");
        await dialoge.NeusetzenAbbrechenKnopf.ClickAsync();
        await maske.Aktionsknopf("x1", "verlauf").ClickAsync();
        await Expect(dialoge.Verlaufstitel).ToHaveTextAsync($"Verlauf · {name} (x1)");
        await Expect(dialoge.Verlaufszeilen.First).ToBeVisibleAsync();
        await dialoge.DrueckeAsync("Escape");
        await maske.Aktionsknopf("x1", "loeschen").ClickAsync();
        await Expect(dialoge.Loeschtitel).ToHaveTextAsync($"{name} (x1) löschen?");
        Assert.That(await maske.BilderUndSkripteInSeiteUndDialogenAsync(), Is.Zero);
        await dialoge.LoeschenBestaetigen.ClickAsync();

        await Expect(dialoge.Loeschdialog).ToBeHiddenAsync();
        await Expect(maske.Status).ToHaveTextAsync($"{name} wurde gelöscht.");
        Assert.That(await maske.BilderUndSkripteInSeiteUndDialogenAsync(), Is.Zero, "kein Element aus dem Namen");
        Assert.That(await maske.MarkeGesetztAsync(), Is.False, "kein Skript lief");
        Assert.That(await maske.AttributeMitMarkeImDokumentAsync("window.__x"), Is.Empty, "kein Attribut trägt den Namen");
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    // Prüfliste „Fokus“ und „Fehler“: wird der Benutzer unter dem offenen Dialog von jemand anderem gelöscht, meldet der Dialog es, die Liste lädt neu,
    // und der Fokus liegt danach auf einem Knopf derselben Zeile — nie auf dem Seitenkörper.
    [TestCase("passwort")]
    [TestCase("loeschen")]
    public async Task Wenn_jb_unter_dem_offenen_dialog_geloescht_wird_dann_laedt_die_liste_neu_und_der_fokus_bleibt_auf_der_zeile(string aktion)
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var maske = browser.Personen;
        var dialoge = browser.Benutzer;
        await maske.OeffneUeberKontomenueAsync();
        await maske.Aktionsknopf("jb", aktion).ClickAsync();
        if (aktion == "passwort")
        {
            await Expect(dialoge.Neusetzdialog).ToBeVisibleAsync();
            await dialoge.NeuesPasswortfeld.FillAsync(NeuesPasswort);
        }
        else
        {
            await Expect(dialoge.Loeschdialog).ToBeVisibleAsync();
        }

        var geloescht = await verzeichnis.SendeAsync(BenutzerverwaltungApi.Loeschen("jb", verzeichnis.CookieDesSuperadmins));
        Assert.That(geloescht.Status, Is.EqualTo(200), geloescht.Inhalt);
        if (aktion == "passwort")
        {
            await dialoge.NeuesPasswortfeld.PressAsync("Enter");
            await Expect(dialoge.Neusetzmeldung).ToHaveTextAsync("Dieser Benutzer wurde gelöscht. Die Liste wurde neu geladen.");
            await Expect(maske.AnmeldungDerZeile("jb")).ToContainTextAsync("gelöscht");
            await dialoge.NeusetzenAbbrechenKnopf.ClickAsync();
            await Expect(dialoge.Neusetzdialog).ToBeHiddenAsync();
        }
        else
        {
            await dialoge.LoeschenBestaetigen.ClickAsync();
            await Expect(dialoge.Loeschdialog).ToBeHiddenAsync();
            await Expect(maske.AnmeldungDerZeile("jb")).ToContainTextAsync("gelöscht");
        }

        await Expect(maske.Aktionsknopf("jb", "verlauf")).ToBeFocusedAsync();
        Assert.That(await maske.Aktionsknopf("jb", "passwort").CountAsync(), Is.Zero);
        Assert.That(browser.Konsolenfehler.Where(text => !text.Contains("409", StringComparison.Ordinal)), Is.Empty);
    }

    // Prüfliste „Einmalwerte“: ein Vorschlag im Klartext darf aus dem Rückwärts-Cache nicht zurückkehren — auch nicht auf dieser Seite.
    [Test]
    public async Task Wenn_die_seite_mit_offenem_vorschlag_verlassen_und_aus_dem_rueckwaertscache_geholt_wird_dann_ist_kein_passwort_mehr_da()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true, mitRueckwaertsCache: true);
        var maske = browser.Personen;
        var dialoge = browser.Benutzer;
        await maske.OeffneUeberKontomenueAsync();
        await maske.Aktionsknopf("jb", "passwort").ClickAsync();
        await dialoge.ErzeugeNeusetzVorschlagAsync();
        var vorschlag = await dialoge.NeuesPasswortfeld.InputValueAsync();
        Assert.That(vorschlag, Has.Length.EqualTo(20), "Positivkontrolle: der Vorschlag stand im Feld");

        await dialoge.VerlasseZuFremdemDokumentAsync();
        await browser.ZurueckAsync();

        var beimWiederherstellen = await dialoge.WarteAufWiederherstellungAusDemCacheAsync();
        Assert.That(beimWiederherstellen, Does.Not.Contain(vorschlag));
        using var gelesen = JsonDocument.Parse(beimWiederherstellen);
        Assert.That(gelesen.RootElement.GetProperty("offen").GetArrayLength(), Is.Zero, "kein Dialog ist beim Wiederherstellen offen");
    }
}
