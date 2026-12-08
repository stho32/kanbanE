using System.Text;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testsprache.Vorlieben;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Playwright;
using static KanbanE.AcceptanceTests.Testsprache.Vorlieben.ThemaImBrowser;

namespace KanbanE.AcceptanceTests.Testfaelle.Vorlieben;

// F0038 B0970/B0971 (R00099; Angriffsmatrix I0163 I, K): der Gerätespiegel `kanbanE.anzeige` und das Startskript als Eingabe aus fremder Hand.
// Ein Browser, ein Testfall, eine Tabelle; je Fall roh gesetzt und neu geladen, geprüft wird das ganze Wurzelelement.
[TestFixture, Category("Akzeptanz"), Category("Browser")]
public sealed class ThemaStartBrowserTests
{
    private static string Mb(string kern) => kern + new string('x', 1_048_576);

    private static IEnumerable<TestCaseData> Spiegelfaelle()
    {
        yield return new TestCaseData("{\"thema\":\"dunkel\"}", "dark").SetName("I1 dunkel");
        yield return new TestCaseData("{\"thema\":\"hell\"}", "light").SetName("I1 hell");
        yield return new TestCaseData("{\"thema\":\"system\"}", null).SetName("I1 system");
        foreach (var roh in new[] { "", "{", "{\"thema\":", "undefined", "NaN", "[object Object]", "{'thema':'dunkel'}", "}{" })
        {
            yield return new TestCaseData(roh, null).SetName("I2/I3 kaputt: " + roh);
        }

        yield return new TestCaseData(new string('x', 1_048_576), null).SetName("I4 1 MB Text");
        yield return new TestCaseData("{\"thema\":\"" + new string('d', 1_048_576) + "\"}", null).SetName("I4 1 MB Wert");
        yield return new TestCaseData(new string('[', 10_000), null).SetName("I4 Tiefe 10000");
        yield return new TestCaseData("{" + string.Join(",", Enumerable.Range(0, 100_000).Select(n => $"\"k{n}\":1")) + "}", null).SetName("I4 100000 Schlüssel");
        yield return new TestCaseData("{\"thema\":\"dunkel\"}" + new string(' ', 300), null).SetName("I4 gültig, aber länger als die Obergrenze");
        foreach (var roh in new[] { "null", "\"dunkel\"", "123", "true", "[]", "[\"dunkel\"]", "[{\"thema\":\"dunkel\"}]", "{}", "{\"andere\":\"dunkel\"}" })
        {
            yield return new TestCaseData(roh, null).SetName("I5 Gestalt: " + roh);
        }

        foreach (var wert in new[] { "x", "Hell", "HELL", "Dunkel", "dark", "light", "", " dunkel", "dunkel ", "dunkel\\n", "dunkel\\u0000", "ｄｕｎｋｅｌ", new string('d', 10_000) })
        {
            yield return new TestCaseData("{\"thema\":\"" + wert + "\"}", null).SetName("I6/I10 Wert: " + wert[..Math.Min(12, wert.Length)]);
        }

        foreach (var wert in new[]
        {
            "dark\\\" onmouseover=\\\"window.__x=1", "dark\\\" style=\\\"background:url(//evil)", "<img src=x onerror=window.__x=1>", "dark\\\" onload=window.__x=1 \\\"",
            "javascript:window.__x=1", "dark;x"
        })
        {
            yield return new TestCaseData("{\"thema\":\"" + wert + "\"}", null).SetName("I7 Injektion: " + wert[..Math.Min(10, wert.Length)]);
        }

        foreach (var wert in new[] { "constructor", "toString", "valueOf", "hasOwnProperty", "__proto__", "__defineGetter__", "isPrototypeOf" })
        {
            yield return new TestCaseData("{\"thema\":\"" + wert + "\"}", null).SetName("I8 vererbt: " + wert);
        }

        yield return new TestCaseData("{\"__proto__\":{\"thema\":\"dunkel\"}}", null).SetName("I9 __proto__");
        yield return new TestCaseData("{\"constructor\":{\"prototype\":{\"thema\":\"dunkel\"}}}", null).SetName("I9 constructor");
    }

    [Test]
    public async Task Jeder_Wert_des_Spiegels_setzt_hoechstens_data_theme_am_Wurzelelement_und_nie_einen_Fehler()
    {
        await using var instanz = await GegebenMiUndJbOhneWahlAsync();
        await using var seite = await NeuerBrowserAsync(instanz);
        await seite.SpieleInitScriptAsync("window.__langeParses = 0; const ursprung = JSON.parse; JSON.parse = function (text, ...rest) { if (typeof text === 'string' && text.length > 1000) window.__langeParses++; return ursprung.call(this, text, ...rest); };");
        var befunde = new List<string>();

        foreach (var fall in Spiegelfaelle().Select(daten => (Roh: (string)daten.Arguments[0]!, Erwartet: (string?)daten.Arguments[1], Name: daten.TestName!)))
        {
            await seite.SetzeSpiegelRohAsync(fall.Roh);
            await seite.NeuLadenAsync();
            var erwartet = new List<string> { "lang=de" };
            var themaZahl = 0;
            if (fall.Erwartet is not null)
            {
                erwartet.Add("data-theme=" + fall.Erwartet);
                themaZahl = 1;
            }

            erwartet.Sort(StringComparer.Ordinal);
            var attribute = await seite.WurzelattributeAsync();
            var zugriff = new List<string>();
            if (!attribute.SequenceEqual(erwartet))
            {
                zugriff.Add($"Wurzel {string.Join(" ", attribute)} statt {string.Join(" ", erwartet)}");
            }

            if (await seite.ZaehleThemaAttributeAsync() != themaZahl)
            {
                zugriff.Add("data-theme an einem anderen Element");
            }

            if (await seite.FremdeMarkeAsync() is not null)
            {
                zugriff.Add("window.__x gesetzt");
            }

            if (await seite.ProtypIstVerschmutztAsync())
            {
                zugriff.Add("Objektprototyp verschmutzt");
            }

            if (zugriff.Count > 0)
            {
                befunde.Add($"{fall.Name}: {string.Join("; ", zugriff)}");
            }
        }

        Assert.That(seite.Konsolenfehler, Is.Empty, "kein Fehler in der Konsole");
        Assert.That(await seite.LangeJsonParsesAsync(), Is.Zero, "I4: JSON.parse sah nie einen langen Text, die Länge wird davor geprüft");
        Assert.That(befunde, Is.Empty, string.Join(Environment.NewLine, befunde));
    }

    [Test]
    public async Task Ist_der_Speicher_nicht_lesbar_oder_fehlt_dann_laeuft_alles_weiter_ohne_Attribut_und_ohne_Fehler()
    {
        await using var instanz = await GegebenMiUndJbOhneWahlAsync();
        string[] skripte =
        [
            "Storage.prototype.getItem = function () { throw new DOMException('gesperrt', 'SecurityError'); };",
            "Object.defineProperty(window, 'localStorage', { get() { throw new DOMException('gesperrt', 'SecurityError'); } });",
            "Object.defineProperty(window, 'localStorage', { get() { return null; } });"
        ];

        foreach (var skript in skripte)
        {
            await using var seite = await instanz.Instanz.StarteAnmeldeseiteAsync();
            await seite.SpieleInitScriptAsync(skript);
            await seite.OeffneAsync("/");

            Assert.That(await seite.WurzelattributeAsync(), Is.EqualTo(new[] { "lang=de" }), skript);
            Assert.That(await seite.ZustandAsync(), Is.EqualTo("anmelden"), "nachfolgende Skripte laufen");
            Assert.That(seite.Konsolenfehler, Is.Empty, skript);
        }
    }

    [Test]
    public async Task Ist_das_Schreiben_in_den_Speicher_voll_dann_wirkt_die_Wahl_trotzdem_und_nichts_Falsches_wird_gemeldet()
    {
        await using var instanz = await GegebenMiUndJbOhneWahlAsync();
        await using var seite = await instanz.Instanz.StarteAnmeldeseiteAsync();
        await seite.SpieleInitScriptAsync("Storage.prototype.setItem = function () { throw new DOMException('voll', 'QuotaExceededError'); };");
        await seite.OeffneAsync("/");
        await seite.MeldeAnAsync("mi", AnmeldenUndAbmelden.PasswortVonMi);
        await seite.OeffneAnzeigeAsync();

        await seite.WaehleThemaAsync("dunkel");

        Assert.That(await seite.DataThemeAsync(), Is.EqualTo("dark"));
        await WarteAufThemaInDerDatenbankAsync(instanz, "mi", "dunkel");
        Assert.That(await seite.MeldungImPanelIstSichtbarAsync(), Is.False);
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task Anwenden_mit_einem_Satz_der_nicht_zum_Vertrag_passt_aendert_weder_Attribut_noch_Spiegel()
    {
        await using var instanz = await GegebenMiUndJbOhneWahlAsync();
        await using var seite = await NeuerBrowserAngemeldetAsync(instanz, "mi", AnmeldenUndAbmelden.PasswortVonMi);
        await seite.OeffneAnzeigeAsync();
        await seite.WaehleThemaAsync("dunkel");
        await WarteAufThemaInDerDatenbankAsync(instanz, "mi", "dunkel");
        var vorher = (await seite.DataThemeAsync(), await seite.SpiegelAsync());
        string[] saetze =
        [
            "{ thema: 'x' }", "{ thema: 'dark\" onload=window.__x=1' }", "{ thema: null }", "{ thema: 'constructor' }", "null", "undefined", "{}", "{ vorlieben: null }",
            "'dunkel'", "[]", "{ thema: ['hell'] }", "JSON.parse('{\"thema\":\"hell\",\"thema\":\"x\"}')", "Object.create({ thema: 'hell' })"
        ];

        foreach (var satz in saetze)
        {
            await seite.WendeSatzAnAsync(satz);

            Assert.That((await seite.DataThemeAsync(), await seite.SpiegelAsync()), Is.EqualTo(vorher), satz);
            Assert.That(await seite.FremdeMarkeAsync(), Is.Null);
        }

        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task Das_Thema_haengt_nur_am_Wurzelelement_nie_an_einer_Klassenvorschau()
    {
        await using var instanz = await GegebenMiUndJbOhneWahlAsync();
        await using var seite = await NeuerBrowserAngemeldetAsync(instanz, "mi", AnmeldenUndAbmelden.PasswortVonMi);
        await seite.FuegeVorschauenEinAsync();
        await seite.OeffneAnzeigeAsync();

        await seite.WaehleThemaAsync("dunkel");
        await WarteAufThemaInDerDatenbankAsync(instanz, "mi", "dunkel");
        await seite.WaehleThemaAsync("hell");
        await WarteAufThemaInDerDatenbankAsync(instanz, "mi", "hell");
        await seite.WaehleThemaAsync("system");
        await WarteAufThemaInDerDatenbankAsync(instanz, "mi", "system");

        Assert.That(await seite.VorschauAttributeAsync(), Is.EqualTo(new[] { "light", "dark" }), "I14: die Vorschau zeigt beide Themen, unabhängig von der Wahl");
        Assert.That(await seite.DataThemeAsync(), Is.Null);
        Assert.That(await seite.ZaehleThemaAttributeAsync(), Is.EqualTo(2), "nur die beiden Vorschauen");
    }

    [Test]
    public async Task Das_storage_Ereignis_folgt_nur_dem_eigenen_Schluessel_mit_geprueften_Werten_und_sendet_nie()
    {
        await using var instanz = await GegebenMiUndJbOhneWahlAsync();
        await using var seite = await NeuerBrowserAngemeldetAsync(instanz, "mi", AnmeldenUndAbmelden.PasswortVonMi);
        await seite.LasseSicherungScheiternAsync(503);
        await seite.SendeStorageEreignisAsync("kanbanE.info.x", "{\"thema\":\"dunkel\"}");
        await seite.SendeStorageEreignisAsync(null, null);
        Assert.That(await seite.DataThemeAsync(), Is.Null, "I15: fremder Schlüssel und clear() ändern nichts");

        foreach (var neu in new string?[] { "{\"thema\":\"x\"}", "{\"thema\":\"constructor\"}", "{\"thema\":\"dark\\\" onload=window.__x=1\"}", "{", "null", null, new string('x', 1000) })
        {
            await seite.SendeStorageEreignisAsync("kanbanE.anzeige", neu);
            Assert.That(await seite.DataThemeAsync(), Is.Null, "I16 " + neu);
        }

        await seite.SendeStorageEreignisAsync("kanbanE.anzeige", "{\"thema\":\"dunkel\"}");
        Assert.That(await seite.DataThemeAsync(), Is.EqualTo("dark"), "ein gültiger Wert wird übernommen");
        Assert.That(seite.Vorliebenanfragen, Is.Zero, "G5/I16: aus einem Ereignis geht nie eine Sicherung hinaus");
        Assert.That(await seite.FremdeMarkeAsync(), Is.Null);
        Assert.That(seite.Konsolenfehler, Is.Empty);
    }

    [Test]
    public async Task Ein_spaetes_Lesen_mit_altem_Thema_ueberschreibt_keine_juengere_Wahl_bis_ihre_Sicherung_beantwortet_ist()
    {
        await using var instanz = await GegebenMiUndJbOhneWahlAsync();
        await using var seite = await NeuerBrowserAngemeldetAsync(instanz, "mi", AnmeldenUndAbmelden.PasswortVonMi);
        await seite.OeffneAnzeigeAsync();
        await seite.LasseSicherungScheiternAsync(200, 1500);
        await seite.WaehleThemaAsync("dunkel");

        await seite.WendeSatzAnAsync("{ thema: 'hell' }");

        Assert.That(await seite.DataThemeAsync(), Is.EqualTo("dark"), "G4: die jüngere lokale Wahl bleibt");
    }

    [Test]
    public async Task Die_Sitzung_endet_waehrend_des_Sicherns_dann_steht_die_Anmeldeseite_und_der_Spiegel_bleibt_ohne_Servertext()
    {
        await using var instanz = await GegebenMiUndJbOhneWahlAsync();
        await using var seite = await NeuerBrowserAngemeldetAsync(instanz, "mi", AnmeldenUndAbmelden.PasswortVonMi);
        await seite.OeffneAnzeigeAsync();
        await seite.LasseSicherungScheiternAsync(401);

        await seite.WaehleThemaAsync("dunkel");
        await Assertions.Expect(seite.AnmeldeformularLocator).ToBeVisibleAsync();

        Assert.That(await seite.SpiegelAsync(), Is.Not.Null);
        Assert.That(await seite.SichtbarerTextAsync(), Does.Not.Contain("onerror"));
        Assert.That(await seite.FremdeMarkeAsync(), Is.Null);
    }
}
