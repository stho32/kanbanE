using System.Text.Json;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;
using Welt = KanbanE.AcceptanceTests.Testsprache.Benutzerverwaltung.Benutzerverwaltung;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzerverwaltung;

// R00036, Kriterien „Passwort neu setzen in der Maske“ im Browser (Browser-Eigenes: Dialog, Fokus, Tastatur, Fehlerpfade, Passwort nirgends;
// Angriffsmatrix I0019–I0021 H12, H17, E3; Prüfliste Oberfläche aus AI-Team/entwickler.md).
[TestFixture]
[Category("Akzeptanz")]
public class PasswortNeuSetzenBrowserTests
{
    [TestCase(false, 1120)]
    [TestCase(true, 360)]
    public async Task Wenn_der_superadmin_jb_mit_vorschlag_ein_passwort_setzt_dann_meldet_sich_jb_damit_an_und_muss_es_ersetzen(bool dunkel, int breite)
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();
        await using var browser = await welt.MeldeImBrowserAnAsync(true, dunkel, breite);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await Expect(maske.ZeileVon("jb")).ToBeVisibleAsync();

        await Expect(maske.PasswortSetzenKnopf("sa")).ToHaveCountAsync(0);
        await Expect(maske.VerlaufKnopf("sa")).ToHaveCountAsync(1);
        await Expect(maske.PasswortSetzenKnopf("mi")).ToHaveCountAsync(1);
        await maske.OeffnePasswortSetzenAsync("jb");
        await Expect(maske.Neusetztitel).ToHaveTextAsync("Passwort neu setzen · Jonas Bauer (jb)");
        Assert.That(await maske.FokusIdAsync(), Is.EqualTo("benutzer-neues-passwort"));
        await Expect(maske.Neusetzhinweis).ToHaveTextAsync("Jonas Bauer muss das neue Passwort bei der nächsten Anmeldung ersetzen. Alle seine Sitzungen enden. " +
            "Die API-Keys des Benutzers pausieren, bis er das Passwort geändert hat.");
        await Expect(maske.Neusetzdialog).Not.ToContainTextAsync("bleiben gültig");
        await Expect(maske.NeuesPasswortfeld).ToHaveAttributeAsync("type", "password");
        await Expect(maske.NeuesPasswortfeld).ToHaveAttributeAsync("autocomplete", "new-password");
        IReadOnlyList<string> vorschlaege = [];
        var anfragen = await maske.ZaehleAnfragenAsync("/api/", async () => vorschlaege = await maske.ErzeugeNeusetzVorschlaegeAsync(200));
        Assert.That(anfragen, Is.Zero, "ohne Serveranfrage");
        Assert.That(vorschlaege.Where(vorschlag => vorschlag.Length != 20), Is.Empty);
        Assert.That(vorschlaege.Where(vorschlag => vorschlag.IndexOfAny(['0', 'O', '1', 'l', 'I']) >= 0), Is.Empty);
        Assert.That(vorschlaege.Distinct().Count(), Is.EqualTo(200));
        await Expect(maske.NeuesPasswortfeld).ToHaveAttributeAsync("type", "text");
        await maske.ErlaubeZwischenablageAsync();
        await maske.KopiereNeusetzVorschlagAsync();
        await Expect(maske.NeusetzenVorschlagsstatus).ToHaveTextAsync("Kopiert.");
        await Expect(maske.NeusetzenVorschlagsstatus).ToHaveAttributeAsync("role", "status");
        var kopiert = await maske.ZwischenablageAsync();
        Assert.That(kopiert, Is.EqualTo(vorschlaege[^1]));

        await maske.SetzePasswortAsync();

        await Expect(maske.Neusetzdialog).ToBeHiddenAsync();
        await Expect(maske.ZeileVon("jb")).ToContainTextAsync("muss Passwort ändern");
        await Expect(maske.Erfolg).ToHaveTextAsync("Das Passwort von Jonas Bauer wurde neu gesetzt.");
        await Expect(maske.PasswortSetzenKnopf("jb")).ToBeFocusedAsync();
        Assert.That(await welt.JbMeldetSichAnAsync(kopiert), Is.EqualTo((200, (bool?)true)));
        await maske.OeffnePasswortSetzenAsync("jb");
        await Expect(maske.NeuesPasswortfeld).ToHaveValueAsync("");
        await Expect(maske.NeuesPasswortfeld).ToHaveAttributeAsync("type", "password");
        Assert.That(await maske.ScrolltWaagerechtAsync(), Is.False);
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task Wenn_die_marke_gesetzt_wird_dann_steht_sie_weder_in_adresse_speicher_verlauf_protokoll_noch_dom()
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();
        await using var browser = await welt.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await maske.OeffnePasswortSetzenAsync("jb");

        var koerper = await maske.SammleGesendetePasswortkoerperAsync(async () =>
        {
            await maske.NeuesPasswortfeld.FillAsync(Welt.Marke);
            await maske.NeuesPasswortfeld.PressAsync("Enter");
            await Expect(maske.Neusetzdialog).ToBeHiddenAsync();
        });
        await maske.OeffneVerlaufAsync("jb");
        await Expect(maske.Verlaufszeilen.First).ToContainTextAsync("Passwort neu gesetzt");

        Assert.That(koerper.Count(inhalt => inhalt.Contains(Welt.Marke, StringComparison.Ordinal)), Is.EqualTo(1), "Positivkontrolle: die Marke stand im gesendeten Körper");
        Assert.That(await maske.SpeicherUndVerlaufAsync(), Does.Not.Contain(Welt.Marke));
        Assert.That(await maske.WertDesNeuenPasswortfeldsImDomAsync(), Is.Empty);
        Assert.That(welt.RohesProtokoll().Where(zeile => zeile.Contains(Welt.Marke, StringComparison.Ordinal)), Is.Empty);
        Assert.That((await welt.JbMeldetSichAnAsync(Welt.Marke)).Status, Is.EqualTo(200));
    }

    // Allquantor über die Fehlercodes, die der Browser vom Weg bekommen kann (aus der API-Beschreibung): Ort der Meldung, Titel, Feld.
    [Test]
    public async Task Wenn_der_server_jeden_fehlercode_des_weges_liefert_dann_steht_die_meldung_am_richtigen_ort_und_das_feld_bleibt_nach_400_oder_408()
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();
        await using var browser = await welt.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        var fehler = new (int Status, string Code, bool AmFeld, string Text)[]
        {
            (400, "passwort.zu-kurz", true, "Das Passwort ist zu kurz. Verwende mindestens 12 Zeichen."),
            (400, "passwort.zu-lang", true, "Das Passwort ist zu lang. Verwende höchstens 128 Zeichen."),
            (400, "anfrage.ungueltig", true, "Das Passwort konnte nicht gelesen werden. Gib es erneut ein."),
            (408, "anfrage.zu-langsam", false, "Die Übertragung hat zu lange gedauert. Sende das Passwort erneut."),
            (404, "benutzer.unbekannt", false, "Diesen Benutzer gibt es nicht mehr. Die Liste wurde neu geladen."),
            (409, "benutzer.superadmin-nur-notweg", false, "Das Passwort des Superadmin ändert nur er selbst oder der Notweg am Server."),
            (409, "benutzer.geloescht", false, "Dieser Benutzer wurde gelöscht. Die Liste wurde neu geladen."),
            (403, "recht.fehlt", false, "Nur der Superadmin darf Passwörter setzen."),
            (409, "unbekannt.neu", false, "Das Passwort konnte nicht gesetzt werden. Fehlercode: unbekannt.neu.")
        };
        var beschrieben = await welt.FehlercodesDesPasswortwegsFuerDenBrowserAsync();
        Assert.That(fehler.Select(fall => fall.Code).Where(code => code != "unbekannt.neu"), Is.EquivalentTo(beschrieben),
            "jeder Code, den der Browser vom Weg bekommen kann, ist abgetastet");
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);

        foreach (var (status, code, amFeld, text) in fehler)
        {
            await maske.BeantwortePasswortSetzenAsync(status, $$"""{"fehler":"{{code}}"}""");
            await maske.OeffnePasswortSetzenAsync("jb");
            await maske.NeuesPasswortfeld.FillAsync("Fehlerprobe-123456");
            await maske.SetzePasswortAsync();

            var meldung = maske.Neusetzmeldung;
            if (amFeld)
            {
                meldung = maske.NeuesPasswortFehler;
            }

            await Expect(meldung).ToHaveTextAsync(text);
            await Expect(meldung).ToHaveAttributeAsync("role", "alert");
            await Expect(maske.Neusetztitel).ToHaveTextAsync("Passwort neu setzen · Jonas Bauer (jb)");
            var istUebertragungZuLangsam = status == 408;
            if (istUebertragungZuLangsam)
            {
                await Expect(meldung).ToBeFocusedAsync();
                await Expect(maske.NeusetzenSendenKnopf).ToBeVisibleAsync();
                await Expect(maske.NeusetzenSendenKnopf).ToBeEnabledAsync();
            }

            var erwarteterWert = "";
            var behaeltEingabe = status is 400 or 408;
            if (behaeltEingabe)
            {
                erwarteterWert = "Fehlerprobe-123456";
            }

            await Expect(maske.NeuesPasswortfeld).ToHaveValueAsync(erwarteterWert, new() { Timeout = 3000 });
            await maske.HebeAbfangenAufAsync();
            await maske.NeusetzenAbbrechenKnopf.ClickAsync();
            await Expect(maske.Neusetzdialog).ToBeHiddenAsync();
        }

        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task Wenn_der_server_echt_400_und_404_liefert_dann_bleibt_das_feld_bzw_die_liste_wird_neu_geladen()
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();
        await welt.GegebenDieBenutzerAsync(new Testumgebung.Verzeichniseintrag("weg", "Wird Entfernt", "weg.login"));
        await using var browser = await welt.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await maske.OeffnePasswortSetzenAsync("jb");

        await maske.NeuesPasswortfeld.FillAsync("elf-zeichen");
        await maske.NeuesPasswortfeld.PressAsync("Enter");
        await Expect(maske.NeuesPasswortFehler).ToHaveTextAsync("Das Passwort ist zu kurz. Verwende mindestens 12 Zeichen.");
        await Expect(maske.NeuesPasswortfeld).ToHaveValueAsync("elf-zeichen");
        await Expect(maske.NeuesPasswortfeld).ToBeFocusedAsync();
        await maske.DrueckeAsync("Escape");
        await Expect(maske.PasswortSetzenKnopf("jb")).ToBeFocusedAsync();

        await maske.OeffnePasswortSetzenAsync("weg");
        await welt.EntferneBenutzerAusDerDatenbankAsync("weg.login");
        await maske.NeuesPasswortfeld.FillAsync("Neues-Passwort-2026");
        await maske.SetzePasswortAsync();
        await Expect(maske.Neusetzmeldung).ToHaveTextAsync("Diesen Benutzer gibt es nicht mehr. Die Liste wurde neu geladen.");
        await Expect(maske.NeuesPasswortfeld).ToHaveValueAsync("");
        await Expect(maske.ZeileVon("weg")).ToHaveCountAsync(0);
    }

    // Prüfliste „Senden“: Doppelklick und doppeltes Enter senden einmal; während des Sendens ist alles gesperrt; Netzabbruch ist erneut sendbar.
    [Test]
    public async Task Wenn_bei_langsamem_server_doppelt_gesendet_wird_dann_genau_eine_anfrage_und_bei_netzabbruch_erneut_sendbar()
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();
        await using var browser = await welt.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);

        await maske.OeffnePasswortSetzenAsync("jb");
        await maske.VerzoegerePasswortSetzenAsync(2000);
        await maske.NeuesPasswortfeld.FillAsync("Doppelt-gesendet-2026");
        var koerper = await maske.SammleGesendetePasswortkoerperAsync(async () =>
        {
            await maske.NeuesPasswortfeld.PressAsync("Enter");
            await maske.NeuesPasswortfeld.PressAsync("Enter");
            await maske.DruckeTrotzSperreAsync(maske.NeusetzenSendenKnopf);
            await maske.SendeFormularErneutAsync();
            await Expect(maske.NeusetzenSendenKnopf).ToBeDisabledAsync();
            await Expect(maske.Neusetzdialog.GetByRole(AriaRole.Button, new() { Name = "Vorschlag erzeugen", Exact = true })).ToBeDisabledAsync();
            await Expect(maske.Neusetzdialog).ToBeHiddenAsync(new() { Timeout = 8000 });
        });
        Assert.That(koerper, Has.Count.EqualTo(1));
        Assert.That(await welt.GesetztzeilenAsync(), Is.EqualTo(1));
        await maske.HebeAbfangenAufAsync();

        await maske.OeffnePasswortSetzenAsync("jb");
        await maske.BrichPasswortSetzenAbAsync();
        await maske.NeuesPasswortfeld.FillAsync("Nach-Abbruch-2026x");
        await maske.SetzePasswortAsync();
        await Expect(maske.Neusetzmeldung).ToHaveTextAsync("Passwort setzen fehlgeschlagen. Prüfe die Verbindung und sende erneut.");
        await Expect(maske.NeuesPasswortfeld).ToHaveValueAsync("Nach-Abbruch-2026x");
        await maske.HebeAbfangenAufAsync();
        await maske.SetzePasswortAsync();
        await Expect(maske.Neusetzdialog).ToBeHiddenAsync();
        Assert.That((await welt.JbMeldetSichAnAsync("Nach-Abbruch-2026x")).Status, Is.EqualTo(200));
    }

    // Prüfliste „Senden“: eine späte Antwort nach dem Weggehen zeigt nichts mehr.
    [Test]
    public async Task Wenn_die_antwort_erst_nach_dem_weggehen_kommt_dann_zeigt_die_maske_nichts_davon()
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();
        await using var browser = await welt.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await maske.OeffnePasswortSetzenAsync("jb");
        await maske.VerzoegerePasswortSetzenAsync(1500);
        await maske.NeuesPasswortfeld.FillAsync("Spaete-Antwort-2026");

        await maske.SetzePasswortAsync();
        await maske.OeffneAdresseAsync("#/");
        await Expect(maske.Neusetzdialog).ToBeHiddenAsync();
        await maske.WarteAsync(2500);

        await Expect(maske.Erfolg).ToHaveTextAsync("");
        await Expect(maske.Neusetzdialog).ToBeHiddenAsync();
        Assert.That(await maske.FokusIdAsync(), Is.Not.EqualTo("benutzer-neues-passwort"));
    }

    [Test]
    public async Task Wenn_mit_der_tastatur_bedient_wird_dann_bleibt_tab_im_dialog_und_esc_schliesst_ohne_anfrage()
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();
        await using var browser = await welt.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await maske.OeffnePasswortSetzenAsync("jb");

        var imDialog = new List<bool>();
        for (var schritt = 0; schritt < 8; schritt++)
        {
            await maske.DrueckeAsync("Tab");
            imDialog.Add(await maske.FokusLiegtImDialogAsync());
        }

        for (var schritt = 0; schritt < 8; schritt++)
        {
            await maske.DrueckeAsync("Shift+Tab");
            imDialog.Add(await maske.FokusLiegtImDialogAsync());
        }

        var anfragen = await maske.ZaehleAnfragenAsync("/passwort", async () =>
        {
            await maske.NeuesPasswortfeld.FillAsync("Nicht-gesendet-2026");
            await maske.DrueckeAsync("Escape");
        });

        Assert.That(imDialog, Has.All.True);
        Assert.That(anfragen, Is.Zero);
        await Expect(maske.Neusetzdialog).ToBeHiddenAsync();
        await Expect(maske.PasswortSetzenKnopf("jb")).ToBeFocusedAsync();
    }

    [Test]
    public async Task Wenn_der_name_markup_enthaelt_dann_steht_er_in_dialogtitel_und_verlauf_als_text()
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        const string name = "<img src=x onerror=\"window.__x=1\">";
        await welt.GegebenDieBenutzerAsync(new Testumgebung.Verzeichniseintrag("xs", name, "xs.login"));
        await welt.GegebenEinVerlaufseintragDurchAsync("xs.login", "xs.login");
        await using var browser = await welt.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);

        await maske.OeffnePasswortSetzenAsync("xs");
        await Expect(maske.Neusetztitel).ToHaveTextAsync($"Passwort neu setzen · {name} (xs)");
        await maske.DrueckeAsync("Escape");
        await maske.OeffneVerlaufAsync("xs");
        await Expect(maske.Verlaufszeilen).ToHaveCountAsync(1);
        await Expect(maske.Verlaufszeilen.First).ToContainTextAsync($"{name} (xs)");

        Assert.That(await maske.MarkeGesetztAsync(), Is.False);
        Assert.That(await browser.Benutzer.Neusetzdialog.Locator("img").CountAsync() + await maske.Verlaufsdialog.Locator("img").CountAsync(), Is.Zero);
    }

    // Kartenkommentar #187: ein Vorschlag im Klartext darf nicht aus dem Rückwärts-Cache zurückkehren — in beiden Dialogen.
    [TestCase("anlegen")]
    [TestCase("neusetzen")]
    public async Task Wenn_die_seite_mit_offenem_vorschlag_verlassen_und_aus_dem_rueckwaertscache_geholt_wird_dann_ist_kein_passwort_mehr_da(string dialog)
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync();
        await using var browser = await welt.MeldeImBrowserAnAsync(true, mitRueckwaertsCache: true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        string vorschlag;
        if (dialog == "anlegen")
        {
            await maske.OeffneAnlegenAsync();
            await maske.ErzeugeVorschlagAsync();
            vorschlag = await maske.Passwortfeld.InputValueAsync();
        }
        else
        {
            await maske.OeffnePasswortSetzenAsync("jb");
            await maske.ErzeugeNeusetzVorschlagAsync();
            vorschlag = await maske.NeuesPasswortfeld.InputValueAsync();
        }

        Assert.That(vorschlag, Has.Length.EqualTo(20), "Positivkontrolle: der Vorschlag stand im Feld");

        await maske.VerlasseZuFremdemDokumentAsync();
        await browser.ZurueckAsync();

        var beimWiederherstellen = await maske.WarteAufWiederherstellungAusDemCacheAsync();
        Assert.That(beimWiederherstellen, Does.Not.Contain(vorschlag));
        using var gelesen = JsonDocument.Parse(beimWiederherstellen);
        Assert.That(gelesen.RootElement.GetProperty("offen").GetArrayLength(), Is.Zero, "kein Dialog ist beim Wiederherstellen offen");
    }
}
