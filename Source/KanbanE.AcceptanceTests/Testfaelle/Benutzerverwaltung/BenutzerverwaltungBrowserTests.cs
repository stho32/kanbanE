using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;
using Verwaltung = KanbanE.AcceptanceTests.Testsprache.Benutzerverwaltung.Benutzerverwaltung;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzerverwaltung;

[TestFixture]
[Category("Akzeptanz")]
public class BenutzerverwaltungBrowserTests
{
    private const string Passwortmarke = "Marke-7f3a-Passwort";

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_das_Kuerzel_vergeben_ist_dann_bleibt_der_Fokus_beim_Senden_am_Ausloeser_und_landet_danach_im_Kuerzelfeld(bool mitEnter)
    {
        await using var verwaltung = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        Assert.That((await verwaltung.WennDerSuperadminJbAnlegtAsync()).Status, Is.EqualTo(201));
        await using var browser = await verwaltung.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await maske.OeffneAnlegenAsync();
        await maske.FuelleAusAsync("jb2", "jb", "Jonas Bauer", Verwaltung.PasswortVonJb);

        await maske.PruefeFokusBisZurKuerzelabweisungAsync(mitEnter);
        Assert.That(await verwaltung.BenutzerMitAnmeldenameAsync("jb2"), Is.Empty);
    }

    [TestCase(false, 1120)]
    [TestCase(true, 360)]
    public async Task Wenn_der_superadmin_die_liste_oeffnet_blaettert_neu_laedt_zurueckgeht_anlegt_und_sucht_dann_folgt_die_maske_der_adresse(bool dunkel, int breite)
    {
        await using var verwaltung = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await verwaltung.GegebenNummerierteBenutzerAsync("Nutzer", "n", 43);
        await using var browser = await verwaltung.MeldeImBrowserAnAsync(true, dunkel, breite);
        var maske = browser.Benutzer;

        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await Expect(maske.Zeilen).ToHaveCountAsync(40);
        Assert.That(await maske.AuswahlwertFuerSchmaleFensterAsync(), Is.EqualTo(Benutzermaske.Listenroute));
        await Expect(maske.Namen.First).ToHaveTextAsync("mi");
        await Expect(maske.Zeilen.First).ToContainTextAsync("aktiv");
        await maske.BlaettereWeiterAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(5);
        Assert.That(maske.Adresse, Does.EndWith("#/instanz/benutzer?seite=2"));
        await browser.NeuLadenAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(5);
        await Expect(maske.Namen.Last).ToHaveTextAsync("Superadmin");
        await browser.ZurueckAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(40);

        await maske.OeffneAnlegenAsync();
        Assert.That(await maske.FokusIdAsync(), Is.EqualTo("benutzer-anmeldename"));
        await Expect(maske.Dialog.GetByText("Kürzel später nur mit Folgen änderbar; ein früheres Kürzel wird nie wieder frei.")).ToBeVisibleAsync();
        await Expect(maske.Dialog.Locator("input:not([type=search])")).ToHaveCountAsync(4);
        await maske.FuelleAusAsync("jb", "jb", "Jonas Bauer", Verwaltung.PasswortVonJb);
        await maske.Passwortfeld.PressAsync("Enter");
        await Expect(maske.Dialog).ToBeHiddenAsync();
        await Expect(maske.Namen.First).ToHaveTextAsync("Jonas Bauer");
        await Expect(maske.Zeilen.First).ToContainTextAsync("muss Passwort ändern");
        await Expect(maske.Erfolg).ToHaveTextAsync("Jonas Bauer wurde angelegt.");
        Assert.That(await maske.FokusIdAsync(), Is.EqualTo("benutzer-neu"));
        Assert.That(await verwaltung.AnmeldestatusAsync("jb", Verwaltung.PasswortVonJb), Is.EqualTo(200));
        await maske.OeffneAnlegenAsync();
        await Expect(maske.Passwortfeld).ToHaveValueAsync("");
        await Expect(maske.Passwortfeld).ToHaveAttributeAsync("type", "password");
        await maske.DrueckeAsync("Escape");
        await Expect(maske.Dialog).ToBeHiddenAsync();
        Assert.That(await maske.FokusIdAsync(), Is.EqualTo("benutzer-neu"));

        await maske.SucheAsync("bauer");
        await Expect(maske.Zeilen).ToHaveCountAsync(1);
        await Expect(maske.Namen).ToHaveTextAsync("Jonas Bauer");
        await browser.NeuLadenAsync();
        await Expect(maske.Suchfeld).ToHaveValueAsync("bauer");
        await Expect(maske.Zeilen).ToHaveCountAsync(1);
        await maske.SucheAsync("zzz");
        await Expect(maske.Leer).ToHaveTextAsync("Keine Benutzer gefunden.");
        await Expect(maske.Liste).ToBeHiddenAsync();
        Assert.That(await maske.ScrolltWaagerechtAsync(), Is.False);
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task Wenn_mi_die_adresse_der_benutzerliste_aufruft_dann_liest_er_nur_den_hinweis_und_hat_keinen_weg_dorthin()
    {
        await using var verwaltung = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await using var browser = await verwaltung.MeldeImBrowserAnAsync(false);
        var maske = browser.Benutzer;

        await browser.Signale.PruefeKeinenZugangAsync();
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);

        await Expect(maske.OhneRecht.GetByText("Nur der Superadmin darf Benutzer verwalten.")).ToBeVisibleAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(0);
        await Expect(maske.AnlegenKnopf).ToBeHiddenAsync();
        await maske.OeffneAdresseAsync("#/");
        await Expect(maske.OhneRecht).ToBeHiddenAsync();
    }

    [Test]
    public async Task Wenn_namen_markup_enthalten_oder_sehr_lang_sind_dann_erscheinen_sie_ueberall_als_text_ohne_waagerechtes_scrollen()
    {
        await using var verwaltung = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        string[] namen = ["<img src=x onerror=\"window.__x=1\">", "<script>window.__x=1</script>", "\"><svg onload=window.__x=1>",
            "javascript:window.__x=1", "{{7*7}}", "${7*7}", "\u05D0\u05D1 12 b", new string('L', 200)];
        await verwaltung.GegebenDieBenutzerAsync(namen.Select((name, nummer) => new Verzeichniseintrag($"x{nummer}", name, $"x{nummer}.login")).ToArray());
        await verwaltung.GegebenDieBenutzerAsync(new Verzeichniseintrag("lg", "Lang Login", new string('a', 64)));
        await using var browser = await verwaltung.MeldeImBrowserAnAsync(true, false, 360);
        var maske = browser.Benutzer;

        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute + "?q=%3Cimg%20src%3Dx%20onerror%3Dwindow.__x%3D1%3E");
        await Expect(maske.Suchfeld).ToHaveValueAsync("<img src=x onerror=window.__x=1>");
        await Expect(maske.Leer).ToBeVisibleAsync();
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute + "?seite=0");
        await Expect(maske.Zeilen).ToHaveCountAsync(11);

        var texte = await maske.Namen.AllTextContentsAsync();
        Assert.That(texte, Is.SupersetOf(namen));
        Assert.That(await maske.ElementeAusServertextAsync(), Is.EqualTo(0));
        Assert.That(await maske.MarkeGesetztAsync(), Is.False);
        Assert.That(await maske.ScrolltWaagerechtAsync(), Is.False);
        Assert.That(maske.Adresse, Does.EndWith(Benutzermaske.Listenroute), "eine ungültige Seite fällt auf Seite 1 zurück");
        await Expect(maske.Zeilen.Filter(new() { HasText = new string('a', 64) })).ToHaveCountAsync(1);
        await Expect(maske.Zeilen.Filter(new() { HasText = "x0.login" })).ToContainTextAsync("x0");

        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute + "?q=" + new string('q', 10000));
        await Expect(maske.Suchfeld).ToHaveValueAsync("");
        await Expect(maske.Zeilen).ToHaveCountAsync(11);
    }

    [Test]
    public async Task Wenn_der_server_langsam_ist_scheitert_oder_die_sitzung_endet_dann_zeigt_die_liste_laden_fehler_mit_erneut_laden_und_die_anmeldung()
    {
        await using var verwaltung = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await using var browser = await verwaltung.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;

        await maske.VerzoegereListeAsync(1500);
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await Expect(maske.Laedt).ToHaveTextAsync("Benutzerliste lädt …");
        await Expect(maske.Leer).ToBeHiddenAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(0);
        await Expect(maske.Zeilen).ToHaveCountAsync(2);
        await maske.HebeAbfangenAufAsync();

        await maske.BeantworteListeAsync(500, "{}");
        await browser.NeuLadenAsync();
        await Expect(maske.Ladefehler).ToContainTextAsync("Die Benutzerliste konnte nicht geladen werden.");
        await Expect(maske.Leer).ToBeHiddenAsync();
        await maske.HebeAbfangenAufAsync();
        await maske.Ladefehler.GetByRole(AriaRole.Button, new() { Name = "Erneut laden" }).ClickAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(2);

        await maske.BeantworteListeAsync(401, "{\"fehler\":\"anmeldung.erforderlich\"}");
        await maske.SucheAsync("s");
        await Expect(maske.Liste).ToBeHiddenAsync();
        await Expect(maske.Anmeldeseite).ToBeVisibleAsync();
        await Expect(maske.Suchfeld).ToBeHiddenAsync();
    }

    [Test]
    public async Task Wenn_der_server_jeden_fehlercode_des_anlegens_liefert_dann_steht_die_meldung_am_richtigen_ort_und_das_passwort_bleibt_nach_400_oder_408()
    {
        await using var verwaltung = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await using var browser = await verwaltung.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await Expect(maske.Zeilen).ToHaveCountAsync(2);
        var faelle = new (int Status, string Code, string Ort, string Text, bool PasswortBleibt)[]
        {
            (400, "anmeldename.ungueltig", "anmeldename", "Verwende 1 bis 64 Zeichen", true),
            (400, "kuerzel.ungueltig", "kuerzel", "Verwende 1 bis 8 Kleinbuchstaben", true),
            (400, "name.ungueltig", "name", "Gib einen Namen mit 1 bis 200 Zeichen", true),
            (400, "passwort.zu-kurz", "passwort", "Das Passwort ist zu kurz.", true),
            (400, "passwort.zu-lang", "passwort", "Das Passwort ist zu lang.", true),
            (408, "anfrage.zu-langsam", "", "Die Übertragung hat zu lange gedauert. Sende die Benutzerdaten erneut.", true),
            (409, "benutzer.kuerzel-vergeben", "kuerzel", "Auch frühere Kürzel und Kürzel gelöschter Benutzer bleiben vergeben", false),
            (409, "benutzer.anmeldename-vergeben", "anmeldename", "auch gelöschte Namen bleiben vergeben", false),
            (403, "recht.fehlt", "", "Nur der Superadmin darf Benutzer verwalten.", false),
            (418, "benutzer.unerwartet", "", "Fehlercode: benutzer.unerwartet.", false)
        };

        foreach (var fall in faelle)
        {
            await maske.BeantworteAnlegenAsync(fall.Status, $"{{\"fehler\":\"{fall.Code}\"}}");
            await maske.OeffneAnlegenAsync();
            await maske.FuelleAusAsync("jb", "jb", "Jonas Bauer", Verwaltung.PasswortVonJb);
            await maske.KlickeAnlegenAsync();
            var meldungsort = maske.Dialogmeldung;
            if (fall.Ort != "")
            {
                meldungsort = maske.Feldfehler(fall.Ort);
                await Expect(maske.Feld(fall.Ort)).ToBeFocusedAsync();
            }

            await Expect(meldungsort).ToBeVisibleAsync();
            await Expect(meldungsort).ToContainTextAsync(fall.Text);
            await Expect(meldungsort).ToHaveAttributeAsync("role", "alert");
            var istRechtefehler = fall.Status == 403;
            await Expect(maske.Abbrechenknopf).ToHaveTextAsync(istRechtefehler ? "Schließen" : "Abbrechen");
            if (istRechtefehler)
            {
                await Expect(maske.Anlegeknopf).ToBeHiddenAsync();
            }
            else
            {
                await Expect(maske.Anlegeknopf).ToBeVisibleAsync();
                await Expect(maske.Anlegeknopf).ToBeEnabledAsync();
            }

            await Expect(maske.Feld("anmeldename")).ToHaveValueAsync("jb");
            await Expect(maske.Feld("kuerzel")).ToHaveValueAsync("jb");
            await Expect(maske.Feld("name")).ToHaveValueAsync("Jonas Bauer");
            var passwort = "";
            if (fall.PasswortBleibt)
            {
                passwort = Verwaltung.PasswortVonJb;
            }

            await Expect(maske.Passwortfeld).ToHaveValueAsync(passwort, new() { Timeout = 2000 });
            await maske.DrueckeAsync("Escape");
            await Expect(maske.Dialog).ToBeHiddenAsync();
            await maske.HebeAbfangenAufAsync();
        }

        await verwaltung.WennDerSuperadminJbAnlegtAsync();
        await maske.OeffneAnlegenAsync();
        await maske.FuelleAusAsync("jonas", "jb", "Jonas Berger", Verwaltung.PasswortVonJb);
        await maske.KlickeAnlegenAsync();
        await Expect(maske.Feldfehler("kuerzel")).ToHaveTextAsync("Das Kürzel ist schon vergeben. Auch frühere Kürzel und Kürzel gelöschter Benutzer bleiben vergeben.");
        await Expect(maske.Passwortfeld).ToHaveValueAsync("");
        await maske.FuelleAusAsync("jb", "jb2", "Jonas Berger", Verwaltung.PasswortVonJb);
        await maske.KlickeAnlegenAsync();
        await Expect(maske.Feldfehler("anmeldename")).ToHaveTextAsync("Der Anmeldename ist schon vergeben; auch gelöschte Namen bleiben vergeben.");
        Assert.That(await verwaltung.BenutzerMitAnmeldenameAsync("jb"), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Wenn_der_superadmin_bei_langsamem_server_doppelt_klickt_oder_die_verbindung_abbricht_dann_genau_eine_anfrage_und_ein_benutzer()
    {
        await using var verwaltung = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await using var browser = await verwaltung.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await Expect(maske.Zeilen).ToHaveCountAsync(2);

        await maske.BrichAnlegenAbAsync();
        await maske.OeffneAnlegenAsync();
        await maske.FuelleAusAsync("jb", "jb", "Jonas Bauer", Verwaltung.PasswortVonJb);
        await maske.KlickeAnlegenAsync();
        await Expect(maske.Dialogmeldung).ToContainTextAsync("Anlegen fehlgeschlagen.");
        await Expect(maske.Feld("anmeldename")).ToHaveValueAsync("jb");
        await Expect(maske.Passwortfeld).ToHaveValueAsync("");
        await maske.HebeAbfangenAufAsync();

        await maske.VerzoegereAnlegenAsync(2000);
        await maske.Passwortfeld.FillAsync(Verwaltung.PasswortVonJb);
        var anfragen = await maske.ZaehleAnfragenAsync("/api/benutzer", async () =>
        {
            await maske.Dialog.GetByRole(AriaRole.Button, new() { Name = "Anlegen", Exact = true }).DblClickAsync();
            await maske.Passwortfeld.PressAsync("Enter");
            await Expect(maske.Dialog).ToBeHiddenAsync(new() { Timeout = 8000 });
        });

        Assert.That(anfragen, Is.EqualTo(2), "genau eine Anlegeanfrage und danach das Neuladen der Liste");
        await Expect(maske.Namen.First).ToHaveTextAsync("Jonas Bauer");
        await Expect(browser.Benutzer.Feldfehler("kuerzel")).ToBeHiddenAsync();
        Assert.That(await verwaltung.BenutzerMitAnmeldenameAsync("jb"), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Wenn_der_dialog_offen_ist_dann_bleibt_der_fokus_bei_tab_und_umschalt_tab_im_dialog_und_esc_schliesst_ohne_anlegen()
    {
        await using var verwaltung = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await using var browser = await verwaltung.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        var vorher = await verwaltung.AnzahlBenutzerAsync();
        await maske.OeffneAnlegenAsync();
        await maske.FuelleAusAsync("jb", "jb", "Jonas Bauer", Verwaltung.PasswortVonJb);

        var ausserhalb = new List<string>();
        foreach (var taste in Enumerable.Repeat("Tab", 12).Concat(Enumerable.Repeat("Shift+Tab", 12)))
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
        Assert.That(await maske.FokusIdAsync(), Is.EqualTo("benutzer-neu"));
        Assert.That(await verwaltung.AnzahlBenutzerAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_der_superadmin_ein_passwort_vergibt_oder_vorschlagen_laesst_dann_steht_es_nirgends_ausser_im_gesendeten_koerper()
    {
        await using var verwaltung = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await using var browser = await verwaltung.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await Expect(maske.Zeilen).ToHaveCountAsync(2);

        await maske.OeffneAnlegenAsync();
        await Expect(maske.Passwortfeld).ToHaveAttributeAsync("type", "password");
        await Expect(maske.Passwortfeld).ToHaveAttributeAsync("autocomplete", "new-password");
        var koerper = await maske.SammleGesendeteKoerperAsync(async () =>
        {
            await maske.FuelleAusAsync("jb", "jb", "Jonas Bauer", Passwortmarke);
            await maske.KlickeAnlegenAsync();
            await Expect(maske.Dialog).ToBeHiddenAsync();
            await maske.OeffneAnlegenAsync();
            await maske.FuelleAusAsync("jb", "jb", "Jonas Bauer", Passwortmarke);
            await maske.KlickeAnlegenAsync();
            await Expect(maske.Feldfehler("kuerzel")).ToBeVisibleAsync();
        });
        await Expect(maske.Passwortfeld).ToHaveValueAsync("");
        await maske.DrueckeAsync("Escape");
        await Expect(maske.Dialog).ToBeHiddenAsync();

        Assert.That(koerper.Count(inhalt => inhalt.Contains(Passwortmarke, StringComparison.Ordinal)), Is.EqualTo(2), "Positivkontrolle: die Marke stand im gesendeten Körper");
        Assert.That(await maske.SpeicherUndVerlaufAsync(), Does.Not.Contain(Passwortmarke));
        Assert.That(await maske.AttributwertDesPasswortfeldsAsync(), Is.Empty);
        Assert.That(verwaltung.Konsolenausgabe().Concat(verwaltung.RoheDateizeilen()).Where(zeile => zeile.Contains(Passwortmarke, StringComparison.Ordinal)), Is.Empty);

        await maske.SetzeZufallAsync("""
            () => { window.__zufallsaufrufe = 0; window.__mathRandom = 0; const echt = crypto.getRandomValues.bind(crypto);
              crypto.getRandomValues = feld => { window.__zufallsaufrufe++; return echt(feld); };
              Math.random = () => { window.__mathRandom++; return 0.5; }; }
            """);
        await maske.OeffneAnlegenAsync();
        IReadOnlyList<string> vorschlaege = [];
        var anfragenBeimVorschlag = await maske.ZaehleAnfragenAsync("/api/", async () => vorschlaege = await maske.ErzeugeVorschlaegeAsync(200));
        Assert.That(anfragenBeimVorschlag, Is.EqualTo(0));
        Assert.That(vorschlaege.Where(vorschlag => vorschlag.Length != 20), Is.Empty);
        Assert.That(vorschlaege.Where(vorschlag => vorschlag.IndexOfAny(['0', 'O', '1', 'l', 'I']) >= 0), Is.Empty);
        Assert.That(vorschlaege.Where(vorschlag => vorschlag.Distinct().Count() == 1), Is.Empty);
        Assert.That(vorschlaege.Distinct().Count(), Is.EqualTo(200));
        Assert.That(await browser.Benutzer.Passwortfeld.EvaluateAsync<string>("feld => feld.type + '|' + getComputedStyle(feld).fontFamily"),
            Does.StartWith("text|").And.Contain("mono").IgnoreCase);
        await Expect(maske.Passworthilfe).ToHaveTextAsync("20 Zeichen erzeugt. Gib das Passwort dem Benutzer weiter; es wird danach nicht mehr angezeigt.");
        Assert.That(await maske.Passwortfeld.EvaluateAsync<int>("() => window.__mathRandom"), Is.EqualTo(0));
        Assert.That(await maske.Passwortfeld.EvaluateAsync<int>("() => window.__zufallsaufrufe"), Is.GreaterThanOrEqualTo(200));
        await maske.ErlaubeZwischenablageAsync();
        await maske.KopiereVorschlagAsync();
        await Expect(maske.Vorschlagsstatus).ToHaveTextAsync("Kopiert.");
        Assert.That(await maske.ZwischenablageAsync(), Is.EqualTo(vorschlaege[^1]));

        await maske.SetzeZufallAsync("() => { crypto.getRandomValues = feld => { feld.fill(255); return feld; }; }");
        await maske.ErzeugeVorschlagAsync();
        await Expect(maske.Vorschlagsstatus).ToHaveTextAsync("Kein Vorschlag möglich. Bitte erneut versuchen.");
        await maske.SetzeZufallAsync("() => { let zaehler = 0; crypto.getRandomValues = feld => { for (let i = 0; i < feld.length; i++) { feld[i] = 203 - (zaehler++ % 3) * 68; } return feld; }; }");
        await maske.ErzeugeVorschlagAsync();
        var markenvorschlag = await maske.Passwortfeld.InputValueAsync();
        Assert.That(markenvorschlag, Is.EqualTo(string.Concat(Enumerable.Repeat("@@@", 7))[..20]), "203, 135 und 67 sind je das letzte Zeichen des Vorrats");
        await maske.FuelleAusAsync("vs", "vs", "Vera Vorschlag", markenvorschlag);
        await maske.KlickeAnlegenAsync();
        await Expect(maske.Dialog).ToBeHiddenAsync();
        await maske.OeffneAnlegenAsync();
        await Expect(maske.Passwortfeld).ToHaveValueAsync("");
        await Expect(maske.Passwortfeld).ToHaveAttributeAsync("type", "password");
        Assert.That(await verwaltung.AnmeldestatusAsync("vs", markenvorschlag), Is.EqualTo(200));
        Assert.That(await maske.SpeicherUndVerlaufAsync(), Does.Not.Contain(markenvorschlag));
    }

    [TestCase(360)]
    [TestCase(1280)]
    public async Task Wenn_bei_fokussiertem_suchfeld_im_browser_zurueckgegangen_wird_dann_zeigen_feld_adresse_und_liste_wieder_den_alten_suchtext(int breite)
    {
        await using var verwaltung = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await verwaltung.GegebenNummerierteBenutzerAsync("Nutzer", "n", 43);
        await using var browser = await verwaltung.MeldeImBrowserAnAsync(true, false, breite);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute + "?q=Nutzer");
        await Expect(maske.Zeilen).ToHaveCountAsync(40);
        await maske.BlaettereWeiterAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(3);

        await maske.SucheAsync("zzz");
        await Expect(maske.Leer).ToBeVisibleAsync();
        await Expect(maske.Suchfeld).ToBeFocusedAsync();
        await browser.ZurueckAsync();

        await Expect(maske.Suchfeld).ToHaveValueAsync("Nutzer");
        await Expect(maske.Zeilen).ToHaveCountAsync(40);
        Assert.That(maske.Adresse, Does.EndWith("#/instanz/benutzer?q=Nutzer"));
        await Expect(maske.Suchfeld).ToHaveValueAsync("Nutzer", new() { Timeout = 1500 });
    }

    [Test]
    public async Task Wenn_beim_tippen_die_antwort_eintrifft_dann_bleibt_der_weitergetippte_text_im_feld()
    {
        await using var verwaltung = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await verwaltung.GegebenNummerierteBenutzerAsync("Nutzer", "n", 43);
        await using var browser = await verwaltung.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await Expect(maske.Zeilen).ToHaveCountAsync(40);

        await maske.VerzoegereListeAsync(1200);
        await maske.SucheAsync("Nutz");
        await Expect(maske.Laedt).ToBeVisibleAsync();
        await maske.Suchfeld.PressSequentiallyAsync("er 4");
        await Expect(maske.Zeilen).ToHaveCountAsync(4, new() { Timeout = 6000 });

        await Expect(maske.Suchfeld).ToHaveValueAsync("Nutzer 4");
    }

    [Test]
    public async Task Wenn_die_seite_hinter_der_letzten_aufgerufen_wird_dann_steht_ein_hinweis_mit_weg_zur_letzten_seite_statt_keine_benutzer()
    {
        await using var verwaltung = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await verwaltung.GegebenNummerierteBenutzerAsync("Nutzer", "n", 43);
        await using var browser = await verwaltung.MeldeImBrowserAnAsync(true, false, 360);
        var maske = browser.Benutzer;

        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute + "?seite=9");

        await Expect(maske.SeiteJenseitsDesEndes).ToContainTextAsync("Seite 9 gibt es nicht");
        await Expect(maske.SeiteJenseitsDesEndes).ToContainTextAsync("2 Seiten");
        await Expect(maske.Leer).ToBeHiddenAsync();
        await maske.SeiteJenseitsDesEndes.GetByRole(AriaRole.Button, new() { Name = "Zur letzten Seite" }).ClickAsync();
        await Expect(maske.Zeilen).ToHaveCountAsync(5);
        Assert.That(maske.Adresse, Does.EndWith("#/instanz/benutzer?seite=2"));
        await Expect(maske.SeiteJenseitsDesEndes).ToBeHiddenAsync();

        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute + "?q=zzz&seite=2");
        await Expect(maske.Leer).ToHaveTextAsync("Keine Benutzer gefunden.");
        await Expect(maske.SeiteJenseitsDesEndes).ToBeHiddenAsync();
    }

    [Test]
    public async Task Wenn_der_anlage_post_laeuft_dann_erzeugt_und_kopiert_der_vorschlag_nichts_und_der_gesendete_vorschlag_gilt()
    {
        await using var verwaltung = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await using var browser = await verwaltung.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await Expect(maske.Zeilen).ToHaveCountAsync(2);
        await maske.ErlaubeZwischenablageAsync();
        await maske.OeffneAnlegenAsync();
        await maske.FuelleAusAsync("jb", "jb", "Jonas Bauer", "wird-ersetzt-0");
        await maske.ErzeugeVorschlagAsync();
        var vorschlagA = await maske.Passwortfeld.InputValueAsync();
        await maske.KopiereVorschlagAsync();
        await Expect(maske.Vorschlagsstatus).ToHaveTextAsync("Kopiert.");

        await maske.SchreibeInZwischenablageAsync("Ablenkung");
        await maske.VerzoegereAnlegenAsync(2500);
        await maske.KlickeAnlegenAsync();
        await Expect(maske.Sendestatus).ToHaveTextAsync("Benutzer wird angelegt …");
        await Expect(maske.VorschlagErzeugenKnopf).ToBeDisabledAsync();
        await Expect(maske.VorschlagKopierenKnopf).ToBeDisabledAsync();
        await maske.DruckeTrotzSperreAsync(maske.VorschlagErzeugenKnopf);
        await maske.DruckeTrotzSperreAsync(maske.VorschlagKopierenKnopf);
        await maske.Passwortfeld.PressAsync("Enter").WaitAsync(TimeSpan.FromSeconds(3));

        await Expect(maske.Passwortfeld).ToHaveValueAsync(vorschlagA);
        await Expect(maske.Vorschlagsstatus).Not.ToHaveTextAsync("Kopiert.");
        Assert.That(await maske.ZwischenablageAsync(), Is.EqualTo("Ablenkung"), "kein Kopieren während des Sendens");
        await Expect(maske.Dialog).ToBeHiddenAsync(new() { Timeout = 8000 });
        Assert.That(await verwaltung.AnmeldestatusAsync("jb", vorschlagA), Is.EqualTo(200));
    }

    [Test]
    public async Task Wenn_der_anlage_post_scheitert_dann_sind_vorschlag_und_kopieren_wieder_bedienbar()
    {
        await using var verwaltung = await Verwaltung.GegebenEineEingerichteteInstanzMitMiAsync();
        await using var browser = await verwaltung.MeldeImBrowserAnAsync(true);
        var maske = browser.Benutzer;
        await maske.OeffneAdresseAsync(Benutzermaske.Listenroute);
        await Expect(maske.Zeilen).ToHaveCountAsync(2);
        await maske.BeantworteAnlegenAsync(400, "{\"fehler\":\"name.ungueltig\"}");
        await maske.OeffneAnlegenAsync();
        await maske.FuelleAusAsync("jb", "jb", "Jonas Bauer", "wird-ersetzt-0");
        await maske.ErzeugeVorschlagAsync();
        var vorschlag = await maske.Passwortfeld.InputValueAsync();
        await maske.KlickeAnlegenAsync();
        await Expect(maske.Feldfehler("name")).ToBeVisibleAsync();

        await Expect(maske.VorschlagErzeugenKnopf).ToBeEnabledAsync();
        await Expect(maske.VorschlagKopierenKnopf).ToBeEnabledAsync();
        await Expect(maske.Passwortfeld).ToBeEditableAsync();
        await Expect(maske.Passwortfeld).ToHaveValueAsync(vorschlag);
        await maske.ErzeugeVorschlagAsync();
        Assert.That(await maske.Passwortfeld.InputValueAsync(), Is.Not.EqualTo(vorschlag));
    }
}
