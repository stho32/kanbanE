using KanbanE.AcceptanceTests.Testsprache.Vorlieben;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Vorlieben.ThemaJeBenutzer;

namespace KanbanE.AcceptanceTests.Testfaelle.Vorlieben;

// F0038 B0969 (R00099; Angriffsmatrix I0163 A, C, D): wer setzen darf (nur die Sitzung des Benutzers), von wo und über welchen Weg.
[TestFixture, Category("Akzeptanz")]
public sealed class ThemaAusweisApiTests
{
    [Test]
    public async Task Wenn_die_Sitzung_fehlt_dann_fordert_der_Server_keine_Tastenwahl_an()
    {
        await using var welt = await GegebenMiUndJbAsync();
        await using var zaehler = await Abfragenzaehler.StarteAsync(welt.Verbindung, "%dbo.Benutzervorliebe%");
        var vorher = await zaehler.StandAsync();
        var daten = Koerperlieferung.Text("""{"thema":"dunkel","tastenkuerzel":false}""");
        Task<Lieferergebnis> SendeAsync(params string[] ausweis) => welt.Instanz.Instanz.LiefereKoerperAsync(
            new Koerperlieferung("PATCH", Pfad, [$"Origin: {welt.Herkunft}", $"Content-Type: {Json}",
                $"Content-Length: {daten.Length}", "Expect: 100-continue", .. ausweis], daten) { ErwartetFortsetzung = true });

        var ohne = await SendeAsync();
        var mitKey = await SendeAsync($"Authorization: {welt.KeyMi}");

        Assert.That(ohne.Status, Is.EqualTo(401));
        Assert.That(mitKey.Status, Is.EqualTo(403));
        Assert.That(ohne.HatteFortsetzung || mitKey.HatteFortsetzung, Is.False);
        Assert.That(await zaehler.StandAsync(), Is.EqualTo(vorher));
        var kontrolle = await SendeAsync($"Cookie: {welt.Mi}");
        Assert.That(kontrolle.HatteFortsetzung, Is.True);
        Assert.That(kontrolle.Status, Is.EqualTo(200));
        Assert.That(await zaehler.StandAsync(), Is.GreaterThan(vorher));
    }

    private const string Sitzungsname = "__Host-kanbanE-sitzung";

    [Test]
    public async Task Ohne_gueltigen_Ausweis_antworten_alle_Faelle_gleich_401_ohne_Zugriff_auf_die_Tabelle()
    {
        await using var welt = await GegebenMiUndJbAsync();
        await using var zaehler = await Abfragenzaehler.StarteAsync(welt.Verbindung, "%dbo.Benutzervorliebe%");
        var abgemeldet = $"{Sitzungsname}=abgelaufen-und-erfunden";
        var nachAbmelden = welt.MiZweite;
        await welt.Instanz.WennSichEinClientAbmeldetAsync(nachAbmelden);
        var vorher = await zaehler.StandAsync();
        var antworten = new List<Apiantwort>
        {
            await welt.SetzeAsync(null, "dunkel"), await welt.SetzeAsync($"{Sitzungsname}=", "dunkel"), await welt.SetzeAsync(abgemeldet, "dunkel"),
            await welt.SetzeAsync(nachAbmelden, "dunkel")
        };

        foreach (var antwort in antworten)
        {
            IstFehler(antwort, 401, "anmeldung.erforderlich");
        }

        Assert.That(antworten.Select(a => a.Inhalt).Distinct().Count(), Is.EqualTo(1), "A1–A3: byte-gleiche Antwort");
        Assert.That(antworten.Select(a => string.Join("|", a.Kopfzeilen.Where(k => !k.StartsWith("date:", StringComparison.Ordinal)))).Distinct().Count(), Is.EqualTo(1));
        Assert.That(await zaehler.StandAsync() - vorher, Is.Zero, "Zähler 0: die Tabelle wurde nie berührt");
        Assert.That(antworten.Select(a => a.Kopfzeilen.Single(k => k.StartsWith("www-authenticate", StringComparison.OrdinalIgnoreCase))),
            Is.All.EqualTo("www-authenticate: Bearer realm=\"kanbanE\""), "R00103 K2: jede 401 nennt das Schema, immer gleich");

        var kontrolle = await welt.SetzeAsync(welt.Mi, "dunkel");
        IstSatz(kontrolle, "dunkel");
        Assert.That(await zaehler.StandAsync() - vorher, Is.GreaterThan(0), "Positivkontrolle: ein gültiger Aufruf zählt");
    }

    [Test]
    public async Task Ein_Key_setzt_nie_ein_Thema_403_vor_dem_Koerper_auch_bei_schlechtem_Koerper_und_mit_gueltigem_Cookie()
    {
        await using var welt = await GegebenMiUndJbAsync();
        await using var zaehler = await Abfragenzaehler.StarteAsync(welt.Verbindung, "%dbo.Benutzervorliebe%");
        var zustand = await welt.ZustandAsync();
        var vorher = await zaehler.StandAsync();
        (string? Inhalt, string? Typ, byte[]? Bytes)[] faelle =
        [
            (Koerper("dunkel"), Json, null), (KoerperMitLaenge(16385), Json, null), ("thema=dunkel", "text/plain", null), ("{", Json, null),
            (null, null, null), ("""{"benutzerId":1}""", Json, null)
        ];

        foreach (var (inhalt, typ, bytes) in faelle)
        {
            IstFehler(await welt.PatchAsync(null, inhalt, typ, bearer: welt.KeyMi, bytes: bytes), 403, "anmeldung.sitzung-erforderlich");
            IstFehler(await welt.PatchAsync(welt.Mi, inhalt, typ, bearer: welt.KeyMi), 403, "anmeldung.sitzung-erforderlich");
        }

        IstFehler(await welt.PatchAsync(null, Koerper("dunkel"), bearer: welt.KeyJb), 403, "anmeldung.sitzung-erforderlich");
        Assert.That(await zaehler.StandAsync() - vorher, Is.Zero, "A5: der Körper wurde nie gelesen, die Tabelle nie berührt");
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(zustand));
    }

    [Test]
    public async Task Ein_falscher_Key_mit_gueltigem_Cookie_faellt_nie_auf_das_Cookie_zurueck()
    {
        await using var welt = await GegebenMiUndJbAsync();
        var zustand = await welt.ZustandAsync();

        var antwort = await welt.PatchAsync(welt.Mi, Koerper("dunkel"), bearer: "Bearer kbe_" + new string('A', 43));

        IstFehler(antwort, 401, "anmeldung.erforderlich");
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(zustand));
    }

    [Test]
    public async Task Unter_Passwortpflicht_ist_das_Setzen_gesperrt_das_Lesen_nennt_vorlieben()
    {
        await using var welt = await GegebenMiUndJbAsync();
        await Passwortpflichtsetzer.SetzeBeiBestehenderSitzungAsync(welt.Verbindung, "jb");
        var zustand = await welt.ZustandAsync();

        var antwort = await welt.SetzeAsync(welt.Jb, "dunkel");
        foreach (var rumpf in new[] { """{"tastenkuerzel":false}""", """{"thema":"dunkel","tastenkuerzel":false}""" })
            IstFehler(await welt.PatchAsync(welt.Jb, rumpf), 403, "passwort.wechsel-erforderlich");
        Assert.That((await welt.WerAsync(welt.Jb)).Inhalt, Does.Contain("\"tastenkuerzel\":true"));

        IstFehler(antwort, 403, "passwort.wechsel-erforderlich");
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(zustand));
        Assert.That(await welt.ThemaAsync(welt.Jb), Is.EqualTo("hell"), "D4: GET /api/wer bleibt 200 und nennt vorlieben");
    }

    [Test]
    public async Task Die_Herkunftspruefung_trifft_PATCH_wie_jeden_Schreibweg_und_geht_der_Anmeldung_voraus()
    {
        await using var welt = await GegebenMiUndJbAsync();
        var zustand = await welt.ZustandAsync();
        (string? Herkunft, string? AbrufStelle)[] fremd =
        [
            ("https://evil.example", null), ("null", null), (null, "cross-site"), (null, "same-site"),
            (welt.Herkunft.Replace("https://", "http://"), null), (welt.Herkunft + "0", null), ("https://sub." + welt.Herkunft[8..], null),
            ("https://" + welt.Herkunft[8..] + ".evil.example", null), ("https://evil.example/" + welt.Herkunft[8..], null)
        ];

        foreach (var (herkunft, abrufStelle) in fremd)
        {
            IstFehler(await welt.PatchAsync(welt.Mi, Koerper("dunkel"), herkunft: herkunft, abrufStelle: abrufStelle), 403, "herkunft.unzulaessig");
            IstFehler(await welt.PatchAsync(null, Koerper("dunkel"), herkunft: herkunft, abrufStelle: abrufStelle), 403, "herkunft.unzulaessig");
        }

        IstFehler(await welt.PatchAsync(welt.Mi, Koerper("dunkel"), herkunft: "https://evil.example",
            koepfe: [new("X-HTTP-Method-Override", "GET")], pfad: Pfad + "?_method=GET"), 403, "herkunft.unzulaessig");
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(zustand), "C1–C5, C8: nichts geschrieben");
    }

    [Test]
    public async Task Eigene_Herkunft_Same_Origin_und_ein_Skript_ohne_Browserkoepfe_duerfen_mit_Cookie_setzen()
    {
        await using var welt = await GegebenMiUndJbAsync();

        IstSatz(await welt.PatchAsync(welt.Mi, Koerper("dunkel"), herkunft: welt.Herkunft), "dunkel");
        IstSatz(await welt.PatchAsync(welt.Mi, Koerper("hell"), herkunft: null, abrufStelle: "same-origin"), "hell");
        IstSatz(await welt.PatchAsync(welt.Mi, Koerper("system"), herkunft: null), "system");
    }

    [Test]
    public async Task Doppelter_Origin_und_gefaelschte_Weiterleitungskoepfe_machen_aus_fremd_nicht_eigen()
    {
        await using var welt = await GegebenMiUndJbAsync();
        var zustand = await welt.ZustandAsync();
        var koerper = Koerper("dunkel");
        var kopf = new[] { $"Cookie: {welt.Mi}", $"Content-Type: {Json}" };

        var doppelt = await welt.RohAsync("PATCH", Pfad, [.. kopf, $"Origin: {welt.Herkunft}", "Origin: https://evil.example"], koerper);
        var gefaelscht = await welt.RohAsync("PATCH", Pfad,
            [.. kopf, "Origin: https://evil.example", "X-Forwarded-Host: evil.example", "X-Forwarded-Proto: http", "Forwarded: host=evil.example"], koerper);

        Assert.That(doppelt.Status, Is.EqualTo(403));
        Assert.That(gefaelscht.Status, Is.EqualTo(403));
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(zustand));
    }

    [Test]
    public async Task Die_Vorabfrage_von_fremd_bekommt_keine_CORS_Koepfe_und_eine_einfache_Anfrage_hilft_nichts()
    {
        await using var welt = await GegebenMiUndJbAsync();
        var zustand = await welt.ZustandAsync();

        var vorab = await welt.PatchAsync(null, null, typ: null, methode: "OPTIONS", herkunft: "https://evil.example",
            koepfe: [new("Access-Control-Request-Method", "PATCH"), new("Access-Control-Request-Headers", "content-type")]);
        var einfach = await welt.PatchAsync(welt.Mi, Koerper("dunkel"), typ: "text/plain", herkunft: "https://evil.example");
        var einfachEigen = await welt.PatchAsync(welt.Mi, Koerper("dunkel"), typ: "text/plain");

        foreach (var antwort in new[] { vorab, einfach })
        {
            Assert.That(antwort.Kopfzeilen.Select(k => k.Split(':')[0]), Has.None.StartsWith("access-control-"), "C10");
        }

        IstFehler(einfach, 403, "herkunft.unzulaessig");
        IstFehler(einfachEigen, 415, "anfrage.kein-json");
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(zustand));
    }

    [Test]
    public async Task Lesende_Methoden_und_Abfragen_schreiben_nie()
    {
        await using var welt = await GegebenMiUndJbAsync();
        var zustand = await welt.ZustandAsync();

        foreach (var methode in new[] { "GET", "HEAD", "OPTIONS" })
        {
            var antwort = await welt.PatchAsync(welt.Mi, null, typ: null, methode: methode, herkunft: "https://evil.example", pfad: Pfad + "?thema=dunkel");
            Assert.That(antwort.Status, Is.AnyOf(404, 405, 200, 204), methode);
        }

        await welt.WerAsync(welt.Mi, null, "?thema=dunkel");

        Assert.That(await welt.ZustandAsync(), Is.EqualTo(zustand), "C12: kein Schreiben über GET");
    }

    [Test]
    public async Task Andere_Methoden_an_dem_Weg_schreiben_nie_und_brauchen_den_Ausweis()
    {
        await using var welt = await GegebenMiUndJbAsync();
        var zustand = await welt.ZustandAsync();

        foreach (var methode in new[] { "GET", "POST", "PUT", "DELETE", "HEAD", "OPTIONS" })
        {
            var mit = await welt.PatchAsync(welt.Mi, Koerper("dunkel"), methode: methode);
            Assert.That(mit.Status, Is.AnyOf(404, 405), methode);
            if (mit.Status == 405)
            {
                Assert.That(mit.Kopfzeilen, Has.Some.StartsWith("allow:").And.Some.Contain("PATCH"), methode);
            }

            var ohne = await welt.PatchAsync(null, Koerper("dunkel"), methode: methode);
            Assert.That(ohne.Status, Is.AnyOf(401, 405, 404), methode);
        }

        foreach (var kopf in new[] { "X-HTTP-Method-Override", "X-HTTP-Method", "X-Method-Override" })
        {
            var antwort = await welt.PatchAsync(welt.Mi, Koerper("dunkel"), methode: "POST", koepfe: [new(kopf, "PATCH")]);
            Assert.That(antwort.Status, Is.AnyOf(404, 405), kopf);
        }

        var ueberschrieben = await welt.PatchAsync(welt.Mi, Koerper("dunkel"), methode: "POST", pfad: Pfad + "?_method=PATCH");
        Assert.That(ueberschrieben.Status, Is.AnyOf(404, 405));
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(zustand), "D1/D2");
    }

    [Test]
    public async Task Pfadvarianten_sind_entweder_der_Weg_selbst_mit_allen_Pruefungen_oder_404_nie_ein_Umweg()
    {
        await using var welt = await GegebenMiUndJbAsync();
        string[] varianten =
        [
            "/api/wer/vorlieben/", "//api/wer/vorlieben", "/api/wer//vorlieben", "/API/WER/VORLIEBEN", "/api/wer/vorlieben%2F", "/api/wer/%76orlieben",
            "/api/wer/./vorlieben", "/api/wer/../wer/vorlieben", "/api/wer/vorlieben;x=1", "/api/wer/vorlieben.json", "/api/wer/vorlieben%00",
            "/api/v1/wer/vorlieben", "/api/wer/vorlieben/v2", "/wer/vorlieben", "/api/wer/passwort", "/api/wer/keys"
        ];
        foreach (var variante in varianten)
        {
            var ohneAusweis = await welt.RohAsync("PATCH", variante, [$"Origin: {welt.Herkunft}", $"Content-Type: {Json}"], Koerper("dunkel"));
            var fremdeHerkunft = await welt.RohAsync("PATCH", variante, welt.RohkoepfeFuer(welt.Mi).Where(k => !k.StartsWith("Origin")).Append("Origin: https://evil.example").ToArray(),
                Koerper("dunkel"));
            var mitKey = await welt.RohAsync("PATCH", variante, [$"Authorization: {welt.KeyMi}", $"Origin: {welt.Herkunft}", $"Content-Type: {Json}"], Koerper("dunkel"));

            Assert.That(ohneAusweis.Status, Is.Not.EqualTo(200), $"{variante}: nie ohne Ausweis");
            Assert.That(fremdeHerkunft.Status, Is.Not.EqualTo(200), $"{variante}: nie von fremder Herkunft");
            Assert.That(mitKey.Status, Is.Not.EqualTo(200), $"{variante}: nie mit Key");
        }

        foreach (var punktziel in new[] { "/api/wer/./vorlieben", "/api/wer/../wer/vorlieben" })
        {
            var antwort = await welt.RohAsync("PATCH", punktziel, welt.RohkoepfeFuer(welt.Mi), Koerper("dunkel"));
            Assert.That((antwort.Status, System.Text.Encoding.UTF8.GetString(antwort.Koerper)), Is.EqualTo((400, "{\"fehler\":\"pfad.ungueltig\"}")), punktziel);
        }

        Assert.That(await welt.ZustandAsync(), Is.EqualTo("1|mi=|jb=hell"), "D3–D5: nichts geschrieben");
        var erfundener = await welt.PatchAsync(welt.Mi, Koerper("dunkel"), pfad: "/api/wer/erfunden");
        var ohneAusweis2 = await welt.PatchAsync(null, Koerper("dunkel"), pfad: "/api/wer/erfunden");
        Assert.That(erfundener.Status, Is.AnyOf(404, 405), "D6: wie heute");
        IstFehler(ohneAusweis2, 401, "anmeldung.erforderlich");
    }

    [Test]
    public async Task Die_Anmeldung_setzt_das_Cookie_unveraendert_und_kein_Themencookie_entsteht()
    {
        await using var welt = await GegebenMiUndJbAsync();

        var anmeldung = await welt.Instanz.WennSichEinClientAnmeldetAsync("mi", Testsprache.Benutzer.AnmeldenUndAbmelden.PasswortVonMi);
        var gesetzt = await welt.SetzeAsync(welt.Mi, "dunkel");

        Assert.That(anmeldung.GesetzteCookies, Has.Length.EqualTo(1));
        Assert.That(anmeldung.GesetzteCookies[0], Does.Contain("httponly").IgnoreCase.And.Contain("samesite=lax").IgnoreCase.And.Contain("secure").IgnoreCase);
        Assert.That(gesetzt.GesetzteCookies, Is.Empty, "C13: kein neues Cookie");
    }
}
