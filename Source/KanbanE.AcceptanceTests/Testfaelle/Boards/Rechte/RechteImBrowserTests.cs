using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards.Rechte;

// Browser-E2E nur für Browser-Eigenes: Bedienung, Tastatur, Fokus, Fremdtext, Darstellung und Fehlerpfade der Rechte-Seite
// und der Boardsicht. Die Fachregeln prüfen RechteApiTests und die Integrationstests gegen die Interaktoren.
[TestFixture]
[Category("Akzeptanz")]
public sealed class RechteImBrowserTests
{
    private const string Fremdtext = "<img src=x onerror=\"window.__x=1\">";
    private const string KeinRecht = "Du darfst die Rechte dieses Boards nicht mehr ändern.";
    private const string ZugriffVerloren = "Du hast keinen Zugriff mehr auf dieses Board.";

    [TestCase(false, 1120)]
    [TestCase(true, 360)]
    public async Task Wenn_mi_ueber_die_Kopfzeile_sucht_gibt_wechselt_und_entzieht_dann_zeigt_die_Seite_jeden_Schritt(bool dunkel, int breite)
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await vergabe.GegebenHatAsync("ab", "administrator");
        await vergabe.GegebenHatAsync("tk", "bearbeiten");
        await vergabe.GegebenBenutzerAsync("xs", Fremdtext);
        await vergabe.GegebenBenutzerAsync("lang", new string('W', 200));
        await vergabe.GegebenHatAsync("xs", "eingeladen");
        await vergabe.GegebenHatAsync("lang", "eingeladen");
        await using var browser = await vergabe.MeldeImBrowserAnAsync("mi", dunkel, breite);
        var rechte = browser.Rechte;
        await rechte.ZaehleSchreibanfragenAsync();

        await rechte.OeffneAdresseAsync("#/board/entwicklung");
        await rechte.ZeigeKopfzieleAsync();
        await Expect(rechte.Kopfeintrag).ToBeVisibleAsync();
        await rechte.Kopfeintrag.ClickAsync();
        await Expect(rechte.Bereich).ToBeVisibleAsync();
        Assert.That(rechte.Adresse, Does.EndWith("#/board/entwicklung/rechte"));
        await Expect(rechte.Titel).ToHaveTextAsync("Rechte auf Entwicklung");
        await Expect(rechte.Namen).ToHaveTextAsync(new[] { "Anna Berg", "Mira Imhof", Fremdtext, "Tom Kraus", new string('W', 200) });
        await Expect(rechte.Zeile("mi").Locator(".chip")).ToHaveTextAsync("du");

        await rechte.Suchfeld.FillAsync("j");
        await Expect(rechte.Treffer).ToHaveCountAsync(2);
        await Expect(rechte.Treffer.Nth(0)).ToContainTextAsync("Jonas Bauer");
        await Expect(rechte.Treffer.Nth(1)).ToContainTextAsync("Julia Kern");
        await rechte.DrueckeAsync("ArrowDown");
        await rechte.DrueckeAsync("Enter");
        await Expect(rechte.Auswahl).ToContainTextAsync("Jonas Bauer");
        await Expect(rechte.Stufe).ToHaveValueAsync("eingeladen");
        await rechte.RechtGeben.DblClickAsync();
        await Expect(rechte.Zeile("jb")).ToBeVisibleAsync();
        await Expect(rechte.Stufenoption("jb", "eingeladen")).ToBeCheckedAsync();
        await Expect(rechte.Suchfeld).ToHaveValueAsync("");
        Assert.That(rechte.Schreibanfragen, Is.EqualTo(1), "Doppelklick auf „Recht geben“ sendet einmal");

        await rechte.Stufenoption("tk", "bearbeiten").FocusAsync();
        var lesungVorher = await rechte.LesungAsync();
        await rechte.DrueckeAsync("ArrowLeft");
        await Expect(rechte.Stufenoption("tk", "eingeladen")).ToBeCheckedAsync();
        Assert.That(await vergabe.WarteAufStufeAsync("tk", "eingeladen"), Is.EqualTo("eingeladen"), "die Pfeiltaste wirkt ohne Speichern");
        await Expect(rechte.Liste).Not.ToHaveAttributeAsync("data-lesung", lesungVorher!);
        Assert.That(await rechte.WarteAufFokusAsync("tk|eingeladen"), Is.EqualTo("tk|eingeladen"), "der Fokus bleibt nach dem Nachlesen auf der Zeile");
        await rechte.Stufenoption("ab", "bearbeiten").ClickAsync();
        Assert.That(await vergabe.WarteAufStufeAsync("ab", "bearbeiten"), Is.EqualTo("bearbeiten"), "Mausklick wirkt sofort");
        await Expect(rechte.Entziehen("mi")).ToHaveCountAsync(0, new() { Timeout = 10000 });
        await rechte.Stufenoption("ab", "administrator").ClickAsync();
        Assert.That(await vergabe.WarteAufStufeAsync("ab", "administrator"), Is.EqualTo("administrator"));
        await Expect(rechte.Entziehen("mi")).ToBeVisibleAsync();

        await rechte.Entziehen("jb").ClickAsync();
        await Expect(rechte.Zeile("jb")).ToHaveCountAsync(0);
        await Expect(rechte.Dialog).ToBeHiddenAsync();

        Assert.That(await rechte.MarkeGesetztAsync(), Is.False);
        Assert.That(await rechte.ElementeAusServertextAsync(), Is.Zero);
        Assert.That(await rechte.VorkommenImDokumentAsync(Rechtevergabe.MarkeAnmeldename), Is.Zero);
        Assert.That(await rechte.ScrolltWaagerechtAsync(), Is.False);

        var vorDemDialog = rechte.Schreibanfragen;
        await rechte.Entziehen("mi").ClickAsync();
        await Expect(rechte.Dialog).ToBeVisibleAsync();
        await Expect(rechte.Dialog).ToContainTextAsync("Du verlierst den Zugriff auf dieses Board.");
        await Expect(rechte.DialogAbbrechen).ToBeFocusedAsync();
        await rechte.DialogAbbrechen.ClickAsync();
        await Expect(rechte.Entziehen("mi")).ToBeFocusedAsync();
        Assert.That(rechte.Schreibanfragen, Is.EqualTo(vorDemDialog), "Abbrechen sendet nichts");
        await rechte.Entziehen("mi").ClickAsync();
        await rechte.DialogEntziehen.DblClickAsync();
        await Expect(rechte.Hinweistext).ToHaveTextAsync(ZugriffVerloren);
        Assert.That(rechte.Adresse, Does.EndWith("#/"));
        Assert.That(rechte.Schreibanfragen, Is.EqualTo(vorDemDialog + 1), "Bestätigen sendet genau ein DELETE");
        Rechtevergabe.DannAbgewiesen(await vergabe.WennDasBoardLiestAsync("mi"), 404, "board.nicht-gefunden");
    }

    [TestCase("tk")]
    [TestCase("jb")]
    public async Task Wenn_jemand_ohne_Administratorrecht_die_Seite_aufruft_dann_fehlt_der_Eintrag_und_die_Adresse_zeigt_keine_Liste(string wer)
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await vergabe.GegebenHatAsync("tk", "bearbeiten");
        await vergabe.GegebenHatAsync("jb", "eingeladen");
        await using var browser = await vergabe.MeldeImBrowserAnAsync(wer);
        var rechte = browser.Rechte;
        await rechte.ZaehleSchreibanfragenAsync();

        await rechte.OeffneAdresseAsync("#/board/entwicklung");
        await Expect(rechte.Boardtitel).ToHaveTextAsync("Entwicklung");
        await Expect(rechte.Kopfeintrag).ToBeHiddenAsync();
        await rechte.OeffneAdresseAsync("#/board/entwicklung/rechte");

        await Expect(rechte.Sperretext).ToHaveTextAsync(KeinRecht);
        await Expect(rechte.Bereich).ToBeHiddenAsync();
        await Expect(rechte.Zeilen).ToHaveCountAsync(0);
        Assert.That(rechte.Schreibanfragen, Is.Zero);
    }

    [Test]
    public async Task Wenn_mi_die_einzige_Administratorin_ist_dann_ist_ihre_Zeile_gesperrt_und_traegt_den_Hinweis()
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await vergabe.GegebenHatAsync("tk", "bearbeiten");
        await using var browser = await vergabe.MeldeImBrowserAnAsync("mi");
        var rechte = browser.Rechte;

        await rechte.OeffneAdresseAsync("#/board/entwicklung/rechte");

        await Expect(rechte.Zeile("mi")).ToContainTextAsync("Letzter Administrator, du kannst dir das Recht nicht nehmen oder deine Stufe senken.");
        await Expect(rechte.Stufenoption("mi", "bearbeiten")).ToBeDisabledAsync();
        await Expect(rechte.Stufenoption("mi", "eingeladen")).ToBeDisabledAsync();
        await Expect(rechte.Entziehen("mi")).ToHaveCountAsync(0);
        await Expect(rechte.Entziehen("tk")).ToBeEnabledAsync();
        Rechtevergabe.DannAbgewiesen(await vergabe.WennEntziehtAsync("mi", "mi"), 409, "recht.letzter-administrator", "Server ist der Schutz");
    }

    [TestCase(409, """{"fehler":"recht.letzter-administrator"}""", "Das Board braucht mindestens einen Administrator. Gib zuerst einer weiteren Person die Stufe Administrator.")]
    [TestCase(409, """{"fehler":"recht.superadmin"}""", "Der Superadmin hat auf allen Boards Zugriff. Du kannst ihm kein eigenes Boardrecht geben oder entziehen.")]
    [TestCase(404, """{"fehler":"benutzer.unbekannt"}""", "Dieser Benutzer ist nicht mehr verfügbar. Wähle einen anderen Treffer.")]
    [TestCase(400, """{"fehler":"stufe.ungueltig"}""", "Diese Stufe ist ungültig. Wähle eingeladen, bearbeiten oder Administrator.")]
    [TestCase(400, """{"fehler":"anfrage.ungueltig"}""", "Die Aktion konnte nicht ausgeführt werden. Lade die Seite neu und versuche es erneut.")]
    [TestCase(418, """{"fehler":"etwas.unbekanntes"}""", "Die Aktion konnte nicht ausgeführt werden. Lade die Seite neu und versuche es erneut.")]
    [TestCase(403, """{"fehler":"anmeldung.sitzung-erforderlich"}""", "Melde dich im Browser an, um Boardrechte zu verwalten.")]
    [TestCase(500, "{}", "Die Vergabe konnte nicht bestätigt werden. Deine Auswahl bleibt erhalten.")]
    [TestCase(0, "", "Die Vergabe konnte nicht bestätigt werden. Deine Auswahl bleibt erhalten.")]
    public async Task Wenn_die_Vergabe_mit_einem_Fehlercode_endet_dann_steht_er_in_Worten_an_der_Vergabe_und_die_Auswahl_bleibt(
        int status, string koerper, string text)
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await using var browser = await vergabe.MeldeImBrowserAnAsync("mi");
        var rechte = browser.Rechte;
        await rechte.OeffneAdresseAsync("#/board/entwicklung/rechte");
        await Expect(rechte.Bereich).ToBeVisibleAsync();
        await rechte.FaelscheAsync("PUT", status, koerper, 300, netzabbruch: status == 0);

        await rechte.Suchfeld.FillAsync("jonas");
        await rechte.Treffer.First.ClickAsync();
        await rechte.RechtGeben.ClickAsync();

        await Expect(rechte.Vergabefehler).ToContainTextAsync(text);
        await Expect(rechte.Auswahl).ToContainTextAsync("Jonas Bauer");
        await Expect(rechte.Vergabefehler).Not.ToContainTextAsync("{");
    }

    [TestCase(403, """{"fehler":"recht.fehlt"}""", KeinRecht)]
    [TestCase(404, """{"fehler":"board.nicht-gefunden"}""", ZugriffVerloren)]
    public async Task Wenn_ein_Stufenwechsel_das_Recht_oder_das_Board_verliert_dann_verschwindet_die_Liste(int status, string koerper, string text)
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await vergabe.GegebenHatAsync("tk", "bearbeiten");
        await using var browser = await vergabe.MeldeImBrowserAnAsync("mi");
        var rechte = browser.Rechte;
        await rechte.OeffneAdresseAsync("#/board/entwicklung/rechte");
        await Expect(rechte.Zeile("tk")).ToBeVisibleAsync();
        await rechte.FaelscheAsync("PUT", status, koerper);

        await rechte.Stufenoption("tk", "eingeladen").ClickAsync();

        await Expect(rechte.Sperretext).ToHaveTextAsync(text);
        await Expect(rechte.Zeilen).ToHaveCountAsync(0);
    }

    [Test]
    public async Task Wenn_die_Liste_spaet_kommt_und_zwei_Suchen_sich_ueberholen_dann_steht_laedt_und_die_spaetere_Suche_gewinnt()
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await using var browser = await vergabe.MeldeImBrowserAnAsync("mi");
        var rechte = browser.Rechte;
        await rechte.VerzoegereAsync("/api/boards/entwicklung/rechte$", 2000);
        await rechte.VerzoegereAsync("/api/benutzer-suche\\?q=j$", 1500);

        await rechte.OeffneAdresseAsync("#/board/entwicklung/rechte");
        await Expect(rechte.Laedt).ToBeVisibleAsync();
        await Expect(rechte.Zeilen).ToHaveCountAsync(0);
        await Expect(rechte.Bereich).ToBeVisibleAsync(new() { Timeout = 10000 });
        await rechte.Suchfeld.PressSequentiallyAsync("ju");

        await Expect(rechte.Treffer).ToHaveCountAsync(1);
        await Expect(rechte.Treffer.First).ToContainTextAsync("Julia Kern");
        await Task.Delay(1700);
        await Expect(rechte.Treffer).ToHaveCountAsync(1);

        await browser.NeuLadenAsync();
        await Expect(rechte.Bereich).ToBeVisibleAsync(new() { Timeout = 10000 });
        Assert.That(rechte.Adresse, Does.EndWith("#/board/entwicklung/rechte"), "Neuladen führt zur selben Seite");
    }

    [Test]
    public async Task Wenn_tk_und_ab_das_Recht_verlieren_dann_zeigen_Boardsicht_und_Rechte_Seite_sofort_Zugriff_verloren()
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await vergabe.GegebenHatAsync("tk", "bearbeiten");
        await vergabe.GegebenHatAsync("ab", "administrator");
        await using var browserTk = await vergabe.MeldeImBrowserAnAsync("tk");
        await using var browserAb = await vergabe.MeldeImBrowserAnAsync("ab");
        var tk = browserTk.Rechte;
        var ab = browserAb.Rechte;
        await tk.OeffneAdresseAsync("#/board/entwicklung");
        await Expect(tk.Bahnen.First).ToBeVisibleAsync();
        await ab.OeffneAdresseAsync("#/board/entwicklung/rechte");
        await Expect(ab.Zeile("tk")).ToBeVisibleAsync();
        await vergabe.WarteAufOffeneStroemeAsync(2);

        Assert.That((await vergabe.WennEntziehtAsync("mi", "tk")).Status, Is.EqualTo(204));
        await Expect(tk.Hinweistext).ToHaveTextAsync(ZugriffVerloren);
        await Expect(tk.Bahnen).ToHaveCountAsync(0);
        await Expect(tk.Boardtitel).ToHaveTextAsync("");
        await Expect(tk.ZurBoardauswahl).ToBeVisibleAsync();
        await Expect(ab.Zeile("tk")).ToHaveCountAsync(0);
        await Expect(ab.Aktualisiert).ToHaveTextAsync("Die Liste wurde aktualisiert.");

        Assert.That((await vergabe.WennEntziehtAsync("mi", "ab")).Status, Is.EqualTo(204));
        await Expect(ab.Sperretext).ToHaveTextAsync(ZugriffVerloren);
        await Expect(ab.Zeilen).ToHaveCountAsync(0);

        await browserTk.NeuLadenAsync();
        await Expect(tk.Hinweistitel).ToHaveTextAsync("Board nicht gefunden");
    }

    // Angriffsmatrix I0087 Zeile A9 in der Oberfläche: greift die Pflicht bei offener Rechte-Seite, führt der zentrale Haken
    // auf die Pflichtseite, und die Rechte-Seite gibt ihren Strom frei (ein Rest der Seite bliebe unter der Pflicht sichtbar).
    [Test]
    public async Task Wenn_die_Pflicht_bei_offener_Rechte_Seite_greift_dann_zeigt_die_Oberflaeche_nur_die_Pflichtseite_und_schliesst_den_Strom()
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await using var browser = await vergabe.MeldeImBrowserAnAsync("mi");
        var rechte = browser.Rechte;
        await rechte.MerkeDieStroemeAsync();
        await rechte.OeffneAdresseAsync("#/board/entwicklung/rechte");
        await Expect(rechte.Zeile("mi")).ToBeVisibleAsync();
        Assert.That(await rechte.OffeneStroemeAsync(), Is.EqualTo(1), "Positivkontrolle: die Seite hat einen Strom offen");

        await Testumgebung.Passwortpflichtsetzer.SetzeBeiBestehenderSitzungAsync(vergabe.Verbindung, "mira");
        await rechte.Suchfeld.FillAsync("ja");

        await browser.PruefePflichtseiteAsync("mira");
        await Expect(rechte.Bereich).ToBeHiddenAsync();
        Assert.That(await rechte.OffeneStroemeAsync(), Is.Zero, "die Rechte-Seite hat ihren Strom geschlossen");
        Assert.That(await rechte.Kontoname.TextContentAsync(), Is.Empty, "der Kopf nennt unter der Pflicht kein Konto der Rechte-Seite");
    }

    [Test]
    public async Task Wenn_Erneut_versuchen_nach_einem_Ladefehler_zehnmal_gedrueckt_wird_dann_bleibt_genau_ein_Strom_offen()
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await using var browser = await vergabe.MeldeImBrowserAnAsync("mi");
        var rechte = browser.Rechte;
        await rechte.MerkeDieStroemeAsync();
        var faellt = true;
        await rechte.FaelscheSolangeAsync("GET", () => faellt, 500, "{}");

        await rechte.OeffneAdresseAsync("#/board/entwicklung/rechte");
        await Expect(rechte.Ladefehler).ToBeVisibleAsync();
        for (var versuch = 0; versuch < 10; versuch++)
        {
            await rechte.WarteAufListenlesungNachAsync(() => rechte.LadefehlerErneut.ClickAsync());
            await Expect(rechte.Ladefehler).ToBeVisibleAsync();
        }

        Assert.That(await rechte.OffeneStroemeAsync(), Is.EqualTo(1), "genau ein Strom der Seite ist offen");
        Assert.That(vergabe.Instanz.Konsolenprotokoll().Count(zeile => zeile.Ereignis == "strom.abgewiesen"), Is.Zero, "kein 503 wegen zu vieler Ströme");

        faellt = false;
        await rechte.LadefehlerErneut.ClickAsync();
        await Expect(rechte.Zeile("mi")).ToBeVisibleAsync();
        Assert.That(await rechte.OffeneStroemeAsync(), Is.EqualTo(1), "Positivkontrolle: nach dem gelungenen Laden bleibt es bei einem Strom");
    }

    [Test]
    public async Task Wenn_die_Liste_nicht_ladbar_ist_dann_zeigt_die_Seite_den_Ladefehler_und_Erneut_versuchen_fuehrt_zur_Liste()
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await vergabe.GegebenHatAsync("tk", "bearbeiten");
        await using var browser = await vergabe.MeldeImBrowserAnAsync("mi");
        var rechte = browser.Rechte;
        var faellt = true;
        await rechte.FaelscheSolangeAsync("GET", () => faellt, 500, "{}");

        await rechte.OeffneAdresseAsync("#/board/entwicklung/rechte");

        await Expect(rechte.Ladefehler).ToBeVisibleAsync();
        await Expect(rechte.Zeilen).ToHaveCountAsync(0);
        await Expect(rechte.LadefehlerErneut).ToBeFocusedAsync();
        faellt = false;
        await rechte.LadefehlerErneut.ClickAsync();
        await Expect(rechte.Zeile("tk")).ToBeVisibleAsync();
        await Expect(rechte.Ladefehler).ToBeHiddenAsync();
    }

    [TestCase(500, "{}", "Die Änderung konnte nicht bestätigt werden. Die zuletzt bestätigte Stufe bleibt sichtbar.", true)]
    [TestCase(0, "", "Die Änderung konnte nicht bestätigt werden. Die zuletzt bestätigte Stufe bleibt sichtbar.", true)]
    [TestCase(409, """{"fehler":"recht.letzter-administrator"}""", "Das Board braucht mindestens einen Administrator. Gib zuerst einer weiteren Person die Stufe Administrator.", true)]
    [TestCase(404, """{"fehler":"benutzer.unbekannt"}""", "Dieser Benutzer ist nicht mehr verfügbar. Wähle einen anderen Treffer.", false)]
    [TestCase(418, """{"fehler":"etwas.unbekanntes"}""", "Die Aktion konnte nicht ausgeführt werden. Lade die Seite neu und versuche es erneut.", false)]
    public async Task Wenn_der_Entzug_mit_einem_Fehler_endet_dann_steht_er_in_Worten_an_der_Zeile_und_die_Zeile_bleibt(
        int status, string koerper, string text, bool mitErneut)
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await vergabe.GegebenHatAsync("tk", "bearbeiten");
        await using var browser = await vergabe.MeldeImBrowserAnAsync("mi");
        var rechte = browser.Rechte;
        await rechte.OeffneAdresseAsync("#/board/entwicklung/rechte");
        await Expect(rechte.Zeile("tk")).ToBeVisibleAsync();
        await rechte.FaelscheAsync("DELETE", status, koerper, netzabbruch: status == 0);

        await rechte.Entziehen("tk").ClickAsync();

        await Expect(rechte.Zeilenfehler("tk")).ToContainTextAsync(text);
        await Expect(rechte.Zeilenfehler("tk").GetByRole(AriaRole.Button, new() { Name = "Erneut versuchen" }))
            .ToHaveCountAsync(mitErneut ? 1 : 0);
        await Expect(rechte.Zeile("tk")).ToBeVisibleAsync();
        Assert.That((await vergabe.WennLiestAsync("mi")).Inhalt, Does.Contain("\"tk\""), "der Server hat nichts entzogen");
    }

    [Test]
    public async Task Wenn_ein_zweiter_Administrator_gleichzeitig_geht_dann_bleibt_beim_409_der_Hinweis_mit_Erneut_versuchen_ueber_das_Nachladen_hinweg()
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await vergabe.GegebenHatAsync("ab", "administrator");
        await using var browser = await vergabe.MeldeImBrowserAnAsync("mi");
        var rechte = browser.Rechte;
        var stehtStill = true;
        await rechte.FriereDieListeEinAsync(() => stehtStill);
        await rechte.OeffneAdresseAsync("#/board/entwicklung/rechte");
        await Expect(rechte.Stufenoption("mi", "bearbeiten")).ToBeEnabledAsync();
        Assert.That((await vergabe.WennGibtAsync("ab", "ab", "bearbeiten")).Status, Is.EqualTo(200), "ab geht gleichzeitig");
        var lesung = await rechte.LesungAsync();

        await rechte.Stufenoption("mi", "bearbeiten").ClickAsync();

        await Expect(rechte.Zeilenfehler("mi")).ToContainTextAsync("Das Board braucht mindestens einen Administrator.");
        await Expect(rechte.Liste).Not.ToHaveAttributeAsync("data-lesung", lesung!);
        await Expect(rechte.Zeilenfehler("mi")).ToContainTextAsync("Das Board braucht mindestens einen Administrator.");
        var erneut = rechte.Zeilenfehler("mi").GetByRole(AriaRole.Button, new() { Name = "Erneut versuchen" });
        await Expect(erneut).ToBeVisibleAsync();
        stehtStill = false;
        await erneut.ClickAsync();
        await Expect(rechte.Stufenoption("mi", "bearbeiten")).ToBeDisabledAsync();
        await Expect(rechte.Zeile("mi")).ToContainTextAsync("Letzter Administrator, du kannst dir das Recht nicht nehmen oder deine Stufe senken.");
        Assert.That(RechteApi.Rechte(await vergabe.WennLiestAsync("mi")).Single(recht => recht["kuerzel"] == "mi")["stufe"], Is.EqualTo("administrator"),
            "der Knopf liest nur nach und ändert nichts");
    }

    [Test]
    public async Task Wenn_die_Rechte_Seite_offen_ist_dann_zeigt_die_Kopfzeile_das_Kuerzel_und_nirgends_den_Anmeldenamen()
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await vergabe.GegebenBenutzerAsync("zq", "Zoe Quast");
        await vergabe.GegebenHatAsync("zq", "administrator");
        await using var browser = await vergabe.MeldeImBrowserAnAsync("zq");
        var rechte = browser.Rechte;

        await rechte.OeffneAdresseAsync("#/board/entwicklung/rechte");

        await Expect(rechte.Bereich).ToBeVisibleAsync();
        await Expect(rechte.Kontoname).ToHaveTextAsync("zq");
        await Expect(rechte.Kontoknopf).ToHaveAttributeAsync("aria-label", "Konto von zq");
        Assert.That(await rechte.VorkommenInKopfUndSeiteAsync("anmeldung-zq"), Is.Zero, "der Anmeldename steht weder in der Kopfzeile noch auf der Seite");
        Assert.That(await rechte.VorkommenImDokumentAsync("anmeldung-zq"), Is.Zero, "der Anmeldename steht nirgends im DOM, auch nicht als value des verborgenen Anmeldefelds");
        Assert.That(await rechte.VorkommenImDokumentAsync(Rechtevergabe.Passwort), Is.Zero, "das Passwort steht nirgends im DOM");
        await rechte.OeffneAdresseAsync("#/board/entwicklung");
        await Expect(rechte.Boardtitel).ToHaveTextAsync("Entwicklung");
        await Expect(rechte.Kontoname).ToHaveTextAsync("anmeldung-zq");
    }

    [TestCase("zugriff-verloren-boardsicht")]
    [TestCase("zugriff-verloren-rechte-seite")]
    [TestCase("board-nicht-gefunden-rechte-seite")]
    public async Task Wenn_der_Hinweis_Zur_Boardauswahl_anbietet_dann_oeffnet_er_die_Boardauswahl_und_fokussiert_die_Suche(string zustand)
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await vergabe.GegebenHatAsync("tk", "administrator");
        await using var browser = await vergabe.MeldeImBrowserAnAsync("tk");
        var rechte = browser.Rechte;
        ILocator knopf;
        if (zustand == "zugriff-verloren-boardsicht")
        {
            await rechte.OeffneAdresseAsync("#/board/entwicklung");
            await Expect(rechte.Bahnen.First).ToBeVisibleAsync();
            await vergabe.WarteAufOffeneStroemeAsync(1);
            Assert.That((await vergabe.WennEntziehtAsync("mi", "tk")).Status, Is.EqualTo(204));
            await Expect(rechte.Hinweistext).ToHaveTextAsync(ZugriffVerloren);
            knopf = rechte.ZurBoardauswahl;
        }
        else if (zustand == "zugriff-verloren-rechte-seite")
        {
            await rechte.OeffneAdresseAsync("#/board/entwicklung/rechte");
            await Expect(rechte.Bereich).ToBeVisibleAsync();
            await vergabe.WarteAufOffeneStroemeAsync(1);
            Assert.That((await vergabe.WennEntziehtAsync("mi", "tk")).Status, Is.EqualTo(204));
            await Expect(rechte.Sperretext).ToHaveTextAsync(ZugriffVerloren);
            knopf = rechte.SperreZurBoardauswahl;
        }
        else
        {
            await rechte.OeffneAdresseAsync("#/board/gibt-es-nicht/rechte");
            await Expect(rechte.Sperretitel).ToHaveTextAsync("Board nicht gefunden");
            knopf = rechte.SperreZurBoardauswahl;
        }

        await Expect(knopf).ToBeVisibleAsync();
        await knopf.ClickAsync();

        await Expect(rechte.Boardauswahl).ToBeVisibleAsync();
        await Expect(rechte.Boardsuche).ToBeFocusedAsync();
        await Task.Delay(300);
        await Expect(rechte.Boardauswahl).ToBeVisibleAsync();
    }

    [Test]
    public async Task Wenn_die_Sitzung_endet_dann_fuehrt_die_Rechte_Seite_zur_Anmeldung_statt_Zugriff_verloren_zu_melden()
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await using var browser = await vergabe.MeldeImBrowserAnAsync("mi");
        var rechte = browser.Rechte;
        await rechte.BeendeDenErstenStromAsync();
        await rechte.OeffneAdresseAsync("#/board/entwicklung/rechte");
        await Expect(rechte.Bereich).ToBeVisibleAsync();

        await rechte.BeendeDieSitzungAsync();

        await Expect(rechte.Sitzungsmeldung).ToHaveTextAsync("Deine Sitzung ist abgelaufen.", new() { Timeout = 15000 });
        await Expect(rechte.Sperretext).Not.ToHaveTextAsync(ZugriffVerloren);
    }

    [Test]
    public async Task Wenn_ein_Fremder_das_Recht_entzieht_dann_faellt_der_Fokus_nicht_auf_den_Body()
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await vergabe.GegebenHatAsync("ab", "bearbeiten");
        await vergabe.GegebenHatAsync("tk", "bearbeiten");
        await using var browser = await vergabe.MeldeImBrowserAnAsync("mi");
        var rechte = browser.Rechte;
        await rechte.OeffneAdresseAsync("#/board/entwicklung/rechte");
        await Expect(rechte.Zeile("tk")).ToBeVisibleAsync();
        await vergabe.WarteAufOffeneStroemeAsync(1);
        await rechte.Stufenoption("tk", "bearbeiten").FocusAsync();
        var lesung = await rechte.LesungAsync();

        Assert.That((await vergabe.WennEntziehtAsync("mi", "tk")).Status, Is.EqualTo(204), "ein anderer Weg entzieht tk");

        await Expect(rechte.Zeile("tk")).ToHaveCountAsync(0);
        await Expect(rechte.Liste).Not.ToHaveAttributeAsync("data-lesung", lesung!);
        Assert.That(await rechte.FokusAufBodyAsync(), Is.False, "der Fokus bleibt in der Seite");
    }

    [Test]
    public async Task Wenn_die_Vergabe_nicht_bestaetigt_wurde_und_Erneut_versuchen_gedrueckt_wird_dann_faellt_der_Fokus_nicht_auf_den_Body()
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await using var browser = await vergabe.MeldeImBrowserAnAsync("mi");
        var rechte = browser.Rechte;
        await rechte.OeffneAdresseAsync("#/board/entwicklung/rechte");
        await Expect(rechte.Bereich).ToBeVisibleAsync();
        await rechte.FaelscheAsync("PUT", 500, "{}");
        await rechte.Suchfeld.FillAsync("jonas");
        await rechte.Treffer.First.ClickAsync();
        await rechte.RechtGeben.ClickAsync();
        await Expect(rechte.VergabeErneut).ToBeVisibleAsync();

        await rechte.VergabeErneut.ClickAsync();

        await Expect(rechte.VergabeErneut).ToBeHiddenAsync();
        await Expect(rechte.Auswahl).ToContainTextAsync("Jonas Bauer");
        await Expect(rechte.RechtGeben).ToBeFocusedAsync();
    }
}
