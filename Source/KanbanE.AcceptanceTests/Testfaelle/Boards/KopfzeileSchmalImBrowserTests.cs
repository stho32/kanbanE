using KanbanE.AcceptanceTests.Testsprache.Boards;
using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class KopfzeileSchmalImBrowserTests
{
    [TestCase("mi", 320)]
    [TestCase("mi", 360)]
    [TestCase("jb", 320)]
    [TestCase("superadmin", 320)]
    [TestCase("superadmin", 360)]
    public async Task Wenn_Entwicklung_Am_Handy_Offen_Ist_dann_Passt_Der_Kopf_Ins_Fenster(string rolle, int breite)
    {
        await using var welt = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await welt.GegebenHatAsync("jb", "eingeladen");
        await using var seite = await welt.MeldeImBrowserAnAsync(rolle, breite: breite);
        await seite.Boardsicht.WechsleZurAdresseAsync("#/board/entwicklung");
        await seite.Boardsicht.ZeigtTitelAsync("Entwicklung");

        TestContext.Out.WriteLine(await seite.Boardumschalter.VermesseKopfzeileAsync());
        Assert.That(await seite.Boardumschalter.SeiteScrolltNichtQuerAsync(), Is.True, "Die Seite ist breiter als das Fenster.");
    }

    [TestCase(320)]
    [TestCase(360)]
    [TestCase(600)]
    [TestCase(1280)]
    public async Task Wenn_Mira_Das_Board_Verwaltet_dann_Liegen_Einrichten_Und_Rechte_Am_Richtigen_Ort(int breite)
    {
        await using var fall = await KopfzeileSchmal.GegebenEntwicklungMitSichtbarerKopfzeileAsync(Kopfrolle.Mi);
        await using var seite = await fall.WennDieKopfzeileBeiBreiteGeladenIstAsync(breite, touch: true);

        await seite.Boardumschalter.PruefeWegeZurVerwaltungAsync(breite < 600);
    }

    [TestCase("mi", false)]
    [TestCase("mi", true)]
    [TestCase("jb", false)]
    [TestCase("jb", true)]
    [TestCase("superadmin", false)]
    [TestCase("superadmin", true)]
    [TestCase("lg", false)]
    [TestCase("lg", true)]
    public async Task Wenn_Das_Handy_Die_Seiten_Zeigt_dann_Trifft_Jedes_Kopfziel_Seinen_Mittelpunkt(string rolle, bool dunkel)
    {
        await using var welt = await Spaltenlage.GegebenEntwicklungAsync();
        if (rolle == "lg") await welt.GegebenLangerAnmeldenameAsync();
        await using var seite = await welt.WennEntwicklungOeffnetAsync(rolle, 320, dunkel);

        await seite.Boardumschalter.PruefeVerwaltungsseitenAmHandyAsync(rolle != "jb");
    }

    // Abtastung (600/601 px = beidseits des Umbruchpunkts der schmalen Kopfzeile): Breite × Rolle × Zeigerart (grob = Handy mit Zielgröße 48 px, fein = Maus mit 24 px).
    public static IEnumerable<TestCaseData> BreiteMalRolleMalZeiger()
    {
        foreach (var breite in new[] { 320, 360, 600, 601 })
        {
            foreach (var rolle in Enum.GetValues<Kopfrolle>())
            {
                foreach (var touch in new[] { false, true })
                {
                    yield return new TestCaseData(breite, rolle, touch).SetArgDisplayNames(breite.ToString(), rolle.ToString(), touch ? "grob" : "fein");
                }
            }
        }
    }

    [TestCaseSource(nameof(BreiteMalRolleMalZeiger))]
    public async Task Wenn_die_Kopfzeile_schmal_ist_dann_trifft_jedes_Bedienelement_sich_selbst_und_der_Umschalter_oeffnet_Boards(
        int breite, Kopfrolle rolle, bool touch)
    {
        await using var fall = await KopfzeileSchmal.GegebenEntwicklungMitSichtbarerKopfzeileAsync(rolle);
        await using var seite = await fall.WennDieKopfzeileBeiBreiteGeladenIstAsync(breite, touch);
        var boards = seite.Boardumschalter;

        Assert.That(await boards.UnerreichbareKopfelementeAsync(), Is.Empty);
        Assert.That(await boards.SeiteScrolltNichtQuerAsync(), Is.True, "Die Seite scrollt quer");
        await boards.OeffneBoardsMitDemUmschalterAsync();
        Assert.That(await boards.SeiteScrolltNichtQuerAsync(), Is.True, "Die Seite scrollt bei offenem Popover quer");
    }

    [TestCaseSource(nameof(BreiteMalRolleMalZeiger))]
    public async Task Wenn_das_Kontomenue_offen_ist_dann_steht_der_Anmeldename_als_erste_Zeile_und_der_Kontoknopf_nennt_ihn(
        int breite, Kopfrolle rolle, bool touch)
    {
        await using var fall = await KopfzeileSchmal.GegebenEntwicklungMitSichtbarerKopfzeileAsync(rolle);
        await using var seite = await fall.WennDieKopfzeileBeiBreiteGeladenIstAsync(breite, touch);
        var boards = seite.Boardumschalter;

        await boards.ZeigtDenAnmeldenamenAlsKontoknopfNameUndErsteZeileImKontomenueAsync(fall.Anmeldename);

        Assert.That(await boards.SeiteScrolltNichtQuerAsync(), Is.True, "Die Seite scrollt bei offenem Kontomenü quer");
    }

    // Abnahme-Probe: Name aus 64 schmalen bzw. breiten Zeichen oder 24 schmalen; breit (601/1120 px) × hell/dunkel × fein/grob.
    public static IEnumerable<TestCaseData> NameMalBreiteMalDarstellung()
    {
        foreach (var (bezeichnung, name) in new[] { ("64 i", new string('i', 64)), ("64 w", new string('w', 64)), ("24 i", new string('i', 24)) })
        {
            foreach (var breite in new[] { 601, 1120 })
            {
                foreach (var dunkel in new[] { false, true })
                {
                    foreach (var touch in new[] { false, true })
                    {
                        yield return new TestCaseData(name, breite, dunkel, touch)
                            .SetArgDisplayNames(bezeichnung, breite.ToString(), dunkel ? "dunkel" : "hell", touch ? "grob" : "fein");
                    }
                }
            }
        }
    }

    [TestCaseSource(nameof(NameMalBreiteMalDarstellung))]
    public async Task Wenn_der_Anmeldename_lang_ist_dann_zeigt_der_Kontoknopf_hoechstens_24_Zeichen_plus_Auslassung(
        string name, int breite, bool dunkel, bool touch)
    {
        await using var fall = await KopfzeileSchmal.GegebenEntwicklungMitSichtbarerKopfzeileAsync(Kopfrolle.LangerAnmeldename, name);
        await using var seite = await fall.WennDieKopfzeileBeiBreiteGeladenIstAsync(breite, touch, dunkel);
        var boards = seite.Boardumschalter;

        await boards.ZeigtDenNamenGekuerztAufHoechstens24ZeichenAsync(name);

        Assert.That(await boards.SeiteScrolltNichtQuerAsync(), Is.True, "Die Seite scrollt quer");
    }
}
