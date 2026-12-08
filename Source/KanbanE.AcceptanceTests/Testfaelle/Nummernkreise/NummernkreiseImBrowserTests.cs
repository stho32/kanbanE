using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using static Microsoft.Playwright.Assertions;
using static KanbanE.AcceptanceTests.Testsprache.Nummernkreise.Nummernkreise;

namespace KanbanE.AcceptanceTests.Testfaelle.Nummernkreise;

// B0985–B0988 (R00100 K5, K6; Artboard D0004 #nummernkreise): der Abschnitt „Nummernkreise“ der Einstellungen der Instanz im Browser gegen das echte Programm. Nur Browser-Eigenes
// (Tastatur, Fokus, Ansage, Sendesperre, Fremdtext, Breite); die Wege selbst sind über die API geprüft.
[TestFixture, Category("Akzeptanz")]
public sealed class NummernkreiseImBrowserTests
{
    [Test]
    public async Task K5_Wenn_sa_per_Tastatur_NUM_anlegt_Einkauf_ueber_die_Suche_zuordnet_und_zurueckstellt_dann_geht_je_Handlung_genau_eine_Anfrage_und_der_Fokus_bleibt_im_Abschnitt()
    {
        await using var welt = await Testsprache.Nummernkreise.Nummernkreise.GegebenEineEingerichteteInstanzAsync();
        await welt.GegebenWeitereBoardsAsync(998);
        await using var browser = await welt.MeldeSuperadminImBrowserAnAsync(false, 1024);
        var ansicht = browser.Nummernkreise;
        var anzahl = ansicht.ZaehleSchreibanfragen();

        await ansicht.OeffneUeberKontoAsync();
        await Expect(ansicht.LeerAbsatz).ToHaveTextAsync(Nummernkreisansicht.Leer);
        await ansicht.AnlegenKnopf.FocusAsync();
        await ansicht.DrueckeTasteAsync("Enter");
        await Expect(ansicht.AnlegenDialog).ToBeVisibleAsync();
        await Expect(ansicht.PraefixFeld).ToBeFocusedAsync();
        await Expect(ansicht.PraefixHinweis).ToHaveTextAsync(Nummernkreisansicht.PraefixHilfe);
        await Expect(ansicht.PraefixBindung).ToHaveTextAsync(Nummernkreisansicht.Bindung);
        await ansicht.TippeAsync("NUM");
        await ansicht.DrueckeTasteAsync("Enter");

        await Expect(ansicht.Kreis("NUM")).ToContainTextAsync("0 Boards");
        await Expect(ansicht.Kreis("NUM")).ToContainTextAsync("nächste: NUM-1");
        Assert.That(anzahl(), Is.EqualTo((1, 0)), "Anlegen: genau ein POST");
        Assert.That(await ansicht.FokusStehtSichtbarImAbschnittAsync(), Is.True, "Fokus nach dem Anlegen");

        await ansicht.ZuordnenKnopf("NUM").FocusAsync();
        await ansicht.DrueckeTasteAsync("Enter");
        await Expect(ansicht.Suchfeld).ToBeFocusedAsync();
        await ansicht.TippeAsync("ein");
        await Expect(ansicht.Treffer.First).ToContainTextAsync("Einkauf");
        Assert.That(await ansicht.Treffer.CountAsync(), Is.InRange(1, 20), "die Suche zeigt höchstens 20 Treffer, nie 1000");
        await ansicht.DrueckeTasteAsync("Enter");
        await Expect(ansicht.Folge).ToHaveTextAsync("Vorhandene Aufgaben behalten ihre Nummern. Neue Aufgaben auf „Einkauf“ bekommen ab jetzt NUM-n.");
        Assert.That(anzahl(), Is.EqualTo((1, 0)), "vor der Bestätigung geht nichts an den Server");
        await ansicht.BoardSenden.FocusAsync();
        await ansicht.DrueckeTasteAsync("Enter");

        await Expect(ansicht.Kreis("NUM")).ToContainTextAsync("1 Board");
        await Expect(ansicht.Kreis("NUM")).ToContainTextAsync("nächste: NUM-1");
        Assert.That(anzahl(), Is.EqualTo((1, 1)), "Zuordnen: genau ein PUT");
        Assert.That(await ansicht.FokusStehtSichtbarImAbschnittAsync(), Is.True, "Fokus nach dem Zuordnen");

        await ansicht.ZurueckKnopf("Einkauf").FocusAsync();
        await ansicht.DrueckeTasteAsync("Enter");
        await Expect(ansicht.Folge).ToHaveTextAsync("Vorhandene Aufgaben behalten ihre Nummern. Neue Aufgaben auf „Einkauf“ bekommen wieder Nummern aus dem eigenen Kreis. Die Zählung läuft dort weiter.");
        await ansicht.BoardSenden.FocusAsync();
        await ansicht.DrueckeTasteAsync("Enter");

        await Expect(ansicht.Kreis("NUM")).ToContainTextAsync("0 Boards");
        Assert.That(anzahl(), Is.EqualTo((1, 2)), "Zurückstellen: genau ein weiterer PUT");
        Assert.That(await ansicht.FokusStehtSichtbarImAbschnittAsync(), Is.True, "Fokus nach dem Zurückstellen");
        Assert.That(await Nummernkreisbestand.ZaehlerAsync(welt.Verbindung, "NUM"), Is.EqualTo("0"));
    }

    [TestCase(false, 1024)]
    [TestCase(true, 360)]
    [TestCase(false, 320)]
    [TestCase(true, 1024)]
    public async Task K6_Wenn_sa_num_absendet_und_NUM_zweimal_schnell_dann_steht_die_Meldung_am_Feld_es_geht_genau_ein_POST_und_ein_zweites_NUM_ist_vergeben(bool dunkel, int breite)
    {
        await using var welt = await Testsprache.Nummernkreise.Nummernkreise.GegebenEineEingerichteteInstanzAsync();
        await using var browser = await welt.MeldeSuperadminImBrowserAnAsync(dunkel, breite);
        var ansicht = browser.Nummernkreise;
        await ansicht.OeffneUeberKontoAsync();
        await Expect(ansicht.LeerAbsatz).ToHaveTextAsync(Nummernkreisansicht.Leer);
        await ansicht.VerzoegereSchreibanfragenAsync(2000);
        var anzahl = ansicht.ZaehleSchreibanfragen();
        Assert.That(await ansicht.PasstInDieBreiteAsync(), Is.True);

        await ansicht.AnlegenKnopf.ClickAsync();
        await ansicht.PraefixFeld.FillAsync("num");
        await ansicht.DrueckeTasteAsync("Enter");
        await Expect(ansicht.AnlegenStatus).ToHaveTextAsync("Nummernkreis wird angelegt …");
        await Expect(ansicht.PraefixFehler).ToHaveTextAsync(Nummernkreisansicht.Formfehler, new() { Timeout = 8000 });
        await Expect(ansicht.PraefixFehler).ToHaveAttributeAsync("role", "alert");
        await Expect(ansicht.PraefixFeld).ToHaveValueAsync("num");
        await Expect(ansicht.PraefixFeld).ToBeFocusedAsync();
        Assert.That(anzahl().Posts, Is.EqualTo(1), "num: genau ein POST");
        Assert.That(await Nummernkreisbestand.GlobaleAsync(welt.Verbindung), Is.Empty, "kein Kreis entsteht");

        await ansicht.PraefixFeld.FillAsync("NUM");
        await ansicht.AnlegenSenden.DispatchEventAsync("click");
        await ansicht.AnlegenSenden.DispatchEventAsync("click");
        await ansicht.DrueckeTasteAsync("Enter");
        await Expect(ansicht.Kreis("NUM")).ToBeVisibleAsync(new() { Timeout = 8000 });
        Assert.That(anzahl().Posts, Is.EqualTo(2), "NUM zweimal schnell: ein weiterer POST");
        Assert.That(await ansicht.PasstInDieBreiteAsync(), Is.True);

        await ansicht.AnlegenKnopf.ClickAsync();
        await ansicht.PraefixFeld.FillAsync("NUM");
        await ansicht.DrueckeTasteAsync("Enter");
        await Expect(ansicht.PraefixFehler).ToHaveTextAsync(Nummernkreisansicht.Vergeben, new() { Timeout = 8000 });
        await Expect(ansicht.PraefixFeld).ToHaveValueAsync("NUM");
        Assert.That(await Nummernkreisbestand.GlobaleAsync(welt.Verbindung), Is.EqualTo("NUM"));
    }

    [Test]
    public async Task K6_Wenn_die_Liste_nicht_geladen_werden_kann_dann_zeigt_der_Abschnitt_den_Ladefehler_mit_Erneut_versuchen()
    {
        await using var welt = await Testsprache.Nummernkreise.Nummernkreise.GegebenEineEingerichteteInstanzAsync();
        await welt.WennDerSuperadminDenKreisAnlegtAsync("NUM");
        await using var browser = await welt.MeldeSuperadminImBrowserAnAsync(false, 1024);
        var ansicht = browser.Nummernkreise;
        await ansicht.ScheitereErstesLesenAsync();

        await ansicht.OeffneUeberKontoAsync();

        await Expect(ansicht.LadefehlerBereich).ToContainTextAsync(Nummernkreisansicht.Ladefehler);
        await Expect(ansicht.ErneutVersuchen).ToBeFocusedAsync();
        await ansicht.DrueckeTasteAsync("Enter");
        await Expect(ansicht.Kreis("NUM")).ToBeVisibleAsync();
        await Expect(ansicht.LadefehlerBereich).ToBeHiddenAsync();
    }

    [Test]
    public async Task K6_Wenn_ein_Boardtitel_Markup_traegt_dann_steht_er_als_Text_in_der_Liste_und_in_der_Rueckkehr_und_nichts_wird_ausgefuehrt()
    {
        await using var welt = await Testsprache.Nummernkreise.Nummernkreise.GegebenEineEingerichteteInstanzAsync();
        const string Titel = "<img src=x onerror=\"window.__x=1\">";
        var angelegt = await new BoardApi(welt.Instanz).LegeAnAsync(Titel, welt.Sa);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        await welt.WennDerSuperadminDenKreisAnlegtAsync("NUM");
        using var dokument = System.Text.Json.JsonDocument.Parse(angelegt.Inhalt);
        await welt.WennDerSuperadminDasBoardUmstelltAsync(dokument.RootElement.GetProperty("slug").GetString()!, "NUM");
        await using var browser = await welt.MeldeSuperadminImBrowserAnAsync(false, 360);
        var ansicht = browser.Nummernkreise;

        await ansicht.OeffneUeberKontoAsync();

        await Expect(ansicht.Kreis("NUM")).ToContainTextAsync(Titel);
        Assert.That(await ansicht.Abschnitt.Locator("img, script, b").CountAsync(), Is.Zero, "Titel ist Text, nie Markup");
        Assert.That(await ansicht.AuswertenAsync<bool>("() => window.__x === undefined"), Is.True, "nichts wurde ausgeführt");
        await ansicht.ZurueckKnopf(Titel).FocusAsync();
        await ansicht.DrueckeTasteAsync("Enter");
        await Expect(ansicht.Folge).ToContainTextAsync(Titel);
        Assert.That(await ansicht.BoardDialog.Locator("img, script, b").CountAsync(), Is.Zero);
        Assert.That(await ansicht.AuswertenAsync<bool>("() => window.__x === undefined"), Is.True);
    }

    [Test]
    public async Task K6_Wenn_die_Antwort_des_Anlegens_ausbleibt_dann_steht_der_Satz_zum_unbestaetigten_Ausgang_und_die_Liste_wird_neu_gelesen()
    {
        await using var welt = await Testsprache.Nummernkreise.Nummernkreise.GegebenEineEingerichteteInstanzAsync();
        await using var browser = await welt.MeldeSuperadminImBrowserAnAsync(false, 1024);
        var ansicht = browser.Nummernkreise;
        await ansicht.OeffneUeberKontoAsync();
        await ansicht.BrichSchreibanfragenAbAsync();
        var anzahl = ansicht.ZaehleSchreibanfragen();

        await ansicht.AnlegenKnopf.ClickAsync();
        await ansicht.PraefixFeld.FillAsync("NUM");
        await ansicht.DrueckeTasteAsync("Enter");

        await Expect(ansicht.AnlegenMeldung).ToHaveTextAsync(Nummernkreisansicht.AnlegenUnbestaetigt);
        await Expect(ansicht.PraefixFeld).ToHaveValueAsync("NUM");
        await Task.Delay(500);
        Assert.That(anzahl().Posts, Is.EqualTo(1), "kein automatisches zweites Senden");
    }

    [Test]
    public async Task K1_Die_Karte_auf_Einkauf_zeigt_NUM_1_vollstaendig_und_die_eigenen_Karten_weiter_als_Raute_n()
    {
        await using var welt = await Testsprache.Nummernkreise.Nummernkreise.GegebenEineEingerichteteInstanzAsync();
        await welt.WennDerSuperadminDenKreisAnlegtAsync("NUM");
        await welt.WennDerSuperadminDasBoardUmstelltAsync(Einkauf, "NUM");
        await welt.GegebenEineAufgabeAsync(Einkauf);
        await using var browser = await welt.MeldeSuperadminImBrowserAnAsync(false, 1024);
        var ansicht = browser.Nummernkreise;

        await browser.OeffneAsync("/#/board/einkauf");

        var nummern = ansicht.Karten;
        await Expect(nummern).ToHaveCountAsync(3);
        var texte = (await nummern.AllTextContentsAsync()).Order(StringComparer.Ordinal).ToArray();
        Assert.That(texte, Is.EqualTo(new[] { "#1", "#2", "NUM-1" }));
    }
}
