using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Oberflaeche;

[TestFixture]
[Category("Browser")]
public sealed class TastenregisterTests
{
    [Test]
    public async Task Wenn_Zeichen_aus_sind_dann_bleiben_benannte_Tasten_und_die_vollstaendige_Hilfe()
    {
        await using var probe = await Tastenprobe.StarteAsync();
        await probe.SetzeOrtAsync("board");
        string[] zeichen = ["n", "b", "?", "g p", "g b", "+", "Umschalt+a", "x", "Alt+y z"];
        string[] andere = ["Strg+Enter", "Umschalt+Strg+Enter", "Alt+x", "Escape", "Enter", "ArrowDown", "Home", "End"];
        foreach (var taste in zeichen.Concat(andere)) await probe.RegistriereAsync("board", taste);
        foreach (var taste in new[] { "Shift+a", "Ctrl+Enter", "g Shift+a" })
            Assert.That(await probe.RegistriereDoppeltAsync("board", taste), Is.Not.Null);
        var seite = probe.Seite;
        Assert.That(await seite.EvaluateAsync<string[]>("kanbanE.tasten.registrierte().filter(e=>e.zeichen).map(e=>e.kombination)"), Is.EqualTo(zeichen));
        await probe.DrueckeAsync("#knopf", "g");
        await seite.EvaluateAsync("kanbanE.tasten.setzeZeichenkuerzel(false)");
        Assert.That(await seite.IsVisibleAsync("#folgemarke"), Is.False);
        foreach (var taste in new[] { "p", "n", "b", "?", "g", "p", "+", "x" })
        {
            await probe.DrueckeAsync("#knopf", taste);
            Assert.That(await seite.IsVisibleAsync("#folgemarke"), Is.False);
        }
        Assert.That(await probe.AusgeloestAsync(), Is.Empty);
        foreach (var taste in new[] { "Control+Enter", "Shift+Control+Enter", "Alt+x", "Escape", "Enter", "ArrowDown", "Home", "End" })
            await probe.DrueckeAsync("#knopf", taste);
        Assert.That(await probe.AusgeloestAsync(), Is.EqualTo(andere.Select(k => "board:" + k)));
        const string gesperrt = "kanbanE.tasten.geltende().eintraege.filter(e=>e.ausgeschaltet).map(e=>e.kombination)";
        Assert.That(await seite.EvaluateAsync<string[]>(gesperrt), Is.EqualTo(zeichen));
        Assert.That(await seite.EvaluateAsync<int>("kanbanE.tasten.geltende().eintraege.length"), Is.EqualTo(zeichen.Length + andere.Length));
        await seite.EvaluateAsync("kanbanE.tasten.setzeZeichenkuerzel(true)");
        Assert.That(await seite.EvaluateAsync<string[]>(gesperrt), Is.Empty);
        foreach (var taste in new[] { "n", "b", "?", "g", "p", "x" }) await probe.DrueckeAsync("#knopf", taste);
        Assert.That((await probe.AusgeloestAsync()).Skip(andere.Length), Is.EqualTo(new[] { "board:n", "board:b", "board:?", "board:g p", "board:x" }));
    }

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
    [Test]
    public async Task Wenn_die_Folge_ungestoert_und_rechtzeitig_kommt_dann_loest_sie_genau_einmal_aus()
    {
        await using var probe = await Tastenprobe.StarteAsync();
        await probe.Seite.Clock.InstallAsync();
        await probe.RegistriereAsync("*", "g p");
        await probe.RegistriereAsync("*", "g b");
        await probe.SetzeOrtAsync("*");
        foreach (var stoerung in new[] { "Escape", "x", "zu spät", "Feld", "Text", "Menü", "Fenster", "Strg" })
        {
            var vorher = await probe.AusgeloestAsync();
            await probe.ZeigeMenueAsync(stoerung == "Menü");
            if (stoerung == "Fenster") await probe.OeffneFensterAsync("aufgabe");
            var start = "#knopf";
            if (stoerung == "Feld") start = "#feld";
            var taste = "g";
            if (stoerung == "Strg") taste = "Control+g";
            await probe.DrueckeAsync(start, taste);
            if (stoerung is "x" or "Escape") await probe.DrueckeAsync("#knopf", stoerung);
            if (stoerung == "zu spät") await probe.Seite.Clock.FastForwardAsync(1600);
            var ende = "#knopf";
            if (stoerung == "Text") ende = "#text";
            await probe.DrueckeAsync(ende, "p");
            Assert.That(await probe.AusgeloestAsync(), Is.EqualTo(vorher), stoerung);

            await probe.ZeigeMenueAsync(false);
            await probe.SchliesseFensterAsync();
            await probe.DrueckeAsync("#knopf", "g");
            await probe.DrueckeAsync("#knopf", "Shift");
            await probe.Seite.Clock.FastForwardAsync(1400);
            await probe.DrueckeAsync("#knopf", "p");
            Assert.That(await probe.AusgeloestAsync(), Is.EqualTo(vorher.Append("*:g p")), stoerung);
        }
    }

    [Test]
    public async Task Wenn_eine_Folge_seitenweit_gilt_dann_nie_im_Fenster_und_nie_mit_Kollision()
    {
        await using var probe = await Tastenprobe.StarteAsync();
        await probe.RegistriereAsync("*", "g b");
        await probe.RegistriereAsync("board", "n");
        foreach (var ort in new[] { "", "board" })
        {
            await probe.SetzeOrtAsync(ort);
            await probe.DrueckeAsync("#knopf", "g");
            await probe.DrueckeAsync("#knopf", "b");
            Assert.That(await probe.ListeAsync(ort), Does.Contain("g b"));
        }
        await probe.OeffneFensterAsync("aufgabe");
        await probe.DrueckeAsync("#knopf", "g");
        await probe.DrueckeAsync("#knopf", "b");
        Assert.That(await probe.ListeAsync("aufgabe"), Is.Empty);
        Assert.That(await probe.AusgeloestAsync(), Is.EqualTo(new[] { "*:g b", "*:g b" }));
        foreach (var konflikt in new[] { "g b", "g", "g p x" })
            Assert.That(await probe.RegistriereDoppeltAsync("board", konflikt), Is.Not.Null, konflikt);
        Assert.That(await probe.RegistriereDoppeltAsync("*", "n"), Is.Not.Null);
    }

    [Test]
    public async Task Wenn_die_Folge_endet_dann_verschwindet_die_stille_Marke()
    {
        await using var probe = await Tastenprobe.StarteAsync();
        await probe.Seite.Clock.InstallAsync();
        await probe.RegistriereAsync("*", "g p");
        var marke = probe.Seite.Locator("#folgemarke");
        await probe.DrueckeAsync("#feld", "g");
        Assert.That(await marke.IsVisibleAsync(), Is.False);
        foreach (var ende in new[] { "p", "Escape", "Frist" })
        {
            await probe.DrueckeAsync("#knopf", "g");
            Assert.That(await marke.IsVisibleAsync(), Is.True);
            Assert.That(await marke.InnerTextAsync(), Is.EqualTo("g …"));
            if (ende == "Frist") await probe.Seite.Clock.FastForwardAsync(1500);
            else await probe.DrueckeAsync("#knopf", ende);
            Assert.That(await marke.IsVisibleAsync(), Is.False);
        }
    }
    [Test]
    public async Task Wenn_die_Hilfe_schliesst_dann_gilt_das_Fenster_darunter_ausser_es_wurde_schon_geschlossen()
    {
        await using var probe = await Tastenprobe.StarteAsync();
        await probe.SetzeOrtAsync("board");
        await probe.RegistriereAsync("board", "n");
        await probe.RegistriereAsync("aufgabe-fenster", "e");
        await probe.OeffneFensterAsync("aufgabe-fenster");
        await probe.OeffneFensterAsync("hilfe");
        await probe.DrueckeAsync("#knopf", "e");
        await probe.Seite.EvaluateAsync("kanbanE.tasten.schliesseFenster('hilfe')");
        await probe.Seite.EvaluateAsync("kanbanE.tasten.schliesseFenster('fremd')");
        await probe.DrueckeAsync("#knopf", "e");
        Assert.That(await probe.AusgeloestAsync(), Is.EqualTo(new[] { "aufgabe-fenster:e" }));
        await probe.OeffneFensterAsync("hilfe");
        await probe.Seite.EvaluateAsync("kanbanE.tasten.schliesseFenster('aufgabe-fenster')");
        await probe.DrueckeAsync("#knopf", "n");
        await probe.SchliesseFensterAsync();
        await probe.DrueckeAsync("#knopf", "n");
        Assert.That(await probe.AusgeloestAsync(), Is.EqualTo(new[] { "aufgabe-fenster:e", "board:n" }));
    }

    [Test]
    public async Task Wenn_ein_Fenster_offen_ist_dann_gilt_nur_die_ausdruecklich_freigegebene_Hilfe()
    {
        await using var probe = await Tastenprobe.StarteAsync();
        await probe.RegistriereAsync("*", "b");
        await probe.RegistriereAsync("*", "g p");
        await probe.Seite.EvaluateAsync("kanbanE.tasten.registriere({ort:'*', kombination:'?', auchImFenster:true, aktion:()=>ausgeloest.push('?')})");
        await probe.DrueckeAsync("#knopf", "?");
        await probe.SetzeOrtAsync("board");
        foreach (var taste in new[] { "b", "g", "p", "?" }) await probe.DrueckeAsync("#knopf", taste);
        await probe.OeffneFensterAsync("aufgabe-fenster");
        await probe.Seite.Locator("#knopf").DispatchEventAsync("keydown", new { key = "?", shiftKey = true });
        foreach (var taste in new[] { "b", "g", "p" }) await probe.DrueckeAsync("#knopf", taste);
        foreach (var feld in new[] { "#feld", "#text" })
        {
            await probe.DrueckeAsync(feld, "?");
            Assert.That(await probe.Seite.Locator(feld).InputValueAsync(), Is.EqualTo("?"));
        }
        await probe.SendeWiederholungAsync("#knopf", "?", false);
        await probe.ZeigeMenueAsync(true);
        await probe.DrueckeAsync("#knopf", "?");
        await probe.ZeigeMenueAsync(false);
        await probe.Seite.EvaluateAsync("() => document.body.appendChild(document.createElement('dialog')).showModal()");
        await probe.Seite.Keyboard.PressAsync("?");
        Assert.That(await probe.AusgeloestAsync(), Is.EqualTo(new[] { "?", "*:b", "*:g p", "?", "?" }));
    }

    [Test]
    public async Task Wenn_das_Menue_offen_ist_dann_gibt_es_keinen_geltenden_Ort()
    {
        await using var probe = await Tastenprobe.StarteAsync();
        await probe.SetzeOrtAsync("board");
        Assert.That(await probe.Seite.EvaluateAsync<string>("kanbanE.tasten.geltende?.()?.ort"), Is.EqualTo("board"));
        await probe.ZeigeMenueAsync(true);
        Assert.That(await probe.Seite.EvaluateAsync<object>("kanbanE.tasten.geltende()"), Is.Null);
    }
}
