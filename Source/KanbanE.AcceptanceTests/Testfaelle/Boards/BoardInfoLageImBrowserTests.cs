using KanbanE.AcceptanceTests.Testsprache.Aufgaben;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
public sealed class BoardInfoLageImBrowserTests
{
    [Test]
    public async Task Wenn_der_Info_Bereich_zum_ersten_Mal_erscheint_dann_steht_er_rechts_mit_320_Pixeln_und_Lage_und_Groesse_bleiben_nach_dem_Neuladen()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var mi = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.Boardinfo.BlendeEinAsync();
        await mi.Boardinfo.ZeigtLageAsync("rechts", 320);

        await mi.Boardinfo.WaehleLageAsync("Oben");
        await mi.Boardinfo.ZeigtLageAsync("oben", 320);
        await mi.Boardinfo.ZiehtDenGriffUmAsync(0, -20);
        await mi.Boardinfo.ZeigtLageAsync("oben", 300);

        await mi.NeuLadenAsync();
        await mi.Boardinfo.ZeigtLageAsync("oben", 300);
    }

    [Test]
    public async Task Wenn_am_Griff_Tasten_gedrueckt_werden_dann_aendert_sich_die_Groesse_um_20_Pixel_und_Home_und_End_setzen_die_Grenzen()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var mi = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.Boardinfo.BlendeEinAsync();
        await mi.Boardinfo.WaehleLageAsync("Oben");
        var (breite, hoehe) = await mi.Boardinfo.FenstergroesseAsync();

        await mi.Boardinfo.DruecktAmGriffAsync("ArrowUp");
        await mi.Boardinfo.ZeigtLageAsync("oben", 300);
        await mi.Boardinfo.DruecktAmGriffAsync("ArrowDown");
        await mi.Boardinfo.DruecktAmGriffAsync("ArrowDown");
        await mi.Boardinfo.ZeigtLageAsync("oben", 340);
        await mi.Boardinfo.DruecktAmGriffAsync("ArrowLeft");
        await mi.Boardinfo.ZeigtLageAsync("oben", 340);
        await mi.Boardinfo.DruecktAmGriffAsync("Home");
        await mi.Boardinfo.ZeigtLageAsync("oben", 160);
        await mi.Boardinfo.DruecktAmGriffAsync("End");
        await mi.Boardinfo.ZeigtLageAsync("oben", hoehe * 6 / 10);

        await mi.Boardinfo.WaehleLageAsync("Links");
        await mi.Boardinfo.ZeigtLageAsync("links", hoehe * 6 / 10);
        await mi.Boardinfo.DruecktAmGriffAsync("End");
        await mi.Boardinfo.ZeigtLageAsync("links", breite * 6 / 10);
        await mi.Boardinfo.DruecktAmGriffAsync("Home");
        await mi.Boardinfo.DruecktAmGriffAsync("ArrowRight");
        await mi.Boardinfo.ZeigtLageAsync("links", 180);
    }

    [Test]
    public async Task Wenn_ein_Board_gewechselt_wird_dann_hat_jedes_Board_seine_eigene_Lage()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await board.GegebenMiHatBoardAngelegtAsync("Personal");
        await using var mi = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.Boardinfo.BlendeEinAsync();
        await mi.Boardinfo.WaehleLageAsync("Oben");
        await mi.Boardinfo.ZiehtDenGriffUmAsync(0, -20);
        await mi.Boardinfo.ZeigtLageAsync("oben", 300);

        await mi.Boardinfo.WechseltZumBoardAsync("personal", "Personal");
        await mi.Boardinfo.BleibtAusgeblendetOhneBereichAsync();
        await mi.Boardinfo.BlendeEinAsync();
        await mi.Boardinfo.ZeigtLageAsync("rechts", 320);

        await mi.Boardinfo.WechseltZumBoardAsync(AufgabeAnlegen.Board, "Entwicklung");
        await mi.Boardinfo.ZeigtLageAsync("oben", 300);
    }

    [TestCase("""{"sichtbar":true,"seite":"mitte","groesse":99999}""", "rechts", 0.6, true)]
    [TestCase("""{"sichtbar":true,"seite":"unten","groesse":"x"}""", "unten", 320, false)]
    [TestCase("""{"sichtbar":true,"seite":"links","groesse":1e999}""", "links", 320, false)]
    [TestCase("""{"sichtbar":true,"seite":"oben","groesse":5}""", "oben", 160, false)]
    public async Task Wenn_Gemerktes_unbrauchbar_ist_dann_gelten_Vorgabe_oder_Grenzen(string gemerkt, string lage, double groesse, bool anteilAmFenster)
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var mi = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.Boardinfo.MerkeLageAsync(AufgabeAnlegen.Board, gemerkt);
        await mi.NeuLadenAsync();

        var (breite, hoehe) = await mi.Boardinfo.FenstergroesseAsync();
        var erwartet = anteilAmFenster ? (int)Math.Floor((lage is "links" or "rechts" ? breite : hoehe) * groesse) : (int)groesse;
        await mi.Boardinfo.ZeigtLageAsync(lage, erwartet);
    }

    [Test]
    public async Task Wenn_die_Groesse_ohne_Ziehen_geaendert_wird_dann_genuegen_zwei_Knoepfe_und_die_Grenzen_gelten()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var mi = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.Boardinfo.BlendeEinAsync();
        await mi.Boardinfo.ZeigtLageAsync("rechts", 320);

        await mi.Boardinfo.KlicktKleinerAsync();
        await mi.Boardinfo.ZeigtLageAsync("rechts", 300);
        await mi.Boardinfo.KlicktGroesserAsync();
        await mi.Boardinfo.KlicktGroesserAsync();
        await mi.Boardinfo.ZeigtLageAsync("rechts", 340);
        for (var anzahl = 0; anzahl < 12; anzahl++)
        {
            await mi.Boardinfo.KlicktKleinerAsync();
        }

        await mi.Boardinfo.ZeigtLageAsync("rechts", 160);
        var hoechst = await mi.Boardinfo.HoechstgroesseAmGriffAsync();
        for (var anzahl = 0; anzahl < 40; anzahl++)
        {
            await mi.Boardinfo.KlicktGroesserAsync();
        }

        await mi.Boardinfo.ZeigtLageAsync("rechts", hoechst);
        await mi.NeuLadenAsync();
        await mi.Boardinfo.ZeigtLageAsync("rechts", hoechst);
    }

    [Test]
    public async Task Wenn_der_Bereich_rechts_nur_160_Pixel_breit_ist_dann_bleiben_alle_Kopfaktionen_sichtbar()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var mi = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.Boardinfo.BlendeEinAsync();
        await mi.Boardinfo.DruecktAmGriffAsync("Home");
        await mi.Boardinfo.ZeigtLageAsync("rechts", 160);

        await mi.Boardinfo.ZeigtKopfaktionenVollstaendigAsync();
    }

    [Test]
    public async Task Wenn_zweimal_hintereinander_ein_Konflikt_entsteht_dann_bleiben_beide_Entwuerfe_als_Kopie_erhalten()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var client = await board.MiAsync();
        Assert.That((await board.WennInfoGesetztWirdAsync(client, """{"text":"Neue Fassung"}""")).Status, Is.EqualTo(200));
        await using var mi = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.Boardinfo.BlendeEinAsync();

        await mi.Boardinfo.ZweiKonfliktentwuerfeBleibenBeideKopierbarAsync("Erster Entwurf 😀", "Zweiter Entwurf", "Neue Fassung");
    }

    [TestCase(409, """{"fehler":"info.veraltet"}""", 360, 700)]
    [TestCase(503, """{"fehler":"info.zu-schnell"}""", 360, 700)]
    [TestCase(409, """{"fehler":"info.veraltet"}""", 1280, 900)]
    [TestCase(503, """{"fehler":"info.zu-schnell"}""", 1280, 900)]
    public async Task Wenn_das_Speichern_abgewiesen_wird_dann_ist_die_Meldung_ohne_Rueckscrollen_sichtbar_und_der_erste_Tab_ueberschreibt_nichts(
        int status, string rumpf, int breite, int hoehe)
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var mi = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.Boardinfo.SetzeFensterAsync(breite, hoehe);
        await mi.Boardinfo.BlendeEinAsync();
        await mi.Boardinfo.BeginneEntwurfAsync(string.Join("\n", Enumerable.Range(1, 40).Select(zeile => "Zeile " + zeile)));
        var client = await board.MiAsync();
        Assert.That((await board.WennInfoGesetztWirdAsync(client, """{"text":"Neue Fassung"}""")).Status, Is.EqualTo(200));
        await mi.Boardinfo.ZeigtDenLivehinweisAsync();

        await mi.Boardinfo.SpeichereMitAbweisungAsync(status, rumpf);

        await mi.Boardinfo.ZeigtDieSchreibmeldungOhneRueckscrollenAsync();
        await mi.Boardinfo.DerErsteTabFuehrtNichtZumUeberschreibenAsync();
    }
}
