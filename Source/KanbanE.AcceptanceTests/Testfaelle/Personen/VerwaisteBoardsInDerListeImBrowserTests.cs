using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Treiber;
using static Microsoft.Playwright.Assertions;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

// R00095 Kriterium 3 (Browser nur für Darstellung als Text und Neuladen), Angriffsmatrix-I0233 O11, O12, O13, Artboard D0015 `#benutzer-stillgelegte`:
// die Zeile der gelöschten Person trägt je Board ohne Administrator den Satz „Board „<Titel>“ verwaltest du, bis ein Admin benannt ist.“ — der Titel als Text.
[TestFixture]
[Category("Akzeptanz")]
public class VerwaisteBoardsInDerListeImBrowserTests
{
    private const string Satzende = "“ verwaltest du, bis ein Admin benannt ist.";
    private const string ArchivjahrImTesttitel = "2019";
    private static string Satz(string titel) => $"Board „{titel}{Satzende}";

    // Kriterium 3: nach dem Neuladen steht der Satz je Board in der Zeile von `al`, in Titelreihenfolge, unter „Alle“, „Stillgelegte“ und in der Suche; „Entwicklung“ nicht.
    [Test]
    public async Task Wenn_der_superadmin_die_seite_neu_laedt_dann_traegt_die_zeile_von_al_je_verwaistem_board_den_satz_unter_alle_stillgelegte_und_in_der_suche()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenMitVerwaistenBoardsAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var maske = browser.Personen;
        await maske.OeffneUeberKontomenueAsync();
        await maske.LadeNeuAsync();

        await Expect(maske.Zeilen).ToHaveCountAsync(6);
        await Expect(maske.BoardfolgenDerZeile("al")).ToHaveTextAsync([Satz(Personenverzeichnis.Altsystem), Satz(Personenverzeichnis.Archiv)]);
        await Expect(maske.Boardfolgen).ToHaveCountAsync(2, new() { Timeout = 5000 });
        Assert.That(await maske.SichtbarerSeitentextAsync(), Does.Not.Contain("Entwicklung"));

        await maske.Filter("Stillgelegte").ClickAsync();
        await Expect(maske.KuerzelDerZeilen).ToHaveTextAsync(["al"]);
        await Expect(maske.BoardfolgenDerZeile("al")).ToHaveTextAsync([Satz(Personenverzeichnis.Altsystem), Satz(Personenverzeichnis.Archiv)]);

        await maske.Filter("Alle").ClickAsync();
        await maske.SucheAsync("lind");
        await Expect(maske.KuerzelDerZeilen).ToHaveTextAsync(["al"]);
        await Expect(maske.BoardfolgenDerZeile("al")).ToHaveTextAsync([Satz(Personenverzeichnis.Altsystem), Satz(Personenverzeichnis.Archiv)]);
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    // Kriterium 3, O11 Positivkontrolle: der Titel mit Markup steht wörtlich, nicht fett; kein Element `b`, kein Skript.
    [Test]
    public async Task Wenn_ein_boardtitel_markup_traegt_dann_steht_er_in_der_zeile_woertlich_und_nicht_fett()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenMitVerwaistenBoardsAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var maske = browser.Personen;

        await maske.OeffneUeberKontomenueAsync();

        await Expect(maske.BoardfolgenDerZeile("al").Nth(1)).ToHaveTextAsync(Satz("Archiv <b>2019</b>"));
        await Expect(maske.BoardfolgenDerZeile("al").Nth(1).Locator("bdi")).ToHaveTextAsync("Archiv <b>2019</b>");
        Assert.That(await maske.ElementeAusServertextAsync(), Is.Zero, "kein b, img, script, svg aus dem Titel");
    }

    // O13 und Kriterium 2: ein Administrator, dann Neuladen — der Satz verschwindet.
    [Test]
    public async Task Wenn_jb_zum_administrator_von_altsystem_wird_dann_steht_nach_dem_neuladen_nur_noch_der_satz_zum_archiv()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenMitVerwaistenBoardsAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var maske = browser.Personen;
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.BoardfolgenDerZeile("al")).ToHaveCountAsync(2);

        await verzeichnis.GegebenJbAlsAdministratorAsync(Personenverzeichnis.Altsystem);
        await maske.LadeNeuAsync();

        await Expect(maske.Zeilen).ToHaveCountAsync(6);
        await Expect(maske.BoardfolgenDerZeile("al")).ToHaveTextAsync([Satz(Personenverzeichnis.Archiv)]);
    }

    // „Ohne verwaiste Boards kein Hinweis und kein Platzhalter“ (Artboard): weder Satz noch leere Hülle noch Hinweistext.
    [Test]
    public async Task Wenn_kein_board_mehr_verwaist_ist_dann_gibt_es_in_der_zeile_von_al_weder_satz_noch_huelle()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenMitVerwaistenBoardsAsync();
        await verzeichnis.GegebenJbAlsAdministratorAsync(Personenverzeichnis.Altsystem);
        await verzeichnis.GegebenJbAlsAdministratorAsync(Personenverzeichnis.Archiv);
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var maske = browser.Personen;

        await maske.OeffneUeberKontomenueAsync();

        await Expect(maske.Zeilen).ToHaveCountAsync(6);
        await Expect(maske.Boardfolgen).ToHaveCountAsync(0);
        await Expect(maske.ZeileMitKuerzel("al")).Not.ToContainTextAsync("Board");
    }

    // O1/O12 im Browser: `mi` sieht weder Satz noch Titel noch eine leere Hülle — nicht sichtbar, nicht versteckt, nicht im Speicher.
    [TestCase(1120)]
    [TestCase(360)]
    public async Task Wenn_mi_die_seite_oeffnet_dann_gibt_es_weder_satz_noch_titel_noch_huelle_im_dokument(int breite)
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenMitVerwaistenBoardsAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(false, false, breite);
        var maske = browser.Personen;

        await maske.OeffneUeberKontomenueAsync();

        await Expect(maske.Zeilen).ToHaveCountAsync(6);
        await Expect(maske.Boardfolgen).ToHaveCountAsync(0);
        await KeineVerwaistenBoarddatenZurueckAsync(maske, verzeichnis);
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    // O12: derselbe Browser, erst der Superadmin, dann mi — vom Superadmin bleiben keine Boards im Dokument, im Speicher oder in der Adresse zurück.
    [Test]
    public async Task Wenn_im_selben_browser_erst_der_superadmin_und_dann_mi_die_seite_oeffnet_dann_bleibt_kein_board_zurueck()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenMitVerwaistenBoardsAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var maske = browser.Personen;
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.BoardfolgenDerZeile("al")).ToHaveCountAsync(2);
        Assert.That(await maske.BehaltenesAsync(), Does.Contain(ArchivjahrImTesttitel));

        await browser.MeldeAbAsync();
        await browser.MeldeAnAsync(Personenverzeichnis.Mi, Personenverzeichnis.PasswortVonMi);
        await maske.OeffneUeberKontomenueAsync();

        await Expect(maske.Zeilen).ToHaveCountAsync(6);
        await Expect(maske.Boardfolgen).ToHaveCountAsync(0);
        await KeineVerwaistenBoarddatenZurueckAsync(maske, verzeichnis);
    }

    // O12: läuft die Sitzung beim Nachladen ab (401), verwirft die Seite die Zeilen samt Sätzen.
    [Test]
    public async Task Wenn_die_sitzung_beim_nachladen_ablaeuft_dann_bleibt_kein_satz_im_dokument()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenMitVerwaistenBoardsAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var maske = browser.Personen;
        await maske.OeffneUeberKontomenueAsync();
        await Expect(maske.BoardfolgenDerZeile("al")).ToHaveCountAsync(2);
        Assert.That(await maske.BehaltenesAsync(), Does.Contain(ArchivjahrImTesttitel));
        await maske.Seite.Page.RouteAsync(new System.Text.RegularExpressions.Regex("/api/personen\\?"), route =>
            route.FulfillAsync(new Microsoft.Playwright.RouteFulfillOptions { Status = 401, ContentType = "application/json", Body = """{"fehler":"anmeldung.erforderlich"}""" }));

        await maske.Filter("Stillgelegte").ClickAsync();

        await Expect(maske.Anmeldeseite).ToBeVisibleAsync();
        await KeineVerwaistenBoarddatenZurueckAsync(maske, verzeichnis);
    }

    private static async Task KeineVerwaistenBoarddatenZurueckAsync(Personenmaske maske, Personenverzeichnis verzeichnis)
    {
        // „Archiv“ selbst steht seit #85 im statischen HTML, ohne einen Boardtitel zu verraten.
        string[] boardmarken =
        [
            Personenverzeichnis.Altsystem, ArchivjahrImTesttitel, "verwaltest du", "personen-folge",
            verzeichnis.BoardKurznamen[Personenverzeichnis.Altsystem], verzeichnis.BoardKurznamen[Personenverzeichnis.Archiv]
        ];
        var behalten = await maske.BehaltenesAsync();
        var verbliebeneBoardmarken = boardmarken.Where(marke => behalten.Contains(marke, StringComparison.OrdinalIgnoreCase));
        Assert.That(verbliebeneBoardmarken, Is.Empty, "Dokument, Speicher, Adresse und Verlaufszustand");
    }

    // O11: jeder Fremdtext im Titel bleibt Text — in der Zeile wie in der Statuszeile nach dem Löschen; die Statuszeile und die Zeile nennen dieselben Sätze, je einmal (O13).
    [Test]
    public async Task Wenn_boardtitel_fremdtext_tragen_dann_bleibt_er_in_zeile_und_statuszeile_text_und_beide_nennen_dieselben_saetze()
    {
        string[] titel =
        [
            "<img src=x onerror=\"window.__x=1\">", "\"><script>window.__x=1</script>", "${xa}", "{{xb}}", "&amp;", "javascript:alert(1)", "L" + new string('a', 98) + "g"
        ];
        await using var verzeichnis = await DieSechsPersonen.GegebenMitVerwaistenBoardsMitTitelnAsync(titel);
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var maske = browser.Personen;
        await maske.OeffneUeberKontomenueAsync();
        await maske.Filter("Stillgelegte").ClickAsync();

        await Expect(maske.KuerzelDerZeilen).ToHaveTextAsync(["al"]);
        var erwartet = new[] { Personenverzeichnis.Altsystem, Personenverzeichnis.Archiv }.Concat(titel).OrderBy(eintrag => eintrag, StringComparer.Ordinal).Select(Satz).ToList();
        var gezeigt = await maske.BoardfolgenDerZeile("al").AllInnerTextsAsync();
        Assert.That(gezeigt.Select(satz => satz.Replace("‮", "")), Is.EquivalentTo(erwartet.Select(satz => satz.Replace("‮", ""))), "jeder Satz einmal, der Titel wörtlich");
        Assert.That(await maske.ElementeAusServertextAsync(), Is.Zero, "kein b, img, script, svg aus einem Titel");
        Assert.That(await maske.AttributeMitMarkeAsync("window.__x"), Is.Empty, "kein Attribut trägt den Titel");
        Assert.That(await maske.MarkeGesetztAsync(), Is.False, "kein Skript lief");
        Assert.That(await maske.SeitenquelltextAsync(), Does.Not.Contain("<img").And.Not.Contain("<script"));
        await Expect(maske.BoardfolgenDerZeile("al").Locator("bdi")).ToHaveCountAsync(erwartet.Count);
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }

    // O13: nach dem Löschen nennt die Statuszeile die Boards aus der Antwort des Löschens; danach lädt die Liste neu, und die Zeile nennt dieselben Sätze je einmal.
    [Test]
    public async Task Wenn_der_superadmin_al_ueber_die_seite_loescht_dann_nennen_statuszeile_und_zeile_dieselben_saetze_je_einmal()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenMitBoardsVonAlVorDemLoeschenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var navigation = browser.Benutzer;
        await navigation.OeffneAdresseAsync("#/benutzer");
        var maske = browser.Personen;
        await Expect(maske.Boardfolgen).ToHaveCountAsync(0);

        await navigation.LoeschenKnopf("al").ClickAsync();
        await navigation.LoeschenBestaetigen.ClickAsync();

        await Expect(navigation.Erfolg).ToHaveTextAsync($"Alma Lind wurde gelöscht. {Satz(Personenverzeichnis.Altsystem)} {Satz(Personenverzeichnis.Archiv)}");
        await Expect(maske.BoardfolgenDerZeile("al")).ToHaveTextAsync([Satz(Personenverzeichnis.Altsystem), Satz(Personenverzeichnis.Archiv)]);
        await Expect(maske.Boardfolgen).ToHaveCountAsync(2);
        await Expect(navigation.Erfolg.Locator("b, img, script")).ToHaveCountAsync(0);
        await Expect(navigation.Erfolg.Locator("bdi")).ToHaveTextAsync([Personenverzeichnis.Altsystem, Personenverzeichnis.Archiv]);
        var statustext = await navigation.Erfolg.InnerTextAsync();
        Assert.That(statustext.Split("verwaltest du").Length - 1, Is.EqualTo(2), "jeder Satz einmal in der Statuszeile");

        await browser.MeldeAbAsync();
        await browser.MeldeAnAsync(Personenverzeichnis.Mi, Personenverzeichnis.PasswortVonMi);
        await maske.OeffneUeberKontomenueAsync();
        await Expect(navigation.Erfolg).ToHaveTextAsync("");
        await Expect(maske.Boardfolgen).ToHaveCountAsync(0);
    }

    [Test]
    public async Task Wenn_zwei_Boards_ohne_Admin_Bau_heissen_dann_nennen_Zeile_und_Status_ihre_Adressen()
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenMitGleichnamigenBoardsVonAlVorDemLoeschenAsync();
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true);
        var navigation = browser.Benutzer;
        await navigation.OeffneAdresseAsync("#/benutzer");
        var maske = browser.Personen;
        await Expect(maske.BoardfolgenDerZeile("al")).ToHaveCountAsync(0);

        await navigation.LoeschenKnopf("al").ClickAsync();
        await navigation.LoeschenBestaetigen.ClickAsync();

        var adressen = new[] { verzeichnis.BoardKurznamen[Personenverzeichnis.Altsystem], verzeichnis.BoardKurznamen[Personenverzeichnis.Archiv] };
        await navigation.ZeigtBoardfolgenImStatusAsync(["Bau", "Bau", "Test"], adressen);
        await maske.ZeigtBoardfolgenDerZeileAsync("al", ["Bau", "Bau", "Test"], adressen);
    }

    // Kriterium „Benutzerfreundlichkeit“ (Artboard): hell und dunkel, 1120 und 360 px — der Satz ist Text und bleibt ganz lesbar, die Zeile wächst mit.
    [TestCase(1120, false)]
    [TestCase(1120, true)]
    [TestCase(360, false)]
    [TestCase(360, true)]
    public async Task Wenn_die_seite_in_der_breite_und_im_thema_wechselt_dann_bleiben_die_saetze_ganz_lesbar(int breite, bool dunkel)
    {
        await using var verzeichnis = await DieSechsPersonen.GegebenMitVerwaistenBoardsMitTitelnAsync("Ein sehr langer Titel ohne Leerzeichen " + new string('x', 55));
        await using var browser = await verzeichnis.MeldeImBrowserAnAsync(true, dunkel, breite);
        var maske = browser.Personen;

        await maske.OeffneUeberKontomenueAsync();

        await Expect(maske.BoardfolgenDerZeile("al")).ToHaveCountAsync(3);
        foreach (var satz in await maske.BoardfolgenDerZeile("al").AllAsync())
        {
            Assert.That(await browser.Benutzer.IstOhneWaagerechtenUeberlaufAsync(satz), Is.True, "der Satz ragt nicht über den Sichtbereich und schneidet nichts ab");
        }

        var seitenueberlauf = await maske.Seite.Page.EvaluateAsync<bool>("() => document.documentElement.scrollWidth > document.documentElement.clientWidth");
        Assert.That(seitenueberlauf, Is.False, "kein waagerechter Überlauf der Seite");
        Assert.That(browser.Konsolenfehler, Is.Empty);
    }
}
