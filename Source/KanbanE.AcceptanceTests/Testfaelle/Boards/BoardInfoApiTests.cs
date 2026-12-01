using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
public sealed class BoardInfoApiTests
{
    [Test]
    public async Task Wenn_ein_Bearbeiter_Info_setzt_dann_liest_ein_Eingeladener_den_gespeicherten_Stand()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await board.GegebenJbHatAufEntwicklungDieStufeAsync(1);
        var mi = await board.MiAsync();
        var jb = await board.JbAsync();
        var leer = await board.WennInfoGelesenWirdAsync(jb);
        Assert.That(leer.Status, Is.EqualTo(200), leer.Inhalt);
        Assert.That(leer.Kopfzeilen, Does.Contain("cache-control: no-store"));
        Assert.That(leer.Kopfzeilen, Does.Contain("x-content-type-options: nosniff"));
        Assert.That(leer.Kopfzeilen, Has.Some.StartWith("content-security-policy: ").And.Some.Contains("frame-ancestors 'none'"));
        using var leererStand = JsonDocument.Parse(leer.Inhalt);
        Assert.That(leererStand.RootElement.GetProperty("version").GetInt32(), Is.Zero);
        Assert.That(leererStand.RootElement.GetProperty("text").GetString(), Is.Empty);
        Assert.That(leererStand.RootElement.GetProperty("geaendertAm").ValueKind, Is.EqualTo(JsonValueKind.Null));
        Assert.That(leererStand.RootElement.GetProperty("geaendertVon").ValueKind, Is.EqualTo(JsonValueKind.Null));

        var abgewiesen = await board.WennInfoGesetztWirdAsync(jb, """{"text":"Nicht erlaubt"}""");
        AufgabeAnlegen.DannWurdeAbgewiesen(abgewiesen, 403, "recht.fehlt");
        var gesetzt = await board.WennInfoGesetztWirdAsync(mi, """{"text":"# Limits","version":0}""");
        Assert.That(gesetzt.Status, Is.EqualTo(200), gesetzt.Inhalt);
        using var stand = JsonDocument.Parse(gesetzt.Inhalt);
        Assert.That(stand.RootElement.GetProperty("version").GetInt32(), Is.EqualTo(1));
        Assert.That(stand.RootElement.GetProperty("text").GetString(), Is.EqualTo("# Limits"));
        Assert.That(stand.RootElement.GetProperty("geaendertVon").GetProperty("kuerzel").GetString(), Is.EqualTo("mi"));
        Assert.That(stand.RootElement.GetProperty("geaendertAm").GetDateTimeOffset(), Is.GreaterThan(DateTimeOffset.UnixEpoch));
        var nachgelesen = await board.WennInfoGelesenWirdAsync(jb);
        Assert.That(nachgelesen.Status, Is.EqualTo(200));
        Assert.That(nachgelesen.Inhalt, Is.EqualTo(gesetzt.Inhalt));
    }

    [Test]
    public async Task Wenn_ein_Board_nicht_sichtbar_ist_dann_lassen_sich_fehlend_und_fremd_nicht_unterscheiden()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var jb = await board.JbAsync();
        var unsichtbar = await board.WennInfoGelesenWirdAsync(jb);
        var unbekannt = await board.WennInfoGelesenWirdAsync(jb, "gibtsnicht");
        AufgabeAnlegen.DannWurdeAbgewiesen(unsichtbar, 404, "board.nicht-gefunden");
        Assert.That(unbekannt.Status, Is.EqualTo(unsichtbar.Status));
        Assert.That(unbekannt.Inhalt, Is.EqualTo(unsichtbar.Inhalt));
        var gesetzt = await board.WennInfoGesetztWirdAsync(jb, """{"text":"Nicht erlaubt"}""");
        Assert.That(gesetzt.Status, Is.EqualTo(unsichtbar.Status));
        Assert.That(gesetzt.Inhalt, Is.EqualTo(unsichtbar.Inhalt));
        AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennInfoGelesenWirdAsync(null), 401, "anmeldung.erforderlich");
    }

    [Test]
    public async Task Wenn_Form_und_Groesse_nicht_stimmen_dann_wird_erst_der_gueltige_Text_gespeichert()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await board.MiAsync();
        foreach (var (rumpf, grund) in new[]
        {
            ("""{"text":null}""", "info.text-ungueltig"),
            ("""{}""", "info.text-ungueltig"),
            ("""{"text":123}""", "info.text-ungueltig"),
            ("""{"text":[]}""", "info.text-ungueltig"),
            ("""{"text":{}}""", "info.text-ungueltig"),
            ("""{"text":"\u0000"}""", "info.text-ungueltig"),
            ("""{"text":"\ud83d"}""", "info.text-ungueltig"),
            ("""{"text":"\udc00"}""", "info.text-ungueltig"),
            ("""{"text":"\ude00\ud83d"}""", "info.text-ungueltig"),
            ("""[]""", "anfrage.ungueltig"),
            ("\"x\"", "anfrage.ungueltig"),
            ("""{"text":"x","version":null}""", "info.version-ungueltig"),
            ("""{"text":"x","version":-1}""", "info.version-ungueltig"),
            ("""{"text":"x","version":"1"}""", "info.version-ungueltig"),
            ("""{"text":"x","version":1.5}""", "info.version-ungueltig"),
            ("""{"text":"x","version":1e3}""", "info.version-ungueltig"),
            ("""{"text":"x","version":true}""", "info.version-ungueltig"),
            ("""{"text":"x","version":2147483648}""", "info.version-ungueltig"),
            ("""{"text":"x","version":1e400}""", "info.version-ungueltig"),
            ("""{"text":"x","version":{}}""", "info.version-ungueltig"),
            ("""{"text":"x","tiefe":""" + new string('[', 1_000) + "0" + new string(']', 1_000) + "}", "anfrage.ungueltig"),
            (JsonSerializer.Serialize(new { text = new string('ä', 10_001) }), "info.text-zu-lang"),
            (JsonSerializer.Serialize(new { text = string.Concat(Enumerable.Repeat("😀", 10_001)) }), "info.text-zu-lang"),
            (JsonSerializer.Serialize(new { text = string.Concat(Enumerable.Repeat("\r\n", 10_001)) }), "info.text-zu-lang")
        })
        {
            var antwort = await board.WennInfoGesetztWirdAsync(mi, rumpf);
            AufgabeAnlegen.DannWurdeAbgewiesen(antwort, 400, grund);
        }

        var uebergross = await board.WennInfoGesetztWirdAsync(mi, new string(' ', 131_073));
        AufgabeAnlegen.DannWurdeAbgewiesen(uebergross, 413, "anfrage.zu-gross");
        var zuVieleStuecke = await board.WennInfoGesetztWirdAsync(mi, new string(' ', 1024 * 1024), gestueckelt: true);
        AufgabeAnlegen.DannWurdeAbgewiesen(zuVieleStuecke, 413, "anfrage.zu-gross");
        var gepruefterText = string.Concat(Enumerable.Repeat("\\ud83d\\ude00", 10_000));
        var gesetzt = await board.WennInfoGesetztWirdAsync(mi, $$"""{"text":"{{gepruefterText}}"}""", gestueckelt: true);
        Assert.That(gesetzt.Status, Is.EqualTo(200), gesetzt.Inhalt);
        using var stand = JsonDocument.Parse(gesetzt.Inhalt);
        Assert.That(stand.RootElement.GetProperty("text").GetString(), Is.EqualTo(string.Concat(Enumerable.Repeat("😀", 10_000))));
    }

    [Test]
    public async Task Wenn_nur_der_Bearbeiter_ein_Board_sieht_dann_bleiben_Abweisung_und_gespeicherte_Person_unverfaelscht()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await board.GegebenJbHatAufEntwicklungDieStufeAsync(2);
        var jb = await board.JbAsync();
        var personal = await board.GegebenMiHatBoardAngelegtAsync("Personal");
        var unberechtigt = await board.WennInfoGesetztWirdAsync(jb, """{"text":"Fremder Text"}""", personal);
        var unbekannt = await board.WennInfoGesetztWirdAsync(jb, """{"text":"Fremder Text"}""", "gibtsnicht");
        Assert.That(unberechtigt.Status, Is.EqualTo(404));
        Assert.That(unberechtigt.Inhalt, Is.EqualTo(unbekannt.Inhalt));
        Assert.That(OhneDatum(unberechtigt.Kopfzeilen), Is.EqualTo(OhneDatum(unbekannt.Kopfzeilen)));

        var gesetzt = await board.WennInfoGesetztWirdAsync(jb, """
            {"text":"Erste Fassung","text":"Tatsächliche Fassung","geaendertVon":{"kuerzel":"mi"},"geaendertAm":"2020-01-01T00:00:00Z","boardId":2,"benutzerId":1,"personId":9}
            """);
        Assert.That(gesetzt.Status, Is.EqualTo(200), gesetzt.Inhalt);
        using var stand = JsonDocument.Parse(gesetzt.Inhalt);
        Assert.That(stand.RootElement.GetProperty("text").GetString(), Is.EqualTo("Tatsächliche Fassung"));
        Assert.That(stand.RootElement.GetProperty("geaendertVon").GetProperty("kuerzel").GetString(), Is.EqualTo("jb"));
        Assert.That(stand.RootElement.GetProperty("geaendertAm").GetDateTimeOffset().Year, Is.Not.EqualTo(2020));
        var personalInfo = await board.WennInfoGelesenWirdAsync(board.Superadmin, personal);
        using var leer = JsonDocument.Parse(personalInfo.Inhalt);
        Assert.That(leer.RootElement.GetProperty("version").GetInt32(), Is.Zero);
    }

    private static string[] OhneDatum(string[] kopfzeilen) =>
        kopfzeilen.Where(kopf => !kopf.StartsWith("date:", StringComparison.OrdinalIgnoreCase)).ToArray();

    [Test]
    public async Task Wenn_eine_alte_Version_gesendet_wird_dann_fehlt_der_Text_in_der_409_Antwort_und_im_Protokoll()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await board.MiAsync();
        const string marke = "ZEBRA7Q";
        var erster = await board.WennInfoGesetztWirdAsync(mi, JsonSerializer.Serialize(new { text = marke, version = 0 }));
        Assert.That(erster.Status, Is.EqualTo(200), erster.Inhalt);
        using var kontrollfrist = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        Apiantwort veraltet;
        do
        {
            veraltet = await board.WennInfoGesetztWirdAsync(mi, """{"text":"Andere Fassung","version":0}""");
            if (veraltet.Status != 503) break;
            Assert.That(veraltet.Kopfzeilen, Does.Contain("retry-after: 1"));
            await Task.Delay(TimeSpan.FromSeconds(1), kontrollfrist.Token);
        } while (true);

        AufgabeAnlegen.DannWurdeAbgewiesen(veraltet, 409, "info.veraltet");
        Assert.That(veraltet.Inhalt, Is.EqualTo("""{"fehler":"info.veraltet"}"""));
        Assert.That((await board.WennInfoGelesenWirdAsync(mi)).Inhalt, Is.EqualTo(erster.Inhalt));
        Assert.That(await board.ProtokollEnthaeltAsync(zeile => zeile.Ereignis == "board.info-abgewiesen" && zeile.Text("grund") == "info.veraltet"), Is.True);
        var konsole = board.Konsolenprotokoll();
        var erfolg = konsole.Single(zeile => zeile.Ereignis == "board.info-gesetzt");
        Assert.That(erfolg.Zahl("laenge"), Is.EqualTo(marke.Length));
        Assert.That(konsole.Concat(board.Dateiprotokoll()).Select(zeile => zeile.Roh), Is.All.Not.Contain(marke));
    }

    [Test]
    public async Task Wenn_ein_Text_genau_zehntausend_Codepunkte_hat_dann_wird_er_ohne_kuerzen_normalisiert()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await board.MiAsync();
        var personal = await board.GegebenMiHatBoardAngelegtAsync("Personal");
        foreach (var (slug, text, erwartet) in new[]
        {
            (AufgabeAnlegen.Board, new string('ä', 10_000), new string('ä', 10_000)),
            (personal, string.Concat(Enumerable.Repeat("\r\n", 10_000)), new string('\n', 10_000))
        })
        {
            var gesetzt = await board.WennInfoGesetztWirdAsync(mi, JsonSerializer.Serialize(new { text }), slug);
            Assert.That(gesetzt.Status, Is.EqualTo(200), gesetzt.Inhalt);
            var gelesen = await board.WennInfoGelesenWirdAsync(mi, slug);
            using var stand = JsonDocument.Parse(gelesen.Inhalt);
            Assert.That(stand.RootElement.GetProperty("text").GetString(), Is.EqualTo(erwartet));
        }
    }

    [Test]
    public async Task Wenn_die_Herkunft_fremd_oder_der_Inhaltstyp_falsch_ist_dann_bleibt_der_Schreibtakt_frei()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await board.MiAsync();
        const string text = """{"text":"Wolken und Zahlen"}""";
        foreach (var herkunft in new[] { "https://fremd.example", "null", "https://127.0.0.1:12345", "http://127.0.0.1" })
        {
            var fremd = await board.WennInfoGesetztWirdAsync(mi, text, herkunft: herkunft);
            AufgabeAnlegen.DannWurdeAbgewiesen(fremd, 403, "herkunft.unzulaessig");
        }

        foreach (var abrufstelle in new[] { "cross-site", "same-site" })
        {
            var fremd = await board.WennInfoGesetztWirdAsync(mi, text, abrufstelle: abrufstelle);
            AufgabeAnlegen.DannWurdeAbgewiesen(fremd, 403, "herkunft.unzulaessig");
        }

        foreach (var typ in new[] { null, "application/jsonx", "text/plain", "application/json; charset=utf-16" })
        {
            var falscherTyp = await board.WennInfoGesetztWirdAsync(mi, text, inhaltstyp: typ);
            AufgabeAnlegen.DannWurdeAbgewiesen(falscherTyp, 415, "anfrage.kein-json");
        }

        var gesetzt = await board.WennInfoGesetztWirdAsync(mi, text);
        Assert.That(gesetzt.Status, Is.EqualTo(200), gesetzt.Inhalt);
        using var stand = JsonDocument.Parse(gesetzt.Inhalt);
        Assert.That(stand.RootElement.GetProperty("version").GetInt32(), Is.EqualTo(1));
        var gebremst = await board.WennInfoGesetztWirdAsync(mi, """{"text":"Zu früh","version":0}""");
        AufgabeAnlegen.DannWurdeAbgewiesen(gebremst, 503, "info.zu-schnell");
        Assert.That(gebremst.Kopfzeilen, Does.Contain("retry-after: 1"));
    }

    [Test]
    public async Task Wenn_ein_sichtbares_Board_abweist_dann_nennt_die_Zeile_die_Board_Id_und_nie_den_Slug()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await board.GegebenJbHatAufEntwicklungDieStufeAsync(1);
        var boardId = await board.BoardIdAsync(AufgabeAnlegen.Board);
        var mi = await board.MiAsync();
        var jb = await board.JbAsync();

        AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennInfoGesetztWirdAsync(jb, """{"text":"Nicht erlaubt"}"""), 403, "recht.fehlt");
        Assert.That((await board.WennInfoGesetztWirdAsync(mi, """{"text":"Stand","version":0}""")).Status, Is.EqualTo(200));
        AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennInfoGesetztWirdAsync(mi, """{"text":"Zu früh","version":1}"""), 503, "info.zu-schnell");
        await WarteBisTaktFreiIstAsync();
        AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennInfoGesetztWirdAsync(mi, """{"text":"Andere Fassung","version":0}"""), 409, "info.veraltet");
        foreach (var grund in new[] { "recht.fehlt", "info.zu-schnell", "info.veraltet" })
        {
            var gefunden = await board.ProtokollEnthaeltAsync(zeile =>
                zeile.Ereignis == "board.info-abgewiesen" && zeile.Text("grund") == grund && zeile.Zahl("boardid") == boardId && zeile.Anfrage != "");
            Assert.That(gefunden, Is.True, grund);
        }

        var zeilen = board.Konsolenprotokoll().Where(zeile => zeile.Ereignis.StartsWith("board.info-", StringComparison.Ordinal)).ToList();
        Assert.That(zeilen.Select(zeile => zeile.Roh), Is.All.Not.Contain(AufgabeAnlegen.Board).IgnoreCase);
    }

    [Test]
    public async Task Wenn_gelesen_oder_unveraendert_gesetzt_wird_oder_das_Board_unsichtbar_ist_dann_gibt_es_keine_Board_Zeile_mit_Id()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await board.MiAsync();
        var jb = await board.JbAsync();
        Assert.That((await board.WennInfoGesetztWirdAsync(mi, """{"text":"Stand"}""")).Status, Is.EqualTo(200));
        await WarteBisTaktFreiIstAsync();
        var vorher = await ZaehleInfozeilenAsync(board);

        Assert.That((await board.WennInfoGelesenWirdAsync(mi)).Status, Is.EqualTo(200));
        Assert.That((await board.WennInfoGesetztWirdAsync(mi, """{"text":"Stand","version":1}""")).Status, Is.EqualTo(200));
        AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennInfoGelesenWirdAsync(jb), 404, "board.nicht-gefunden");
        AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennInfoGesetztWirdAsync(jb, """{"text":"Fremd"}"""), 404, "board.nicht-gefunden");
        AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennInfoGesetztWirdAsync(mi, "{}", inhaltstyp: "text/plain"), 415, "anfrage.kein-json");
        AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennInfoGesetztWirdAsync(mi, """{"text":null}"""), 400, "info.text-ungueltig");

        Assert.That(await ZaehleInfozeilenAsync(board), Is.EqualTo(vorher + 4), "nur die vier Abweisungen schreiben je eine Zeile");
        var abweisungen = board.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "board.info-abgewiesen").ToList();
        Assert.That(abweisungen, Has.Count.EqualTo(4));
        Assert.That(abweisungen.Any(zeile => zeile.Hat("boardid")), Is.False);
    }

    [Test]
    public async Task Wenn_der_Rumpf_nie_ankommt_dann_antwortet_der_Server_mit_408_und_ein_paralleler_Schreibzug_bleibt_moeglich()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await board.MiAsync();
        var haengend = board.WennInfoMitNieGeliefertemRumpfGesetztWirdAsync(mi);

        var parallel = await board.WennInfoGesetztWirdAsync(mi, """{"text":"Paralleler Text"}""");
        Assert.That(parallel.Status, Is.EqualTo(200), parallel.Inhalt);
        var statuszeile = await haengend;

        Assert.That(statuszeile, Does.StartWith("HTTP/1.1 408 "));
        Assert.That(await board.ProtokollEnthaeltAsync(zeile => zeile.Ereignis == "board.info-abgewiesen" && zeile.Text("grund") == "anfrage.zu-langsam"), Is.True);
        var konsole = board.Konsolenprotokoll();
        Assert.That(konsole.Where(zeile => zeile.Stufe == "Error"), Is.Empty);
        Assert.That(konsole.Any(zeile => zeile.Ereignis == "anfrage.fehlgeschlagen"), Is.False);
        using var stand = JsonDocument.Parse((await board.WennInfoGelesenWirdAsync(mi)).Inhalt);
        Assert.That(stand.RootElement.GetProperty("text").GetString(), Is.EqualTo("Paralleler Text"));
        Assert.That(stand.RootElement.GetProperty("version").GetInt32(), Is.EqualTo(1));
    }

    // Der Schreibtakt gibt ein Board nach einer Sekunde wieder frei.
    private static Task WarteBisTaktFreiIstAsync() => Task.Delay(TimeSpan.FromMilliseconds(1100));

    private static Task<int> ZaehleInfozeilenAsync(AufgabeAnlegen board) =>
        Task.FromResult(board.Konsolenprotokoll().Count(zeile => zeile.Ereignis.StartsWith("board.info-", StringComparison.Ordinal)));
}
