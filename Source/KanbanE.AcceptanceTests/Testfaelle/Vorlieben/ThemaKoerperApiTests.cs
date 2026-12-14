using System.Text;
using KanbanE.AcceptanceTests.Testsprache.Vorlieben;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Vorlieben.ThemaJeBenutzer;

namespace KanbanE.AcceptanceTests.Testfaelle.Vorlieben;

// F0038 B0969 (R00099; Angriffsmatrix I0163 E, F, G): Inhaltstyp, Form, Wert, Größe und Gleichzeitigkeit des Körpers.
[TestFixture, Category("Akzeptanz")]
public sealed class ThemaKoerperApiTests
{
    [Test]
    public async Task Wenn_die_Tastenwahl_abbricht_oder_die_Laenge_widerspruechlich_ist_dann_bleibt_der_Satz_unberuehrt()
    {
        await using var welt = await GegebenMiUndJbAsync();
        foreach (var rumpf in new[] { """{"tastenkuerzel":false}""", """{"thema":"dunkel","tastenkuerzel":false}""" })
        {
            var daten = Koerperlieferung.Text(rumpf);
            var kopf = welt.RohkoepfeFuer(welt.Mi, $"Content-Length: {daten.Length}");
            var abbruch = new Koerperlieferung("PATCH", Pfad, kopf, daten[..^1]) { Ende = Lieferende.Zuruecksetzen };
            var ende = await welt.Instanz.Instanz.LiefereKoerperAsync(abbruch);
            Assert.That(ende.Status, Is.Null.Or.AnyOf(400, 408, 413));
            var doppelt = await welt.Instanz.Instanz.LiefereKoerperAsync(new Koerperlieferung("PATCH", Pfad, [..kopf, "Content-Length: 10"], daten));
            Assert.That(doppelt.Status, Is.EqualTo(400));
            var wartet = await welt.Instanz.Instanz.LiefereKoerperAsync(abbruch with { Ende = Lieferende.AufAntwortWarten }, 30);
            Assert.That(wartet.Status, Is.Null.Or.EqualTo(408));
            var fremd = await welt.RohAsync("PATCH", Pfad, welt.RohkoepfeFuer(welt.Mi, "Origin: https://evil.example"), rumpf);
            Assert.That(fremd.Status, Is.EqualTo(403));
            foreach (var weg in new[] { Pfad + "/", "/" + Pfad, "/api/wer/%2e/vorlieben" })
            {
                var ohne = await welt.RohAsync("PATCH", weg, [$"Origin: {welt.Herkunft}", $"Content-Type: {Json}"], rumpf);
                Assert.That(ohne.Status, Is.AnyOf(400, 401, 403, 404, 405));
            }
            Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1));
            Assert.That(await welt.ThemaAsync(welt.Jb), Is.EqualTo("hell"));
        }
        Assert.That(welt.Instanz.Konsolenausgabe(), Has.None.Contain("anfrage.fehlgeschlagen"));
    }

    [Test]
    public async Task Wenn_die_Tastenwahl_gestueckelt_ist_dann_gilt_die_Grenze_auch_mit_zwei_Feldern()
    {
        await using var welt = await GegebenMiUndJbAsync();
        foreach (var rumpf in new[] { """{"tastenkuerzel":false}""", """{"thema":"dunkel","tastenkuerzel":false}""" })
        {
            foreach (var groesse in new[] { 1, 7, 16384 })
            {
                var teile = Enumerable.Repeat(groesse, 16384 / groesse).ToList();
                if (16384 % groesse != 0) teile.Add(16384 % groesse);
                var gross = await Liefere(welt, Zerstueckelt(rumpf.PadRight(16385), [.. teile, 1]));
                Assert.That(gross.Status, Is.EqualTo(413));
                Assert.That((await welt.WerAsync(welt.Mi)).Inhalt, Does.Contain("\"tastenkuerzel\":true"));
                var passend = await Liefere(welt, Zerstueckelt(rumpf.PadRight(16384), teile.ToArray()));
                Assert.That(passend.Status, Is.EqualTo(200));
                Assert.That((await welt.WerAsync(welt.Mi)).Inhalt, Does.Contain("\"tastenkuerzel\":false"));
                Assert.That((await welt.PatchAsync(welt.Mi, """{"tastenkuerzel":true}""")).Status, Is.EqualTo(200));
            }
        }
    }

    [TestCase(null), TestCase("text/plain"), TestCase("application/x-www-form-urlencoded"), TestCase("multipart/form-data"), TestCase("application/xml"),
     TestCase("application/json; charset=utf-16"), TestCase("application/jsonx"), TestCase("text/json")]
    public async Task Ein_falscher_Inhaltstyp_ist_415_ohne_Wirkung(string? typ)
    {
        await using var welt = await GegebenMiUndJbAsync();
        var zustand = await welt.ZustandAsync();

        var antwort = await welt.PatchAsync(welt.Mi, Koerper("dunkel"), typ);

        IstFehler(antwort, 415, "anfrage.kein-json");
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(zustand));
    }

    [TestCase("application/json"), TestCase("Application/JSON"), TestCase("application/json; charset=utf-8")]
    public async Task Die_Schreibweisen_des_Inhaltstyps_die_gelten_gehen_durch(string typ)
    {
        await using var welt = await GegebenMiUndJbAsync();

        IstSatz(await welt.PatchAsync(welt.Mi, Koerper("dunkel"), typ), "dunkel");
    }

    [Test]
    public async Task Formfehler_sind_400_anfrage_ungueltig_ohne_Echo_und_ohne_Wirkung()
    {
        await using var welt = await GegebenMiUndJbAsync();
        string[] koerper =
        [
            "", "   ", "{}", "[]", "null", "\"dunkel\"", "123", "true",
            "{", """{"thema":"dunkel" """, """{"thema":"dunkel"}}""", "{thema:\"dunkel\"}", "{'thema':'dunkel'}", """{"thema":"dunkel"} // x""", """{"thema":"dunkel",}""",
            "\uFEFF{\"thema\":\"dunkel\"}", "{\"thema\":\"dunkel\u0000\"", "{\"thema\":\"\\ud800\"}", string.Concat(Enumerable.Repeat("{\"a\":", 1000)),
            """{"andere":1}""", """{"thema":"dunkel","x":1}""", """{"Thema":"dunkel"}""", """{"THEMA":"dunkel"}""", """{"thema ":"dunkel"}""",
            """{"thema":"dunkel","__proto__":{}}""", """{"constructor":{}}""", """{"<img src=x onerror=window.__x=1>":"dunkel"}""",
            """{"thema":null}""", """{"thema":1}""", """{"thema":true}""", """{"thema":["dunkel"]}""", """{"thema":{"wert":"dunkel"}}""",
            """{"thema":{"toString":"x"}}""", """{"thema":1.5e999}""", """{"thema":"dunkel","thema":["x"]}""",
            """{"thema":"hell","thema":"dunkel"}""", """{"thema":"dunkel","thema":"x"}"""
        ];
        var zustand = await welt.ZustandAsync();

        foreach (var inhalt in koerper)
        {
            var antwort = await welt.PatchAsync(welt.Mi, inhalt);

            IstFehler(antwort, 400, "anfrage.ungueltig");
        }

        var ungueltigeBytes = await welt.PatchAsync(welt.Mi, null, bytes: [0x7B, 0x22, 0x74, 0xC3, 0x28, 0x22, 0x3A, 0x31, 0x7D]);
        IstFehler(ungueltigeBytes, 400, "anfrage.ungueltig");
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(zustand), "E2–E8: nichts geschrieben");
    }

    [Test]
    public async Task Der_kodierte_Feldname_thema_ist_der_Feldname_und_gueltig()
    {
        await using var welt = await GegebenMiUndJbAsync();

        IstSatz(await welt.PatchAsync(welt.Mi, "{\"\\u0074hema\":\"dunkel\"}"), "dunkel");
    }

    [Test]
    public async Task Marke_im_Feldnamen_steht_weder_in_der_Antwort_noch_im_Protokoll()
    {
        await using var welt = await GegebenMiUndJbAsync();
        const string Marke = "<img src=x onerror=\"window.__x=1\">";

        var feldname = await welt.PatchAsync(welt.Mi, "{\"" + Marke.Replace("\"", "\\\"") + "\":\"dunkel\"}");
        var wert = await welt.PatchAsync(welt.Mi, "{\"thema\":\"" + Marke.Replace("\"", "\\\"") + "\"}");

        IstFehler(feldname, 400, "anfrage.ungueltig");
        IstFehler(wert, 400, "vorlieben.ungueltig");
        Assert.That(feldname.Inhalt + wert.Inhalt, Does.Not.Contain("img"));
        await welt.Instanz.BeendeGeordnetAsync();
        Assert.That(string.Join("\n", welt.Instanz.RoheDateizeilen().Concat(welt.Instanz.Konsolenausgabe())), Does.Not.Contain("onerror"), "L1");
    }

    [Test]
    public async Task Ein_Wert_ausserhalb_der_drei_Woerter_ist_400_vorlieben_ungueltig_ohne_Kuerzen_Normalisieren_und_ohne_Wirkung()
    {
        await using var welt = await GegebenMiUndJbAsync();
        string[] werte =
        [
            "x", "Hell", "HELL", "Dunkel", "dark", "light", "auto", "", " dunkel", "dunkel ", "dunkel\n", "dunkel\u0000", "dünkel", "dunke1", "ｄｕｎｋｅｌ",
            "d\u0075\u0308nkel", "\u202edunkel", new string('x', 10_000), "<img src=x onerror=\"window.__x=1\">", "dunkel'; DROP TABLE dbo.Benutzer;--",
            "' OR 1=1--", "%00", "constructor", "__proto__"
        ];
        var zustand = await welt.ZustandAsync();

        foreach (var wert in werte)
        {
            var antwort = await welt.PatchAsync(welt.Mi, Koerper(wert));

            IstFehler(antwort, 400, "vorlieben.ungueltig");
        }

        Assert.That(await welt.ZustandAsync(), Is.EqualTo(zustand), "E5: Tabellen vorhanden, Thema unverändert");
        Assert.That(await welt.ThemaAsync(welt.Mi), Is.EqualTo("system"));
    }

    [Test]
    public async Task Ein_Koerper_von_16384_Byte_geht_durch_einer_von_16385_ist_413_mit_Content_Length_und_gestueckelt()
    {
        await using var welt = await GegebenMiUndJbAsync();

        foreach (var gestueckelt in new[] { false, true })
        {
            var zustand = await welt.ZustandAsync();
            IstFehler(await welt.PatchAsync(welt.Mi, KoerperMitLaenge(16385, "dunkel"), gestueckelt: gestueckelt), 413, "anfrage.zu-gross");
            Assert.That(await welt.ZustandAsync(), Is.EqualTo(zustand), $"F1/F3 gestückelt={gestueckelt}");
            IstSatz(await welt.PatchAsync(welt.Mi, KoerperMitLaenge(16384, "dunkel"), gestueckelt: gestueckelt), "dunkel");
            await welt.SetzeAsync(welt.Mi, "system");
        }
    }

    [Test]
    public async Task Zerstueckelte_Koerper_roh_Stuecke_von_1_7_und_16384_Byte_und_Stueckerweiterung_werden_nach_der_Grenze_beurteilt()
    {
        await using var welt = await GegebenMiUndJbAsync();
        var zustand = await welt.ZustandAsync();

        var klein = await Liefere(welt, Zerstueckelt(KoerperMitLaenge(16384, "dunkel"), 1, 7, 16376));
        var gross = await Liefere(welt, Zerstueckelt(KoerperMitLaenge(16385, "hell"), 16385));
        var erweitert = await Liefere(welt, Zerstueckelt(KoerperMitLaenge(16385, "hell"), 4000, 4000, 4000, 4385, ";ext=x"));

        Assert.That(klein.Status, Is.EqualTo(200), klein.RohAntwort);
        Assert.That(await welt.ThemaInDerDatenbankAsync("mi"), Is.EqualTo("dunkel"));
        Assert.That(gross.Status, Is.EqualTo(413), gross.RohAntwort);
        Assert.That(erweitert.Status, Is.EqualTo(413), erweitert.RohAntwort);
        Assert.That(await welt.ThemaInDerDatenbankAsync("jb"), Is.EqualTo("hell"));
        Assert.That(zustand, Does.Contain("jb=hell"));
    }

    [Test]
    public async Task Ein_endloser_gestueckelter_Strom_wird_nach_der_Grenze_abgebrochen_ohne_den_Rest_zu_puffern()
    {
        await using var welt = await GegebenMiUndJbAsync();
        var gesendet = Koerper("dunkel") + new string(' ', 10 * 1024 * 1024);

        var antwort = await Liefere(welt, Zerstueckelt(gesendet, 65_536));

        Assert.That(antwort.Status, Is.EqualTo(413).Or.Null, antwort.RohAntwort);
        Assert.That(await welt.ThemaInDerDatenbankAsync("mi"), Is.Null);
        Assert.That(await welt.ThemaAsync(welt.Jb), Is.EqualTo("hell"), "danach antwortet der Server jb normal");
    }

    [Test]
    public async Task Eine_angekuendigte_Laenge_ueber_der_Grenze_ist_sofort_413_ohne_den_Koerper_abzuwarten()
    {
        await using var welt = await GegebenMiUndJbAsync();
        var kopf = welt.RohkoepfeFuer(welt.Mi, "Content-Length: 16385");
        var uhr = System.Diagnostics.Stopwatch.StartNew();

        var antwort = await welt.Instanz.Instanz.SendeNurKopfAsync(Pfad, welt.Mi, 16385, "PATCH");

        Assert.That(uhr.Elapsed, Is.LessThan(TimeSpan.FromSeconds(5)), "413 sofort, kein Warten bis zur Mindestrate");
        Assert.That(antwort, Does.Contain("413"));
        Assert.That(kopf, Is.Not.Empty);
    }

    [Test]
    public async Task Fuenfzig_gleichzeitige_Anfragen_mit_16384_Byte_enden_mit_einer_Zeile_fuer_mi()
    {
        await using var welt = await GegebenMiUndJbAsync();

        var antworten = await Task.WhenAll(Enumerable.Range(0, 50).Select(nummer =>
            welt.PatchAsync(welt.Mi, KoerperMitLaenge(16384, new[] { "hell", "dunkel", "system" }[nummer % 3]))));

        Assert.That(antworten.Select(a => a.Status), Has.All.AnyOf(200, 429, 503), "F10");
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(2), "mi und jb je eine Zeile");
        Assert.That(await welt.ThemaInDerDatenbankAsync("mi"), Is.AnyOf("hell", "dunkel", "system"));
    }

    [Test]
    public async Task Zwei_erste_Schreibvorgaenge_gleichzeitig_gelingen_beide_mit_einer_Zeile_zwanzigmal()
    {
        await using var welt = await GegebenMiUndJbAsync();
        for (var lauf = 0; lauf < 20; lauf++)
        {
            var frisch = await welt.Instanz.GegebenMiIstAngemeldetAsync();
            var frischerBenutzer = $"b{lauf}";
            await welt.Instanz.LegeBenutzerAnAsync(frischerBenutzer, "frisch-passwort-0815");
            var anmeldung = await welt.Instanz.WennSichEinClientAnmeldetAsync(frischerBenutzer, "frisch-passwort-0815");
            var sitzungA = Testsprache.Benutzer.SuperadminFestlegen.SitzungscookieAus(anmeldung)!;
            var sitzungB = Testsprache.Benutzer.SuperadminFestlegen.SitzungscookieAus(
                await welt.Instanz.WennSichEinClientAnmeldetAsync(frischerBenutzer, "frisch-passwort-0815"))!;
            var vorher = await welt.ZeilenAsync();

            var antworten = await Task.WhenAll(welt.SetzeAsync(sitzungA, "hell"), welt.SetzeAsync(sitzungB, "dunkel"));

            Assert.That(antworten.Select(a => a.Status), Is.All.EqualTo(200), $"Lauf {lauf}: {antworten[0].Inhalt} {antworten[1].Inhalt}");
            Assert.That(await welt.ZeilenAsync(), Is.EqualTo(vorher + 1), $"Lauf {lauf}: genau eine Zeile");
            Assert.That(await welt.ThemaInDerDatenbankAsync(frischerBenutzer), Is.AnyOf("hell", "dunkel"));
            Assert.That(frisch, Is.Not.Empty);
        }
    }

    [Test]
    public async Task Antwort_nach_dem_Abbruch_des_Clients_hinterlaesst_keine_Zeile_und_keinen_Fehler()
    {
        await using var welt = await GegebenMiUndJbAsync();

        var abgebrochen = await welt.Instanz.Instanz.LiefereKoerperAsync(new Koerperlieferung("PATCH", Pfad, welt.RohkoepfeFuer(welt.Mi, "Content-Length: 100"),
            Encoding.UTF8.GetBytes("{\"thema\":\"du")) { Ende = Lieferende.Zuruecksetzen });

        Assert.That(abgebrochen.Status, Is.Null.Or.AnyOf(400, 408, 413));
        Assert.That(await welt.ThemaInDerDatenbankAsync("mi"), Is.Null);
        Assert.That(await welt.ThemaAsync(welt.Mi), Is.EqualTo("system"));
        Assert.That(welt.Instanz.Konsolenausgabe().Count(zeile => zeile.Contains("anfrage.fehlgeschlagen")), Is.Zero, "kein 500 im Protokoll");
    }

    private static Task<Lieferergebnis> Liefere(ThemaJeBenutzer welt, byte[] rumpf) =>
        welt.Instanz.Instanz.LiefereKoerperAsync(new Koerperlieferung("PATCH", Pfad, welt.RohkoepfeFuer(welt.Mi, "Transfer-Encoding: chunked"), rumpf), 60);

    private static byte[] Zerstueckelt(string inhalt, params int[] groessen) => Zerstueckelt(inhalt, groessen, "");

    private static byte[] Zerstueckelt(string inhalt, int g1, int g2, int g3, int g4, string erweiterung) => Zerstueckelt(inhalt, [g1, g2, g3, g4], erweiterung);

    // Die Bytes eines gestückelten Rumpfes samt Rahmen: Stückgrößen der Reihe nach, der Rest in Stücken der letzten Größe.
    private static byte[] Zerstueckelt(string inhalt, int[] groessen, string erweiterung)
    {
        var nutzdaten = Encoding.UTF8.GetBytes(inhalt);
        var ausgabe = new List<byte>();
        var position = 0;
        var nummer = 0;
        while (position < nutzdaten.Length)
        {
            var groesse = groessen[Math.Min(nummer, groessen.Length - 1)];
            var laenge = Math.Min(groesse, nutzdaten.Length - position);
            ausgabe.AddRange(Encoding.ASCII.GetBytes($"{laenge:x}{erweiterung}\r\n"));
            ausgabe.AddRange(nutzdaten.AsSpan(position, laenge).ToArray());
            ausgabe.AddRange("\r\n"u8.ToArray());
            position += laenge;
            nummer++;
        }

        ausgabe.AddRange(Encoding.ASCII.GetBytes("0\r\n\r\n"));
        return [.. ausgabe];
    }
}
