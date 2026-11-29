using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Oberflaeche;

[TestFixture]
[Category("Browser")]
public sealed class TastenregisterTests
{
    [TestCase("Enter", false, true, false, "Strg+Enter")]
    [TestCase("Enter", true, true, false, "Umschalt+Strg+Enter")]
    [TestCase("Enter", false, false, true, "Strg+Enter")]
    [TestCase("Enter", true, false, true, "Umschalt+Strg+Enter")]
    [TestCase("n", false, false, false, "n")]
    [TestCase("N", true, false, false, "N")]
    [TestCase("Enter", false, false, false, "Enter")]
    public async Task Wenn_ein_Tastenereignis_kommt_dann_nennt_kombinationAus_Strg_auch_fuer_Meta_und_Umschalt_davor(string key, bool umschalt, bool strg, bool meta,
        string erwartet)
    {
        await using var probe = await Tastenprobe.StarteAsync();

        var kombination = await probe.KombinationAusAsync(new { key, shiftKey = umschalt, ctrlKey = strg, metaKey = meta, altKey = false });

        Assert.That(kombination, Is.EqualTo(erwartet));
    }

    [Test]
    public async Task Wenn_n_aus_einem_Eingabefeld_kommt_dann_loest_es_nichts_aus_Strg_Enter_aus_demselben_Feld_schon()
    {
        await using var probe = await Tastenprobe.StarteAsync();
        await probe.RegistriereAsync("board", "n");
        await probe.RegistriereAsync("board", "Strg+Enter");
        await probe.SetzeOrtAsync("board");

        await probe.DrueckeAsync("#feld", "n");
        await probe.DrueckeAsync("#feld", "Control+Enter");
        await probe.DrueckeAsync("#knopf", "n");
        await probe.DrueckeAsync("#knopf", "Meta+Enter");

        Assert.That(await probe.AusgeloestAsync(), Is.EqualTo(new[] { "board:Strg+Enter", "board:n", "board:Strg+Enter" }));
        Assert.That(await probe.Seite.Locator("#feld").InputValueAsync(), Is.EqualTo("n"));
    }

    [Test]
    public async Task Wenn_eine_Taste_wiederholt_kommt_dann_loest_sie_nichts_aus()
    {
        await using var probe = await Tastenprobe.StarteAsync();
        await probe.RegistriereAsync("fenster", "Strg+Enter");
        await probe.OeffneFensterAsync("fenster");

        for (var wiederholung = 0; wiederholung < 9; wiederholung++)
        {
            await probe.SendeWiederholungAsync("#feld", "Enter", true);
        }

        await probe.DrueckeAsync("#feld", "Control+Enter");

        Assert.That(await probe.AusgeloestAsync(), Is.EqualTo(new[] { "fenster:Strg+Enter" }), "nur der echte Druck, keine der neun Wiederholungen");
    }

    [Test]
    public async Task Wenn_ein_Fenster_offen_ist_dann_gelten_nur_seine_Eintraege_und_ein_fremdes_Menue_sperrt_die_Seite()
    {
        await using var probe = await Tastenprobe.StarteAsync();
        await probe.RegistriereAsync("board", "n");
        await probe.RegistriereAsync("fenster", "Strg+Enter");
        await probe.SetzeOrtAsync("board");

        await probe.OeffneFensterAsync("fenster");
        await probe.DrueckeAsync("#knopf", "n");
        await probe.DrueckeAsync("#knopf", "Control+Enter");
        await probe.SchliesseFensterAsync();
        await probe.ZeigeMenueAsync(true);
        await probe.DrueckeAsync("#knopf", "n");
        await probe.ZeigeMenueAsync(false);
        await probe.DrueckeAsync("#knopf", "n");

        Assert.That(await probe.AusgeloestAsync(), Is.EqualTo(new[] { "fenster:Strg+Enter", "board:n" }));
    }

    [Test]
    public async Task Wenn_eine_Kombination_im_selben_Ort_doppelt_kommt_dann_wird_sie_abgewiesen_in_einem_anderen_Ort_nicht()
    {
        await using var probe = await Tastenprobe.StarteAsync();
        await probe.RegistriereAsync("board", "n");

        var doppelt = await probe.RegistriereDoppeltAsync("board", "n");
        var andererOrt = await probe.RegistriereDoppeltAsync("liste", "n");

        Assert.That(doppelt, Does.Contain("n").And.Contain("board"));
        Assert.That(andererOrt, Is.Null);
        Assert.That(await probe.ListeAsync("board"), Is.EqualTo(new[] { "n" }));
    }

    [Test]
    public async Task Wenn_eine_Aktion_wirft_dann_bleibt_das_Register_aktiv()
    {
        await using var probe = await Tastenprobe.StarteAsync();
        await probe.RegistriereWerfendAsync("board", "x");
        await probe.RegistriereAsync("board", "n");
        await probe.SetzeOrtAsync("board");

        await probe.DrueckeAsync("#knopf", "x");
        await probe.DrueckeAsync("#knopf", "n");

        Assert.That(await probe.AusgeloestAsync(), Is.EqualTo(new[] { "board:n" }));
    }
}
