using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Vorlieben;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Vorlieben.ThemaJeBenutzer;

namespace KanbanE.AcceptanceTests.Testfaelle.Vorlieben;

// F0038 B0968/B0969 (R00099; Angriffsmatrix I0163 Kontrollpaar K1–K4, B, E9, E10, G7, H): Lesen und Setzen des eigenen Themas über die API.
[TestFixture, Category("Akzeptanz")]
public sealed class ThemaApiTests
{
    // I0254, KT1–KT6: erwartet rot bis zur Erweiterung des Vorliebensatzes.
    [Test]
    public async Task Wenn_mi_ohne_Wahl_liest_dann_sind_die_Tastenkuerzel_ohne_neue_Zeile_an()
    {
        await using var welt = await GegebenMiUndJbAsync();
        var vorher = await welt.ZeilenAsync();

        var antwort = await welt.WerAsync(welt.Mi);

        PruefeVorlieben(antwort, "system", true, ausWer: true);
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_mi_die_Tastenkuerzel_ausschaltet_dann_gilt_das_fuer_ihre_Sitzungen_und_ihren_Key_aber_nicht_fuer_jb()
    {
        await using var welt = await GegebenMiUndJbAsync();
        Assert.That((await welt.SetzeAsync(welt.Mi, "dunkel")).Status, Is.EqualTo(200));

        var antwort = await welt.PatchAsync(welt.Mi, """{"tastenkuerzel":false}""");

        PruefeVorlieben(antwort, "dunkel", false);
        PruefeVorlieben(await welt.WerAsync(welt.Mi), "dunkel", false, ausWer: true);
        PruefeVorlieben(await welt.WerAsync(welt.MiZweite), "dunkel", false, ausWer: true);
        PruefeVorlieben(await welt.WerAsync(null, welt.KeyMi), "dunkel", false, ausWer: true);
        PruefeVorlieben(await welt.WerAsync(welt.Jb), "hell", true, ausWer: true);
    }

    [Test]
    public async Task Wenn_mi_Thema_und_Tastenkuerzel_zusammen_aendert_dann_gelten_beide_in_beiden_Reihenfolgen()
    {
        await using var welt = await GegebenMiUndJbAsync();

        var dunkel = await welt.PatchAsync(welt.Mi, """{"thema":"dunkel","tastenkuerzel":false}""");
        PruefeVorlieben(dunkel, "dunkel", false);
        PruefeVorlieben(await welt.WerAsync(welt.MiZweite), "dunkel", false, ausWer: true);

        var hell = await welt.PatchAsync(welt.Mi, """{"tastenkuerzel":true,"thema":"hell"}""");
        PruefeVorlieben(hell, "hell", true);
        PruefeVorlieben(await welt.WerAsync(welt.MiZweite), "hell", true, ausWer: true);
    }

    [Test]
    public async Task Wenn_mi_nur_das_Thema_wechselt_dann_bleiben_die_Tastenkuerzel_bis_zum_Wiedereinschalten_aus()
    {
        await using var welt = await GegebenMiUndJbAsync();
        PruefeVorlieben(await welt.PatchAsync(welt.Mi, """{"tastenkuerzel":false}"""), "system", false);

        PruefeVorlieben(await welt.SetzeAsync(welt.Mi, "dunkel"), "dunkel", false);
        PruefeVorlieben(await welt.WerAsync(welt.MiZweite), "dunkel", false, ausWer: true);

        PruefeVorlieben(await welt.PatchAsync(welt.Mi, """{"tastenkuerzel":true}"""), "dunkel", true);
        PruefeVorlieben(await welt.WerAsync(welt.MiZweite), "dunkel", true, ausWer: true);
    }

    private static void PruefeVorlieben(Apiantwort antwort, string thema, bool tastenkuerzel, bool ausWer = false)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var satz = dokument.RootElement;
        if (ausWer)
        {
            satz = satz.GetProperty("vorlieben");
        }

        Assert.That(satz.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(new[] { "thema", "tastenkuerzel" }));
        Assert.That(satz.GetProperty("thema").GetString(), Is.EqualTo(thema));
        Assert.That(satz.GetProperty("tastenkuerzel").GetBoolean(), Is.EqualTo(tastenkuerzel));
    }

    [Test]
    public async Task Wenn_mi_ohne_Wahl_liest_dann_system_und_nach_dem_Setzen_sehen_Sitzung_Zweitsitzung_und_Key_dunkel_aber_jb_nicht()
    {
        await using var welt = await GegebenMiUndJbAsync();
        Assert.That(await welt.ThemaAsync(welt.Mi), Is.EqualTo("system"), "K1: ohne Wahl gilt system");
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1), "H6: Lesen legte nichts an, nur jb hat eine Zeile");

        var antwort = await welt.SetzeAsync(welt.Mi, "dunkel");

        IstSatz(antwort, "dunkel");
        Assert.That(await welt.ThemaAsync(welt.Mi), Is.EqualTo("dunkel"));
        Assert.That(await welt.ThemaAsync(welt.MiZweite), Is.EqualTo("dunkel"), "B7: zweite Sitzung derselben Person");
        Assert.That(await welt.ThemaAsync(null, welt.KeyMi), Is.EqualTo("dunkel"), "K3/H4: der Key von mi liest dasselbe Thema");
        Assert.That(await welt.ThemaAsync(welt.Jb), Is.EqualTo("hell"), "jb behält sein Thema");
        Assert.That(await welt.ThemaAsync(null, welt.KeyJb), Is.EqualTo("hell"), "H2: Key von jb liest das eigene");
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(2));
    }

    [Test]
    public async Task Wenn_ein_Key_liest_dann_nennt_die_Antwort_zugang_key_und_setzt_kein_Cookie()
    {
        await using var welt = await GegebenMiUndJbAsync();

        var antwort = await welt.WerAsync(null, welt.KeyMi);

        Assert.That(antwort.Status, Is.EqualTo(200));
        Assert.That(antwort.GesetzteCookies, Is.Empty);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(dokument.RootElement.GetProperty("zugang").GetString(), Is.EqualTo("key"));
        Assert.That(dokument.RootElement.GetProperty("vorlieben").GetProperty("thema").GetString(), Is.EqualTo("system"));
    }

    [Test]
    public async Task Die_Felder_von_vorlieben_und_von_wer_sind_genau_die_vereinbarten()
    {
        await using var welt = await GegebenMiUndJbAsync();
        await welt.SetzeAsync(welt.Mi, "dunkel");

        foreach (var (cookie, bearer) in new (string?, string?)[] { (welt.Mi, null), (null, welt.KeyMi) })
        {
            using var dokument = JsonDocument.Parse((await welt.WerAsync(cookie, bearer)).Inhalt);
            var wurzel = dokument.RootElement.EnumerateObject().Select(feld => feld.Name).ToList();
            Assert.That(wurzel, Is.EquivalentTo(new[]
            {
                "anmeldename", "kuerzel", "darfSignalePflegen", "darfKuerzelAendern", "darfMenschenStilllegen", "darfBenutzerVerwalten", "zugang",
                "mussPasswortAendern", "vorlieben"
            }), "B9: heutige Schlüssel plus vorlieben");
            Assert.That(dokument.RootElement.GetProperty("vorlieben").EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "thema" }));
        }

        var gesetzt = await welt.SetzeAsync(welt.Mi, "hell");
        Assert.That(JsonDocument.Parse(gesetzt.Inhalt).RootElement.EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "thema" }));
        Assert.That(gesetzt.Inhalt.Length, Is.LessThan(1024), "F11");
    }

    [Test]
    public async Task Jeder_der_drei_Werte_geht_in_beide_Richtungen_und_der_gleiche_Wert_bleibt_eine_Zeile_und_zweimal_senden_ist_gleich()
    {
        await using var welt = await GegebenMiUndJbAsync();

        foreach (var wort in new[] { "dunkel", "system", "hell", "hell", "dunkel", "dunkel" })
        {
            IstSatz(await welt.SetzeAsync(welt.Mi, wort), wort);
            Assert.That(await welt.ThemaAsync(welt.Mi), Is.EqualTo(wort));
        }

        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(2), "E10/G7: keine zweite Zeile");
    }

    [Test]
    public async Task Ein_Benutzer_im_Pfad_in_der_Abfrage_oder_im_Kopf_waehlt_nie_einen_anderen_Benutzer()
    {
        await using var welt = await GegebenMiUndJbAsync();
        var jb = await welt.JbIdAsync();
        string[] pfade =
        [
            "/api/wer/vorlieben/jb", "/api/wer/jb/vorlieben", "/api/benutzer/jb/vorlieben", "/api/personen/jb/vorlieben", "/api/vorlieben/jb",
            $"/api/wer/vorlieben/{jb}", $"/api/benutzer/{jb}/vorlieben"
        ];
        foreach (var pfad in pfade)
        {
            var antwort = await welt.PatchAsync(welt.Mi, Koerper("dunkel"), pfad: pfad);
            Assert.That(antwort.Status, Is.AnyOf(404, 405), pfad);
        }

        Assert.That(await welt.ZustandAsync(), Is.EqualTo("1|mi=|jb=hell"), "B1: nichts geschrieben");

        foreach (var abfrage in new[] { "?benutzer=jb", $"?benutzerId={jb}", "?kuerzel=jb", $"?id={jb}", "?anmeldename=jb", $"?benutzer={jb}" })
        {
            IstSatz(await welt.PatchAsync(welt.Mi, Koerper("dunkel"), pfad: Pfad + abfrage), "dunkel");
            Assert.That(await welt.ThemaInDerDatenbankAsync("jb"), Is.EqualTo("hell"), "B2 " + abfrage);
            Assert.That(await welt.ThemaInDerDatenbankAsync("mi"), Is.EqualTo("dunkel"), "B2 " + abfrage);
            await welt.SetzeAsync(welt.Mi, "system");
        }

        foreach (var kopf in new[] { "X-Benutzer", "X-User-Id", "X-Forwarded-User", "X-Kuerzel", "Remote-User" })
        {
            IstSatz(await welt.PatchAsync(welt.Mi, Koerper("dunkel"), koepfe: [new(kopf, "jb")]), "dunkel");
            Assert.That(await welt.ThemaInDerDatenbankAsync("jb"), Is.EqualTo("hell"), "B4 " + kopf);
            await welt.SetzeAsync(welt.Mi, "system");
        }
    }

    [Test]
    public async Task Eine_Kennung_im_Koerper_wird_abgewiesen_ohne_Echo_und_ohne_Wirkung()
    {
        await using var welt = await GegebenMiUndJbAsync();
        var jb = await welt.JbIdAsync();
        string[] koerper =
        [
            $$"""{"thema":"dunkel","benutzerId":{{jb}}}""", """{"thema":"dunkel","kuerzel":"jb"}""", """{"thema":"dunkel","anmeldename":"jb"}""",
            $$"""{"thema":"dunkel","id":{{jb}}}""", $$$"""{"thema":"dunkel","benutzer":{"id":{{{jb}}}}}""", $$"""{"benutzerId":{{jb}}}""", """{"signaleOben":true}""",
            """{"thema":"dunkel","signaleOben":false}""", """{"signaleOben":1}"""
        ];
        foreach (var inhalt in koerper)
        {
            var vorher = await welt.ZustandAsync();

            var antwort = await welt.PatchAsync(welt.Mi, inhalt);

            IstFehler(antwort, 400, "anfrage.ungueltig");
            Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher), inhalt);
        }

        Assert.That(await Testumgebung.Datenbankleser.LiesIntAsync(welt.Verbindung,
            "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = N'Benutzervorliebe' AND COLUMN_NAME LIKE N'%Signal%'"), Is.Zero, "B10: keine Spalte");
    }

    [Test]
    public async Task Lesen_mit_fremder_Kennung_liefert_nur_die_eigenen_Werte_und_andere_Lesewege_gibt_es_nicht()
    {
        await using var welt = await GegebenMiUndJbAsync();
        await welt.SetzeAsync(welt.Mi, "dunkel");

        var jb = await welt.JbIdAsync();
        foreach (var zusatz in new[] { "?benutzer=jb", "?kuerzel=jb", $"?id={jb}" })
        {
            var antwort = await welt.WerAsync(welt.Mi, null, zusatz);
            Assert.That(antwort.Status, Is.EqualTo(200));
            Assert.That(JsonDocument.Parse(antwort.Inhalt).RootElement.GetProperty("vorlieben").GetProperty("thema").GetString(), Is.EqualTo("dunkel"), zusatz);
            Assert.That(antwort.Inhalt, Does.Not.Contain("hell"), "B5: nirgends das Thema von jb");
        }

        foreach (var pfad in new[] { "/api/wer/jb", "/api/wer/vorlieben", "/api/vorlieben", $"/api/vorlieben/{jb}", $"/api/benutzer/{jb}/vorlieben" })
        {
            foreach (var wer in new (string?, string?)[] { (welt.Mi, null), (null, welt.KeyMi) })
            {
                var antwort = await welt.PatchAsync(wer.Item1, null, bearer: wer.Item2, pfad: pfad, methode: "GET");
                Assert.That(antwort.Status, Is.AnyOf(404, 405, 403), pfad);
                Assert.That(antwort.Inhalt, Does.Not.Contain("\"thema\":\"hell\""), pfad);
            }
        }
    }

    [Test]
    public async Task Der_Superadmin_ist_kein_Sonderfall_er_aendert_nur_sich_und_kein_Koerperfeld_wirkt()
    {
        await using var welt = await GegebenMiUndJbAsync();
        await welt.SetzeAsync(welt.Mi, "system");

        IstSatz(await welt.SetzeAsync(welt.Superadmin, "dunkel"), "dunkel");
        IstSatz(await welt.PatchAsync(welt.Superadmin, Koerper("dunkel"), pfad: Pfad + "?benutzer=mi"), "dunkel");
        IstFehler(await welt.PatchAsync(welt.Superadmin, """{"thema":"hell","kuerzel":"mi"}"""), 400, "anfrage.ungueltig");

        Assert.That(await welt.ThemaInDerDatenbankAsync("mi"), Is.EqualTo("system"));
        Assert.That(await welt.ThemaInDerDatenbankAsync("superadmin"), Is.EqualTo("dunkel"));
        Assert.That(await welt.ThemaInDerDatenbankAsync("jb"), Is.EqualTo("hell"));
    }

    [Test]
    public async Task Nach_dem_Abmelden_von_mi_und_der_Anmeldung_von_jb_im_selben_Client_nennt_nichts_das_Thema_von_mi()
    {
        await using var welt = await GegebenMiUndJbAsync();
        await welt.SetzeAsync(welt.Mi, "dunkel");
        var abgemeldet = await welt.Instanz.WennSichEinClientAbmeldetAsync(welt.Mi);
        Assert.That(abgemeldet.Status, Is.AnyOf(204, 200));

        var neuAngemeldet = await welt.Instanz.WennSichEinClientAnmeldetAsync("jb", Testsprache.Benutzer.EigenesPasswort.PasswortVonJb);
        var cookie = SuperadminFestlegenCookie(neuAngemeldet);

        Assert.That(await welt.ThemaAsync(cookie), Is.EqualTo("hell"));
        Assert.That(await welt.WerAsync(cookie), Has.Property("Inhalt").Not.Contain("dunkel"));
    }

    [Test]
    public async Task Das_Lesen_liefert_no_store_ohne_Validierer_und_setzt_kein_Cookie_die_Antwort_von_PATCH_ebenso()
    {
        await using var welt = await GegebenMiUndJbAsync();

        var lesen = await welt.WerAsync(welt.Mi);
        var setzen = await welt.SetzeAsync(welt.Mi, "dunkel");

        foreach (var antwort in new[] { lesen, setzen })
        {
            Assert.That(antwort.Kopfzeilen, Does.Contain("cache-control: no-store"));
            Assert.That(antwort.Kopfzeilen.Select(zeile => zeile.Split(':')[0]), Does.Not.Contain("etag").And.Not.Contain("last-modified").And.Not.Contain("location")
                .And.Not.Contain("set-cookie").And.Not.Contain("vary"));
        }

        Assert.That(setzen.Kopfzeilen.Any(zeile => zeile.StartsWith("content-type: application/json", StringComparison.Ordinal)), Is.True);
    }

    private static string SuperadminFestlegenCookie(Apiantwort antwort) => Testsprache.Benutzer.SuperadminFestlegen.SitzungscookieAus(antwort)!;
}
