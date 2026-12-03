using KanbanE.AcceptanceTests.Testsprache.Boards;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class KopfzeileSchmalImBrowserTests
{
    // Abtastung (601 px = knapp über dem Umbruchpunkt der schmalen Kopfzeile): Breite × Rolle × Zeigerart (grob = Handy mit Zielgröße 48 px, fein = Maus mit 24 px).
    public static IEnumerable<TestCaseData> BreiteMalRolleMalZeiger()
    {
        foreach (var breite in new[] { 320, 360, 601 })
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
}
