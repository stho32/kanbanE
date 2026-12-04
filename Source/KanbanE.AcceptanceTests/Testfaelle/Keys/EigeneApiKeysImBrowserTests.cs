using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Testsprache.Keys;
using KanbanE.AcceptanceTests.Treiber;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Keys;

// Browser-E2E, weil das Browser-Eigenes ist: einmalige Anzeige, Klartext nicht im DOM, Fokus, Zwischenablage, Darstellung.
// Die Kriterien der API (Anlegen, Grenzen, Ausweis) prüfen ApiKeyAnlegenTests und ApiKeyGrenzenTests ohne Browser.
[TestFixture]
[Category("Akzeptanz")]
public sealed class EigeneApiKeysImBrowserTests
{
    private const string Schluesselform = @"^kbe_[A-Za-z0-9_-]{43}$";
    private const string Ladefehlertext = "Deine API-Keys konnten nicht geladen werden.";
    private const string Namensfehler = "Gib einen Namen mit 1 bis 64 Zeichen ohne Steuerzeichen ein.";
    private const string Namensdoppel = "Dieser Name ist bereits vergeben. Wähle einen anderen Namen.";
    private const string ZuViele = "Du hast bereits 20 aktive API-Keys. Du kannst keinen weiteren anlegen.";
    private const string Unbestaetigt = "Das Anlegen konnte nicht bestätigt werden. Lade zuerst die Liste neu, bevor du es erneut versuchst.";
    private const string Abgelaufen = "Deine Sitzung ist abgelaufen. Melde dich erneut an.";
    private const string NurImBrowser = "Um API-Keys zu verwalten, musst du im Browser angemeldet sein.";

    [TestCase(false, 1120)]
    [TestCase(true, 360)]
    public async Task Wenn_mi_ueber_das_kontomenue_einen_key_anlegt_dann_steht_der_schluessel_einmal_da_und_danach_nur_noch_der_name(
        bool dunkel, int breite)
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await using var browser = await keys.MeldeMiImBrowserAnAsync(dunkel, breite);
        var maske = browser.Keys;

        await maske.OeffneKontomenueAsync();
        await Expect(maske.Kontoeintraege.Filter(new() { HasText = "Eigene API-Keys" })).ToHaveCountAsync(1);
        await maske.OeffneKontomenueAsync();
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.Leer).ToHaveTextAsync("Du hast noch keine API-Keys.");
        await Expect(maske.Liste).ToBeHiddenAsync();

        var verlaufVorDemDialog = await maske.VerlaufslaengeAsync();
        await maske.OeffneDialogAsync();
        await Expect(maske.Dialogtitel).ToHaveTextAsync("Key anlegen");
        if (breite < 600)
        {
            await Expect(maske.Dialogtitel).ToBeFocusedAsync();
        }
        else
        {
            await Expect(maske.Namensfeld).ToBeFocusedAsync();
        }

        await maske.Namensfeld.FillAsync("factory");
        await maske.BeobachteZwischenablageAsync(scheitern: false);
        await maske.AnlegenKnopf.ClickAsync();

        await Expect(maske.Klartext).ToBeVisibleAsync();
        await Expect(maske.Dialogtitel).ToHaveTextAsync("Key angelegt");
        await Expect(maske.Hinweis).ToBeFocusedAsync();
        await Expect(maske.Hinweis).ToContainTextAsync("Der Schlüssel wird nur jetzt angezeigt.");
        await Expect(maske.SchluesselName).ToHaveTextAsync("factory");
        await Expect(maske.Schluessel).ToHaveTextAsync(new Regex(Schluesselform));
        await Expect(maske.Beispiel).ToContainTextAsync("Authorization: Bearer kbe_…");
        var schluessel = (await maske.Schluessel.TextContentAsync())!;
        Assert.That(await maske.VorkommenImDokumentAsync(schluessel), Is.EqualTo(1), "der Schlüssel steht genau einmal im Dokument");
        await keys.DannWeistDerAngezeigteSchluesselMiAusAsync(schluessel);

        await maske.KopierenKnopf.ClickAsync();
        await Expect(maske.Kopierstatus).ToHaveTextAsync("Kopiert.");
        Assert.That(await maske.KopierteTexteAsync(), Is.EqualTo(new[] { schluessel }), "kopiert wird nur der Schlüssel, nie der Beispiel-Header");
        await PruefeKeinSpeicherUndKeineAdresseAsync(maske, schluessel);

        await maske.SchliessenKnopf.ClickAsync();
        await Expect(maske.Dialog).ToBeHiddenAsync();
        await Expect(maske.NeuKnopf).ToBeFocusedAsync();
        await Expect(maske.Namen).ToHaveTextAsync("factory");
        await Expect(maske.Leer).ToBeHiddenAsync();
        await PruefeAnlagezeitAsync(keys, maske);
        Assert.That(await maske.VorkommenImDokumentAsync(schluessel), Is.Zero, "nach dem Schließen steht der Schlüssel nirgends mehr im Dokument");
        Assert.That(await maske.VerlaufslaengeAsync(), Is.EqualTo(verlaufVorDemDialog), "der Dialog legt keinen Verlaufseintrag an");
        await PruefeKeinSpeicherUndKeineAdresseAsync(maske, schluessel);

        await browser.NeuLadenAsync();
        await Expect(maske.Namen).ToHaveTextAsync("factory");
        Assert.That(maske.Adresse, Does.EndWith(Keymaske.Route));
        Assert.That(await maske.VorkommenImDokumentAsync(schluessel), Is.Zero, "nach dem Neuladen steht der Schlüssel nirgends in der Seite");
        Assert.That(await maske.VorkommenImDokumentAsync(schluessel[4..]), Is.Zero);
        await maske.OeffneDialogAsync();
        await Expect(maske.Klartext).ToBeHiddenAsync();
        Assert.That(await maske.Namensfeld.InputValueAsync(), Is.Empty);
        Assert.That(await maske.ScrolltWaagerechtAsync(), Is.False);
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    [TestCase("Escape")]
    [TestCase("Zurueck")]
    [TestCase("Adresse")]
    public async Task Wenn_der_klartext_sichtbar_ist_und_der_dialog_verlassen_wird_dann_bleibt_kein_schluessel_zurueck(string weg)
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await using var browser = await keys.MeldeMiImBrowserAnAsync();
        var maske = browser.Keys;
        await maske.OeffneUeberKontomenueAsync();
        await maske.LegeAnAsync("factory");
        await Expect(maske.Klartext).ToBeVisibleAsync();
        var schluessel = (await maske.Schluessel.TextContentAsync())!;

        switch (weg)
        {
            case "Escape":
                await maske.DrueckeAsync("Escape");
                await Expect(maske.Dialog).ToBeHiddenAsync();
                await Expect(maske.NeuKnopf).ToBeFocusedAsync();
                break;
            case "Zurueck":
                await browser.ZurueckAsync();
                await Expect(maske.Seite).ToBeHiddenAsync();
                break;
            default:
                await maske.OeffneAdresseAsync("#/");
                await Expect(maske.Seite).ToBeHiddenAsync();
                break;
        }

        Assert.That(await maske.VorkommenImDokumentAsync(schluessel), Is.Zero, weg);
        await Expect(maske.Dialog).ToBeHiddenAsync();
        await PruefeKeinSpeicherUndKeineAdresseAsync(maske, schluessel);
        await maske.OeffneAdresseAsync(Keymaske.Route);
        await Expect(maske.Namen).ToHaveTextAsync("factory");
        await Expect(maske.Dialog).ToBeHiddenAsync();
        Assert.That(await maske.VorkommenImDokumentAsync(schluessel), Is.Zero, weg + " nach erneutem Öffnen");

        await maske.LegeAnAsync("sensor");
        await Expect(maske.Klartext).ToBeVisibleAsync();
        var zweiter = (await maske.Schluessel.TextContentAsync())!;
        Assert.That(zweiter, Is.Not.EqualTo(schluessel));
        Assert.That(await maske.VorkommenImDokumentAsync(schluessel), Is.Zero, "der erste Schlüssel taucht beim zweiten Anlegen nicht wieder auf");
        Assert.That(await maske.VorkommenImDokumentAsync(zweiter), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_seite_mit_offenem_klartext_verlassen_und_aus_dem_rueckwaertscache_geholt_wird_dann_ist_schon_beim_wiederherstellen_kein_schluessel_mehr_da()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await using var browser = await keys.MeldeMiImBrowserAnAsync(mitRueckwaertsCache: true);
        var maske = browser.Keys;
        await maske.OeffneUeberKontomenueAsync();
        await maske.LegeAnAsync("factory");
        await Expect(maske.Klartext).ToBeVisibleAsync();
        Assert.That(await maske.SchluesselImDokumentAsync(), Is.EqualTo(1));

        await maske.VerlasseZuFremdemDokumentAsync();
        await browser.ZurueckAsync();

        var beimWiederherstellen = await maske.WarteAufWiederherstellungAusDemCacheAsync();
        Assert.That(beimWiederherstellen.SchluesselImDokument, Is.False, "der Schlüssel steht beim Wiederherstellen nicht im Dokument");
        Assert.That(beimWiederherstellen.DialogOffen, Is.False, "der Dialog ist beim Wiederherstellen geschlossen");
        Assert.That(beimWiederherstellen.KeysSichtbar, Is.False, "die Seite zeigt beim Wiederherstellen nichts von den Keys");
        await Expect(maske.Namen).ToHaveTextAsync("factory");
        Assert.That(await maske.SchluesselImDokumentAsync(), Is.Zero);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_das_kopieren_noch_laeuft_und_der_dialog_gewechselt_hat_dann_meldet_es_nichts_zum_neuen_schluessel(bool scheitern)
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await using var browser = await keys.MeldeMiImBrowserAnAsync();
        var maske = browser.Keys;
        await maske.OeffneUeberKontomenueAsync();
        await maske.LegeAnAsync("factory");
        await Expect(maske.Klartext).ToBeVisibleAsync();
        await maske.BeobachteLangsameZwischenablageAsync(1500, scheitern);

        await maske.KopierenKnopf.ClickAsync();
        await maske.SchliessenKnopf.ClickAsync();
        await Expect(maske.Dialog).ToBeHiddenAsync();
        await maske.LegeAnAsync("sensor");
        await Expect(maske.Klartext).ToBeVisibleAsync();
        await Expect(maske.SchluesselName).ToHaveTextAsync("sensor");

        await maske.WarteAsync(2200);
        await Expect(maske.Kopierstatus).ToBeEmptyAsync();
        await Expect(maske.SchluesselName).ToHaveTextAsync("sensor");
    }

    [Test]
    public async Task Wenn_die_seite_waehrend_des_sendens_verlassen_wird_dann_zeigt_die_spaete_antwort_keinen_schluessel()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await using var browser = await keys.MeldeMiImBrowserAnAsync();
        var maske = browser.Keys;
        await maske.OeffneUeberKontomenueAsync();
        await maske.VerzoegereAnlegenAsync(1500);
        await maske.OeffneDialogAsync();
        await maske.Namensfeld.FillAsync("factory");
        await maske.AnlegenKnopf.ClickAsync();
        await Expect(maske.Sendestatus).ToHaveTextAsync("API-Key wird angelegt …");

        await maske.OeffneAdresseAsync("#/");
        await Expect(maske.Seite).ToBeHiddenAsync();
        await maske.WarteAsync(2500);

        Assert.That(await keys.NamenDerKeysVonMiAsync(), Is.EqualTo(new[] { "factory" }), "die Anlage lief durch, nur die Anzeige fehlt");
        Assert.That(await maske.SchluesselImDokumentAsync(), Is.Zero, "die späte Antwort zeigt keinen Schlüssel");
        await Expect(maske.Dialog).ToBeHiddenAsync();
        await Expect(maske.Klartext).ToBeHiddenAsync();
    }

    [Test]
    public async Task Wenn_das_kopieren_scheitert_dann_bleibt_der_schluessel_markierbar_und_es_steht_kein_kopiert_da()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await using var browser = await keys.MeldeMiImBrowserAnAsync();
        var maske = browser.Keys;
        await maske.OeffneUeberKontomenueAsync();
        await maske.BeobachteZwischenablageAsync(scheitern: true);
        await maske.LegeAnAsync("factory");
        await Expect(maske.Klartext).ToBeVisibleAsync();

        await maske.KopierenKnopf.ClickAsync();
        await Expect(maske.Kopierstatus).ToHaveTextAsync("Kopieren hat nicht geklappt. Markiere und kopiere den Schlüssel manuell.");
        await Expect(maske.Schluessel).ToHaveTextAsync(new Regex(Schluesselform));
        Assert.That(await maske.ComputedStilAsync("#keys-klartext-wert", "userSelect"), Is.EqualTo("all"));
        Assert.That(await maske.KopierteTexteAsync(), Is.Empty);
    }

    [Test]
    public async Task Wenn_namen_markup_bidi_oder_sehr_lang_sind_dann_stehen_sie_ueberall_als_isolierter_text_ohne_waagerechtes_scrollen()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        string[] namen = ["<b>x</b>", "<img src=x onerror=\"window.__x=1\">", "<script>window.__x=1</script>", "\"><svg onload=window.__x=1>",
            "javascript:window.__x=1", "{{7*7}}", "${7*7}", "</td><td>", "&lt;img&gt;", "&amp;", "\u05D0\u05D1 12 b", new string('W', 64),
            string.Concat(Enumerable.Repeat("\U0001F600", 32))];
        foreach (var name in namen)
        {
            await keys.MiLegtKeyAnAsync(name);
        }

        await using var browser = await keys.MeldeMiImBrowserAnAsync(true, 360);
        var maske = browser.Keys;
        await maske.OeffneAdresseAsync(Keymaske.Route);
        await Expect(maske.Zeilen).ToHaveCountAsync(namen.Length);
        Assert.That(await maske.Namen.AllTextContentsAsync(), Is.EquivalentTo(namen));
        Assert.That(await maske.ElementeAusServertextAsync(), Is.Zero);
        Assert.That(await maske.MarkeGesetztAsync(), Is.False);
        Assert.That(await maske.AttributeMitMarkeAsync("__x"), Is.Empty);
        Assert.That(await maske.Zeilen.Locator("bdi.keys-name").CountAsync(), Is.EqualTo(namen.Length), "jeder Name steht isoliert in bdi");
        foreach (var breite in new[] { 360, 320 })
        {
            await maske.StellBreiteEinAsync(breite);
            Assert.That(await maske.ScrolltWaagerechtAsync(), Is.False, $"{breite} px");
        }

        await maske.LegeAnAsync("<i>neu</i>");
        await Expect(maske.Klartext).ToBeVisibleAsync();
        await Expect(maske.SchluesselName).ToHaveTextAsync("<i>neu</i>");
        Assert.That(await maske.ElementeAusServertextAsync(), Is.Zero);
        Assert.That(await maske.Klartext.Locator("i").CountAsync(), Is.Zero);
        Assert.That(await maske.MarkeGesetztAsync(), Is.False);
        Assert.That(await maske.ScrolltWaagerechtAsync(), Is.False);
    }

    [Test]
    public async Task Wenn_der_server_langsam_antwortet_dann_laedt_die_liste_ohne_leeranzeige_und_ein_doppelklick_legt_einen_key_an()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.MiLegtKeyAnAsync("sensor");
        await using var browser = await keys.MeldeMiImBrowserAnAsync();
        var maske = browser.Keys;

        await maske.VerzoegereListeAsync(1500);
        await maske.OeffneAdresseAsync(Keymaske.Route);
        await Expect(maske.Laedt).ToHaveTextAsync("API-Keys werden geladen …");
        await Expect(maske.Laedt).ToHaveAttributeAsync("aria-busy", "true");
        await Expect(maske.Leer).ToBeHiddenAsync();
        await Expect(maske.Liste).ToBeHiddenAsync();
        await Expect(maske.NeuKnopf).ToBeDisabledAsync();
        await Expect(maske.Namen).ToHaveTextAsync("sensor");
        await Expect(maske.Laedt).ToBeHiddenAsync();
        await Expect(maske.NeuKnopf).ToBeEnabledAsync();
        await maske.HebeAbfangenAufAsync();

        await maske.VerzoegereAnlegenAsync(1500);
        await maske.OeffneDialogAsync();
        await maske.Namensfeld.FillAsync("factory");
        var gesendet = await maske.ZaehleAnfragenAsync("POST", async () =>
        {
            await maske.AnlegenKnopf.DblClickAsync();
            await Expect(maske.Sendestatus).ToHaveTextAsync("API-Key wird angelegt …");
            await Expect(maske.AnlegenKnopf).ToBeDisabledAsync();
            await Expect(maske.AnlegenKnopf).ToHaveTextAsync("Legt an …");
            await Expect(maske.Namensfeld).ToBeEnabledAsync();
            await Expect(maske.Namensfeld).Not.ToBeEditableAsync();
            Assert.That(await maske.Namensfeld.InputValueAsync(), Is.EqualTo("factory"), "die Eingabe bleibt sichtbar");
            await maske.DrueckeAsync("Escape");
            await Expect(maske.Dialog).ToBeVisibleAsync();
            await Expect(maske.Klartext).ToBeVisibleAsync();
        });
        Assert.That(gesendet, Is.EqualTo(1), "Doppelklick und Escape senden genau eine Anfrage");
        Assert.That(await keys.NamenDerKeysVonMiAsync(), Is.EquivalentTo(new[] { "sensor", "factory" }));
        await Expect(maske.Sendestatus).ToBeEmptyAsync();
    }

    [Test]
    public async Task Wenn_enter_im_namensfeld_wiederholt_gedrueckt_wird_dann_geht_genau_eine_anlage_raus()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await using var browser = await keys.MeldeMiImBrowserAnAsync();
        var maske = browser.Keys;
        await maske.OeffneUeberKontomenueAsync();
        await maske.VerzoegereAnlegenAsync(1000);
        await maske.OeffneDialogAsync();
        await maske.Namensfeld.FillAsync("factory");
        var gesendet = await maske.ZaehleAnfragenAsync("POST", async () =>
        {
            await maske.DrueckeAsync("Enter");
            await maske.DrueckeAsync("Enter");
            await maske.DrueckeAsync("Enter");
            await Expect(maske.Klartext).ToBeVisibleAsync();
        });
        Assert.That(gesendet, Is.EqualTo(1));
        Assert.That(await keys.NamenDerKeysVonMiAsync(), Is.EqualTo(new[] { "factory" }));
    }

    [Test]
    public async Task Wenn_der_name_ungueltig_oder_vergeben_ist_dann_steht_die_meldung_am_feld_und_die_eingabe_bleibt()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.MiLegtKeyAnAsync("factory");
        await using var browser = await keys.MeldeMiImBrowserAnAsync();
        var maske = browser.Keys;
        await maske.OeffneUeberKontomenueAsync();
        await maske.OeffneDialogAsync();

        foreach (var name in new[] { new string('a', 65), "", "   ", "a\tb" })
        {
            await maske.Namensfeld.FillAsync(name);
            await maske.AnlegenKnopf.ClickAsync();
            await Expect(maske.Feldfehler).ToHaveTextAsync(Namensfehler);
            await Expect(maske.Namensfeld).ToHaveAttributeAsync("aria-invalid", "true");
            await Expect(maske.Namensfeld).ToBeFocusedAsync();
            await Expect(maske.Dialog).ToBeVisibleAsync();
            Assert.That(await maske.Namensfeld.InputValueAsync(), Is.EqualTo(name), "die Eingabe bleibt stehen");
            await Expect(maske.AnlegenKnopf).ToBeEnabledAsync();
        }

        await maske.Namensfeld.FillAsync("  factory  ");
        var antwortstatus = await maske.SendeAnlageUndLiesAntwortstatusAsync();
        Assert.That(antwortstatus, Is.EqualTo((int)HttpStatusCode.Conflict), "Status am Antwortobjekt der Anlage");
        await Expect(maske.Feldfehler).ToHaveTextAsync(Namensdoppel);
        await Expect(maske.Namensfeld).ToBeFocusedAsync();
        Assert.That(await maske.Namensfeld.InputValueAsync(), Is.EqualTo("  factory  "));
        await Expect(maske.Dialogmeldung).ToBeHiddenAsync();
        var dialogtext = await maske.Dialog.InnerTextAsync();
        Assert.That(dialogtext, Does.Not.Contain("key.name-vergeben")
            .And.Not.Contain("name.ungueltig")
            .And.Not.Match(@"\b[1-5][0-9][0-9]\b"));

        await maske.Namensfeld.FillAsync("sensor");
        await maske.AnlegenKnopf.ClickAsync();
        await Expect(maske.Klartext).ToBeVisibleAsync();
        await Expect(maske.Feldfehler).ToBeHiddenAsync();
        Assert.That(await keys.NamenDerKeysVonMiAsync(), Is.EquivalentTo(new[] { "factory", "sensor" }));
    }

    [Test]
    public async Task Wenn_mi_schon_20_keys_hat_dann_meldet_der_dialog_die_obergrenze_und_sperrt_das_anlegen()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.GegebenMiHatKeysAsync(20);
        await using var browser = await keys.MeldeMiImBrowserAnAsync();
        var maske = browser.Keys;
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(20);

        await maske.LegeAnAsync("backup");
        await Expect(maske.Dialogmeldung).ToHaveTextAsync(ZuViele);
        await Expect(maske.Dialogmeldung).ToBeFocusedAsync();
        await Expect(maske.AnlegenKnopf).ToBeDisabledAsync();
        await Expect(maske.Feldfehler).ToBeHiddenAsync();
        Assert.That(await maske.Namensfeld.InputValueAsync(), Is.EqualTo("backup"));
        Assert.That(await Alltext(maske), Does.Not.Contain("key.zu-viele"));
        Assert.That(await keys.NamenDerKeysVonMiAsync(), Has.Count.EqualTo(20));

        await maske.AbbrechenKnopf.ClickAsync();
        await Expect(maske.Dialog).ToBeHiddenAsync();
        await Expect(maske.NeuKnopf).ToBeFocusedAsync();
        await maske.OeffneDialogAsync();
        await Expect(maske.Dialogmeldung).ToBeHiddenAsync();
        await Expect(maske.AnlegenKnopf).ToBeEnabledAsync();
        Assert.That(await maske.Namensfeld.InputValueAsync(), Is.Empty);
    }

    [TestCase(500, "")]
    [TestCase(503, """{"fehler":"datenbank.nicht-erreichbar"}""")]
    [TestCase(400, """{"fehler":"anfrage.ungueltig"}""")]
    [TestCase(413, """{"fehler":"anfrage.zu-gross"}""")]
    [TestCase(415, """{"fehler":"anfrage.kein-json"}""")]
    [TestCase(409, """{"fehler":"key.unbekannt"}""")]
    [TestCase(0, "")]
    public async Task Wenn_das_anlegen_technisch_scheitert_dann_steht_eine_meldung_ohne_code_und_es_gibt_keinen_wiederholungsversuch(
        int status, string inhalt)
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await using var browser = await keys.MeldeMiImBrowserAnAsync();
        var maske = browser.Keys;
        await maske.OeffneUeberKontomenueAsync();
        if (status == 0)
        {
            await maske.BrichAnlegenAbAsync();
        }
        else
        {
            await maske.BeantworteAnlegenAsync(status, inhalt);
        }

        await maske.OeffneDialogAsync();
        await maske.Namensfeld.FillAsync("factory");
        var gesendet = await maske.ZaehleAnfragenAsync("POST", async () =>
        {
            await maske.AnlegenKnopf.ClickAsync();
            await Expect(maske.Dialogmeldung).ToHaveTextAsync(Unbestaetigt);
        });
        Assert.That(gesendet, Is.EqualTo(1), "kein automatischer Wiederholungsversuch");
        await Expect(maske.Dialogmeldung).ToBeFocusedAsync();
        await Expect(maske.AbbrechenKnopf).ToHaveTextAsync("Schließen");
        await Expect(maske.ListeNeuLadenKnopf).ToBeVisibleAsync();
        await Expect(maske.AnlegenKnopf).ToBeHiddenAsync();
        Assert.That(await maske.Namensfeld.InputValueAsync(), Is.EqualTo("factory"));
        await Expect(maske.Klartext).ToBeHiddenAsync();
        Assert.That(await Alltext(maske), Does.Not.Contain("anfrage.").And.Not.Contain("datenbank.").And.Not.Contain("key.unbekannt"));
        Assert.That(await keys.NamenDerKeysVonMiAsync(), Is.Empty);

        await maske.HebeAbfangenAufAsync();
        var gelesen = await maske.ZaehleAnfragenAsync("GET", () => maske.ListeNeuLadenKnopf.ClickAsync());
        Assert.That(gelesen, Is.EqualTo(1), "„Liste neu laden“ liest die Liste, ohne erneut anzulegen");
        await Expect(maske.Dialog).ToBeHiddenAsync();
        await Expect(maske.NeuKnopf).ToBeFocusedAsync();
        await Expect(maske.Leer).ToBeVisibleAsync();
        Assert.That(await keys.NamenDerKeysVonMiAsync(), Is.Empty);
    }

    [TestCase(401, """{"fehler":"anmeldung.erforderlich"}""", Abgelaufen)]
    [TestCase(403, """{"fehler":"anmeldung.sitzung-erforderlich"}""", NurImBrowser)]
    public async Task Wenn_beim_anlegen_die_sitzung_fehlt_dann_fuehrt_der_dialog_zur_anmeldung_statt_zur_wiederholung(
        int status, string inhalt, string erwartet)
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await using var browser = await keys.MeldeMiImBrowserAnAsync();
        var maske = browser.Keys;
        await maske.OeffneUeberKontomenueAsync();
        await maske.BeantworteAnlegenAsync(status, inhalt);
        await maske.OeffneDialogAsync();
        await maske.Namensfeld.FillAsync("factory");
        await maske.AnlegenKnopf.ClickAsync();

        await Expect(maske.Dialogmeldung).ToHaveTextAsync(erwartet);
        await Expect(maske.Dialogmeldung).ToBeFocusedAsync();
        await Expect(maske.AbbrechenKnopf).ToHaveTextAsync("Schließen");
        await Expect(maske.ZurAnmeldungKnopf).ToBeVisibleAsync();
        await Expect(maske.AnlegenKnopf).ToBeHiddenAsync();
        await Expect(maske.ListeNeuLadenKnopf).ToBeHiddenAsync();
        await Expect(maske.Namensfeld).ToBeHiddenAsync();

        await maske.ZurAnmeldungKnopf.ClickAsync();
        await Expect(maske.Anmeldeseite).ToBeVisibleAsync();
        await Expect(maske.Seite).ToBeHiddenAsync();
        await Expect(maske.Dialog).ToBeHiddenAsync();
    }

    [Test]
    public async Task Wenn_die_liste_nicht_ladbar_ist_dann_steht_der_ladefehler_mit_fokus_auf_erneut_laden()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.MiLegtKeyAnAsync("factory");
        await using var browser = await keys.MeldeMiImBrowserAnAsync();
        var maske = browser.Keys;

        foreach (var variante in new[] { "500", "abbruch", "form" })
        {
            switch (variante)
            {
                case "500":
                    await maske.BeantworteListeAsync(500, "{}");
                    break;
                case "abbruch":
                    await maske.BrichListeAbAsync();
                    break;
                default:
                    await maske.BeantworteListeAsync(200, """{"keys":"kein-array"}""");
                    break;
            }

            await maske.OeffneAdresseAsync(Keymaske.Route);
            await Expect(maske.Ladefehler).ToContainTextAsync(Ladefehlertext);
            await Expect(maske.ErneutLaden).ToBeFocusedAsync();
            await Expect(maske.NeuKnopf).ToBeDisabledAsync();
            await Expect(maske.Laedt).ToBeHiddenAsync();
            await Expect(maske.Leer).ToBeHiddenAsync();
            await Expect(maske.Liste).ToBeHiddenAsync();
            await maske.HebeAbfangenAufAsync();
            await maske.OeffneAdresseAsync("#/");
            await Expect(maske.Seite).ToBeHiddenAsync();
        }

        await maske.BeantworteListeAsync(500, "{}");
        await maske.OeffneAdresseAsync(Keymaske.Route);
        await Expect(maske.ErneutLaden).ToBeFocusedAsync();
        await maske.HebeAbfangenAufAsync();
        await maske.ErneutLaden.ClickAsync();
        await Expect(maske.Namen).ToHaveTextAsync("factory");
        await Expect(maske.Ladefehler).ToBeHiddenAsync();
        await Expect(maske.NeuKnopf).ToBeEnabledAsync();
    }

    [Test]
    public async Task Wenn_beim_lesen_die_sitzung_fehlt_dann_gibt_es_keine_wiederholung_sondern_den_weg_zur_anmeldung()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await using var browser = await keys.MeldeMiImBrowserAnAsync();
        var maske = browser.Keys;

        await maske.BeantworteListeAsync(403, """{"fehler":"anmeldung.sitzung-erforderlich"}""");
        await maske.OeffneAdresseAsync(Keymaske.Route);
        await Expect(maske.Zugangsmeldung).ToContainTextAsync(NurImBrowser);
        await Expect(maske.ErneutLaden).ToBeHiddenAsync();
        await Expect(maske.Ladefehler).ToBeHiddenAsync();
        await Expect(maske.NeuKnopf).ToBeDisabledAsync();
        await maske.Zugangsmeldung.GetByRole(Microsoft.Playwright.AriaRole.Button, new() { Name = "Zur Anmeldung", Exact = true }).ClickAsync();
        await Expect(maske.Anmeldeseite).ToBeVisibleAsync();
        await Expect(maske.Seite).ToBeHiddenAsync();

        await maske.HebeAbfangenAufAsync();
        await using var zweiter = await keys.MeldeMiImBrowserAnAsync();
        await zweiter.Keys.BeantworteListeAsync(401, """{"fehler":"anmeldung.erforderlich"}""");
        await zweiter.Keys.OeffneAdresseAsync(Keymaske.Route);
        await Expect(zweiter.Keys.Anmeldeseite).ToBeVisibleAsync();
        await Expect(zweiter.Keys.Seite).ToBeHiddenAsync();
        await Expect(zweiter.Keys.Namen).ToHaveCountAsync(0);
    }

    [Test]
    public async Task Wenn_der_dialog_per_tastatur_bedient_wird_dann_bleibt_der_fokus_darin_und_kehrt_zurueck()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await using var browser = await keys.MeldeMiImBrowserAnAsync();
        var maske = browser.Keys;
        await maske.OeffneUeberKontomenueAsync();

        await maske.OeffneDialogAsync();
        for (var schritt = 0; schritt < 7; schritt++)
        {
            await maske.DrueckeAsync("Tab");
            Assert.That(await maske.FokusLiegtImDialogAsync(), Is.True, $"nach {schritt + 1} Tab");
        }

        await maske.Namensfeld.FillAsync("halb");
        await maske.DrueckeAsync("Escape");
        await Expect(maske.Dialog).ToBeHiddenAsync();
        await Expect(maske.NeuKnopf).ToBeFocusedAsync();
        await maske.OeffneDialogAsync();
        Assert.That(await maske.Namensfeld.InputValueAsync(), Is.Empty, "abgebrochene Eingabe bleibt nicht stehen");
        await maske.AbbrechenKnopf.ClickAsync();
        await Expect(maske.NeuKnopf).ToBeFocusedAsync();
        Assert.That(await keys.NamenDerKeysVonMiAsync(), Is.Empty);
    }

    private static async Task PruefeAnlagezeitAsync(EigeneKeys keys, Keymaske maske)
    {
        var zeiten = await keys.AnlagezeitenVonMiAsync();
        Assert.That(zeiten, Has.Count.EqualTo(1));
        var erwartet = zeiten[0].ToLocalTime().ToString("dd.MM.yyyy, HH:mm", CultureInfo.InvariantCulture);
        await Expect(maske.Zeiten).ToHaveTextAsync(erwartet);
        var datetime = await maske.Zeiten.GetAttributeAsync("datetime");
        Assert.That(DateTimeOffset.Parse(datetime!, CultureInfo.InvariantCulture), Is.EqualTo(zeiten[0]));
    }

    private static async Task PruefeKeinSpeicherUndKeineAdresseAsync(Keymaske maske, string schluessel)
    {
        var zustand = await maske.SpeicherUndVerlaufAsync();
        Assert.That(zustand, Does.Not.Contain(schluessel).And.Not.Contain(schluessel[4..]).And.Not.Contain(schluessel[10..22]),
            "Klartext steht nie in Adresse, Speicher, Verlaufszustand oder Cookie");
    }

    private static Task<string> Alltext(Keymaske maske) => maske.Seite.Page.EvaluateAsync<string>("() => document.body.innerText");
}
