using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;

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
            ("""{"text":"\u0000"}""", "info.text-ungueltig"),
            ("""{"text":"\ud83d"}""", "info.text-ungueltig"),
            ("""{"text":"x","version":null}""", "info.version-ungueltig"),
            ("""{"text":"x","version":1e3}""", "info.version-ungueltig"),
            (JsonSerializer.Serialize(new { text = new string('ä', 10_001) }), "info.text-zu-lang")
        })
        {
            var antwort = await board.WennInfoGesetztWirdAsync(mi, rumpf);
            AufgabeAnlegen.DannWurdeAbgewiesen(antwort, 400, grund);
        }

        var uebergross = await board.WennInfoGesetztWirdAsync(mi, new string(' ', 131_073));
        AufgabeAnlegen.DannWurdeAbgewiesen(uebergross, 413, "anfrage.zu-gross");
        var gepruefterText = string.Concat(Enumerable.Repeat("\\ud83d\\ude00", 10_000));
        var gesetzt = await board.WennInfoGesetztWirdAsync(mi, $$"""{"text":"{{gepruefterText}}"}""", gestueckelt: true);
        Assert.That(gesetzt.Status, Is.EqualTo(200), gesetzt.Inhalt);
        using var stand = JsonDocument.Parse(gesetzt.Inhalt);
        Assert.That(stand.RootElement.GetProperty("text").GetString(), Is.EqualTo(string.Concat(Enumerable.Repeat("😀", 10_000))));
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
}
