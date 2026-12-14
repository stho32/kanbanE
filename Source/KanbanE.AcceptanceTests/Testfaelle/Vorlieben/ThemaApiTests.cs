using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Vorlieben;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Vorlieben.ThemaJeBenutzer;

namespace KanbanE.AcceptanceTests.Testfaelle.Vorlieben;

// F0038 B0968/B0969 (R00099; Angriffsmatrix I0163 Kontrollpaar K1–K4, B, E9, E10, G7, H): Lesen und Setzen des eigenen Themas über die API.
[TestFixture, Category("Akzeptanz")]
public sealed class ThemaApiTests
{
    [Test]
    public async Task Wenn_zwei_ganze_Saetze_konkurrieren_dann_bleiben_sie_unvermischt()
    {
        await using var welt = await GegebenMiUndJbAsync();
        const string hell = """{"thema":"hell","tastenkuerzel":true}""";
        const string dunkel = """{"thema":"dunkel","tastenkuerzel":false}""";
        for (var lauf = 0; lauf < 50; lauf++)
        {
            var antworten = await Task.WhenAll(welt.PatchAsync(welt.Mi, hell), welt.PatchAsync(welt.MiZweite, dunkel));
            PruefeVorlieben(antworten[0], "hell", true);
            PruefeVorlieben(antworten[1], "dunkel", false);
            using var gelesen = JsonDocument.Parse((await welt.WerAsync(welt.Mi)).Inhalt);
            Assert.That(gelesen.RootElement.GetProperty("vorlieben").GetRawText(), Is.AnyOf(hell, dunkel));
        }
    }

    [Test]
    public async Task Wenn_nur_ein_Feld_wiederholt_geschrieben_wird_dann_bleibt_die_andere_Wahl_erhalten()
    {
        await using var welt = await GegebenMiUndJbAsync();
        const string aus = """{"tastenkuerzel":false}""";
        const string an = """{"tastenkuerzel":true}""";
        var themen = new[] { Koerper("hell"), Koerper("system") };
        var tasten = new[] { aus, an };
        async Task SchreibeAsync(string[] reihe, string einzeln)
        {
            var parallel = Enumerable.Range(0, 50).Select(i => welt.PatchAsync(welt.Mi, reihe[i % 2]));
            var antworten = await Task.WhenAll(parallel.Append(welt.PatchAsync(welt.MiZweite, einzeln)));
            Assert.That(antworten.Select(a => a.Status), Is.All.EqualTo(200));
        }
        for (var lauf = 0; lauf < 50; lauf++)
        {
            PruefeVorlieben(await welt.PatchAsync(welt.Mi, """{"thema":"dunkel","tastenkuerzel":true}"""), "dunkel", true);
            await SchreibeAsync(themen, aus);
            Assert.That((await welt.WerAsync(welt.Mi)).Inhalt, Does.Contain("\"tastenkuerzel\":false"));
            await SchreibeAsync(tasten, Koerper("dunkel"));
            Assert.That(await welt.ThemaAsync(welt.Mi), Is.EqualTo("dunkel"));
        }
        for (var i = 0; i < 1000; i++) PruefeVorlieben(await welt.PatchAsync(welt.Mi, aus), "dunkel", false);
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(2));
        PruefeVorlieben(await welt.WerAsync(welt.Jb), "hell", true, true);
    }

    [Test]
    public async Task Wenn_die_Tastenwahl_wechselt_dann_bleiben_Aufgaben_Kommentare_und_Keys_gleich_bedienbar()
    {
        await using var welt = await Testsprache.Aufgaben.AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await welt.MiAsync();
        var aufgaben = new AufgabeApi(welt.Instanz);
        var keys = new ApiKeyApi(welt.Instanz);
        foreach (var an in new[] { false, true })
        {
            var inhalt = JsonSerializer.Serialize(new { tastenkuerzel = an });
            PruefeVorlieben(await welt.Instanz.SendeAsync(new Apianfrage(HttpMethod.Patch, Pfad, inhalt, Json, mi)), "system", an);
            var neu = await aufgaben.LegeAnAsync(mi, "Wahl prüfen", "entwicklung");
            Assert.That(neu.Status, Is.EqualTo(201));
            using var dokument = JsonDocument.Parse(neu.Inhalt);
            var id = dokument.RootElement.GetProperty("id").GetGuid();
            var aendern = await aufgaben.RufeKennungMitMethodeAsync(HttpMethod.Patch, mi, id.ToString(), """{"titel":"Wahl geprüft"}""");
            Assert.That(aendern.Status, Is.EqualTo(200));
            Assert.That((await welt.WennEinClientKommentiertAsync(mi, id, """{"text":"Hinweis"}""")).Status, Is.EqualTo(201));
            var loeschen = await aufgaben.RufeKennungMitMethodeAsync(HttpMethod.Delete, mi, id.ToString());
            Assert.That(loeschen.Status, Is.EqualTo(405));
            Assert.That((await keys.LegeAnAsync("Wahl" + an, mi)).Status, Is.EqualTo(201));
        }
    }

    [Test]
    public async Task Wenn_erste_PATCH_konkurrieren_dann_bleibt_je_Benutzer_ein_ganzer_Satz()
    {
        await using var welt = await GegebenMiUndJbAsync();
        const string passwort = "frisch-passwort-0815";
        const string aus = """{"tastenkuerzel":false}""";
        const string an = """{"tastenkuerzel":true}""";
        for (var lauf = 0; lauf < 100; lauf++)
        {
            var name = $"w{lauf}";
            await welt.Instanz.LegeBenutzerAnAsync(name, passwort);
            async Task<string> SitzungAsync() => SuperadminFestlegenCookie(await welt.Instanz.WennSichEinClientAnmeldetAsync(name, passwort));
            var a = await SitzungAsync();
            var b = await SitzungAsync();
            var vorher = await welt.ZeilenAsync();
            var tor = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            async Task<Apiantwort> AendereAsync(string cookie, string rumpf)
            {
                await tor.Task;
                return await welt.PatchAsync(cookie, rumpf);
            }
            var erste = Koerper("dunkel");
            if (lauf >= 50) erste = an;
            var zweite = aus;
            if (lauf % 2 == 0) (erste, zweite) = (zweite, erste);
            var beide = Task.WhenAll(AendereAsync(a, erste), AendereAsync(b, zweite));
            tor.SetResult();
            var antworten = await beide;
            Assert.That(antworten.Select(x => x.Status), Is.All.EqualTo(200), name);
            Assert.That(await welt.ZeilenAsync(), Is.EqualTo(vorher + 1));
            var gelesen = await welt.WerAsync(a);
            if (lauf < 50) PruefeVorlieben(gelesen, "dunkel", false, true);
            else
            {
                using var json = JsonDocument.Parse(gelesen.Inhalt);
                var wert = json.RootElement.GetProperty("vorlieben").GetProperty("tastenkuerzel").GetBoolean();
                PruefeVorlieben(gelesen, "system", wert, true);
                Assert.That(antworten.Select(x => x.Inhalt), Is.EquivalentTo(new[] {
                    """{"thema":"system","tastenkuerzel":false}""", """{"thema":"system","tastenkuerzel":true}""" }));
            }
        }
    }

    [Test]
    public async Task Wenn_Typ_Form_oder_Wort_falsch_sind_dann_bleiben_beide_Saetze_und_das_Protokoll_frei_von_Fremdtext()
    {
        await using var welt = await GegebenMiUndJbAsync("Information");
        foreach (var leer in new[] { "{}", "[]", "null", """{"thema":null}""" })
        {
            IstFehler(await welt.PatchAsync(welt.Mi, leer), 400, "anfrage.ungueltig");
            Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
        }
        IstSatz(await welt.SetzeAsync(welt.Mi, "dunkel"), "dunkel");
        foreach (var (inhalt, grund) in UngueltigeAenderungen(await welt.JbIdAsync()))
        {
            IstFehler(await welt.PatchAsync(welt.Mi, inhalt), 400, grund);
            PruefeVorlieben(await welt.WerAsync(welt.Mi), "dunkel", true, true);
            PruefeVorlieben(await welt.WerAsync(welt.Jb), "hell", true, true);
            Assert.That(await welt.ZeilenAsync(), Is.EqualTo(2));
        }
        var protokoll = string.Join("\n", welt.Instanz.RoheDateizeilen().Concat(welt.Instanz.Konsolenausgabe()));
        Assert.That(protokoll, Does.Contain("vorlieben.abgewiesen").And.Not.Contain("onerror").And.Not.Contain("marke298"));
    }

    private static IEnumerable<(string, string)> UngueltigeAenderungen(int jb)
    {
        const string form = "anfrage.ungueltig";
        const string aus = "\"tastenkuerzel\":false";
        const string an = "\"tastenkuerzel\":true";
        const string dunkel = "\"thema\":\"dunkel\"";
        const string hell = "\"thema\":\"hell\"";
        foreach (var text in new[] { "true", "false", "TRUE", "False", "ja", "on", "1", "0", "", " true", "true ", "wahr", "marke298" })
            yield return (JsonSerializer.Serialize(new { tastenkuerzel = text }), form);
        foreach (var wert in new[] { "1", "0", "-1", "2", "1.0", "0.0", "1e0", "1.5e999", "1e309", "null", "[true]", "[]", "{}",
            "{\"wert\":true}", "{\"toString\":\"x\"}", "True", "TRUE", "tRue", "'true'", "yes", "truee", "tru", "true,", "-true", "+false" })
            yield return ("{\"tastenkuerzel\":" + wert + "}", form);
        foreach (var name in new[] { "Tastenkuerzel", "TASTENKUERZEL", "tastenkuerzel ", "tastenkürzel", "tastenkuerzel1", "tasten", "signaleOben",
            "__proto__", "constructor", "<img src=x onerror=\"window.__x=1\">", "Thema = 'x'--", "marke298" })
            yield return ("{" + JsonSerializer.Serialize(name) + ":false}", form);
        foreach (var paar in new[] { (aus, an), (aus, aus), (aus, "\"\\u0074astenkuerzel\":true"), (hell, dunkel), (hell + "," + dunkel, aus),
            (aus, "\"Tastenkuerzel\":true"), (aus, "\"x\":1"), (dunkel, "\"andere\":true"), (aus, "\"benutzerId\":" + jb), (aus, "\"kuerzel\":\"jb\""),
            (aus, "\"thema\":null"), (aus, "\"thema\":true"), (aus, "\"thema\":1"), (aus, "\"thema\":[\"dunkel\"]"),
            (dunkel, "\"tastenkuerzel\":1"), (dunkel, "\"tastenkuerzel\":\"false\""), (hell, "\"tastenkuerzel\":1"),
            ("\"thema\":\"x\"", "\"tastenkuerzel\":\"false\",\"y\":1") })
        {
            yield return ("{" + paar.Item1 + "," + paar.Item2 + "}", form);
            yield return ("{" + paar.Item2 + "," + paar.Item1 + "}", form);
        }
        yield return ("{" + aus + ",\"thema\":\"x\"}", "vorlieben.ungueltig");
        yield return ("{\"thema\":\"x\"," + aus + "}", "vorlieben.ungueltig");
        yield return ("{" + string.Join(',', Enumerable.Repeat(an, 700)) + "}", form);
        yield return ("{" + string.Join(',', Enumerable.Range(0, 1500).Select(i => $"\"a{i}\":1")) + "}", form);
    }

    [Test]
    public async Task Wenn_die_Tastenwahl_gueltig_ist_dann_gelten_Sitzung_Herkunft_und_Grenze_vor_der_Aenderung()
    {
        await using var welt = await GegebenMiUndJbAsync("Information");
        foreach (var (inhalt, thema) in new[] { ("""{"tastenkuerzel":false}""", "system"), ("""{"tastenkuerzel":false,"thema":"dunkel"}""", "dunkel") })
        {
            foreach (var rumpf in new[] { inhalt, "{", inhalt.PadRight(16385) })
            {
                foreach (var typ in new[] { Json, "text/plain" })
                {
                    IstFehler(await welt.PatchAsync(null, rumpf, typ, welt.KeyMi), 403, "anmeldung.sitzung-erforderlich");
                    IstFehler(await welt.PatchAsync(welt.Mi, rumpf, typ, welt.KeyMi), 403, "anmeldung.sitzung-erforderlich");
                    IstFehler(await welt.PatchAsync(null, rumpf, typ), 401, "anmeldung.erforderlich");
                }
            }
            Assert.That((await welt.PatchAsync(welt.Mi, inhalt, bearer: "Bearer falsch")).Status, Is.EqualTo(401));
            foreach (var ursprung in new[] { "null", "https://evil.example" })
                IstFehler(await welt.PatchAsync(welt.Mi, inhalt, herkunft: ursprung), 403, "herkunft.unzulaessig");
            foreach (var stelle in new[] { "cross-site", "same-site" })
                IstFehler(await welt.PatchAsync(welt.Mi, inhalt, herkunft: null, abrufStelle: stelle), 403, "herkunft.unzulaessig");
            IstFehler(await welt.PatchAsync(welt.Mi, inhalt, "text/plain"), 415, "anfrage.kein-json");
            foreach (var methode in new[] { "POST", "PUT" })
                Assert.That((await welt.PatchAsync(welt.Mi, inhalt, methode: methode, koepfe: [new("X-HTTP-Method-Override", "PATCH")])).Status, Is.AnyOf(404, 405));
            foreach (var teile in new[] { true, false })
                IstFehler(await welt.PatchAsync(welt.Mi, inhalt.PadRight(16385), gestueckelt: teile), 413, "anfrage.zu-gross");
            PruefeVorlieben(await welt.WerAsync(welt.Mi), "system", true, true);
            foreach (var teile in new[] { true, false })
            {
                var antwort = await welt.PatchAsync(welt.Mi, inhalt.PadRight(16384), gestueckelt: teile,
                    pfad: Pfad + "?benutzer=jb", koepfe: [new("X-Benutzer", "jb")]);
                Assert.That(antwort.GesetzteCookies, Is.Empty);
                Assert.That(antwort.Inhalt.Length, Is.LessThan(1024));
                PruefeVorlieben(antwort, thema, false);
                PruefeVorlieben(await welt.WerAsync(welt.Jb), "hell", true, true);
                PruefeVorlieben(await welt.PatchAsync(welt.Mi, "{\"\\u0074astenkuerzel\": \n true ,\"thema\":\"system\"}", pfad: Pfad + "?tastenkuerzel=false"), "system", true);
            }
        }
        PruefeVorlieben(await welt.PatchAsync(welt.Superadmin, """{"tastenkuerzel":false}"""), "system", false);
        PruefeVorlieben(await welt.WerAsync(welt.Mi), "system", true, true);
        PruefeVorlieben(await welt.WerAsync(welt.Jb), "hell", true, true);
        var log = string.Join("\n", welt.Instanz.RoheDateizeilen());
        Assert.That(log, Does.Contain("\"felder\":\"tastenkuerzel\"").And.Contain("\"felder\":\"thema,tastenkuerzel\""));
    }

    // I0254, KT1–KT6.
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
                "mussPasswortAendern", "vorlieben", "person", "ueberKey"
            }), "B9: heutige Schlüssel plus vorlieben");
            Assert.That(dokument.RootElement.GetProperty("vorlieben").EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "thema", "tastenkuerzel" }));
        }

        var gesetzt = await welt.SetzeAsync(welt.Mi, "hell");
        Assert.That(JsonDocument.Parse(gesetzt.Inhalt).RootElement.EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "thema", "tastenkuerzel" }));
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

        foreach (var antwort in new[] { lesen, setzen, await welt.PatchAsync(welt.Mi, """{"tastenkuerzel":false}""") })
        {
            Assert.That(antwort.Kopfzeilen, Does.Contain("cache-control: no-store"));
            Assert.That(antwort.Kopfzeilen.Any(k => k.StartsWith("content-type: application/json", StringComparison.Ordinal)), Is.True);
            Assert.That(antwort.Kopfzeilen.Select(zeile => zeile.Split(':')[0]), Does.Not.Contain("etag").And.Not.Contain("last-modified").And.Not.Contain("location")
                .And.Not.Contain("set-cookie").And.Not.Contain("vary"));
        }

        Assert.That(setzen.Kopfzeilen.Any(zeile => zeile.StartsWith("content-type: application/json", StringComparison.Ordinal)), Is.True);
    }

    private static string SuperadminFestlegenCookie(Apiantwort antwort) => Testsprache.Benutzer.SuperadminFestlegen.SitzungscookieAus(antwort)!;
}
