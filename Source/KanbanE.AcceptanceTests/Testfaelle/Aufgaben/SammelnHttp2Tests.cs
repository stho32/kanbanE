using System.Diagnostics;
using System.Text;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Agenten;
using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00144 (Nacharbeit 1, Befund B1 des Code-Reviews): der Sammelweg läuft über das ausgehandelte Protokoll HTTP/2 wie über HTTP/1.1. Kestrel kennt die Mindestrate je Anfrage nur
// unter HTTP/1.x; die Begrenzung der Lesedauer muss deshalb unter HTTP/2 auf anderem Weg wirken, nicht ersatzlos fehlen. Der Treiber prüft, dass die Antwort wirklich HTTP/2 war.
[TestFixture]
[Category("Akzeptanz")]
public sealed class SammelnHttp2Tests
{
    private const string Marke = "ZZ-Http2-I0036";
    private const int Grenze = 8 * 1024 * 1024;

    [Test]
    public async Task B1_1_Wenn_mi_ueber_HTTP2_mit_Sitzung_sammelt_dann_200_und_beide_Aufgaben_genau_einmal_erhoeht()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();

        var antwort = await fall.WennSammelGesendetWirdAsync(mi, AufgabeLesen.Sammelkoerper((fall.Login, "\"titel\":\"Login h2\""), (fall.Rechnung, "\"labels\":[\"ui\"]")), http2: true);

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        var zeilen = json.RootElement.GetProperty("aufgaben").EnumerateArray().Select(zeile => (zeile.GetProperty("aufgabe").GetString(), zeile.GetProperty("version").GetInt32())).ToArray();
        Assert.That(zeilen, Is.EqualTo(new[] { (fall.Login.ToString(), 2), (fall.Rechnung.ToString(), 2) }));
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.StartWith("2|").And.Contain("Login h2"));
    }

    [Test]
    public async Task B1_2_Wenn_ein_Agent_ueber_HTTP2_mit_Key_von_mi_und_Person_entw_sammelt_dann_200_und_fuenf_Historienzeilen_mi_entw()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var a = await LegeAnAsync(fall, "Eins");
        var b = await LegeAnAsync(fall, "Zwei");
        var koerper = AufgabeLesen.Sammelkoerper((a, "\"titel\":\"A neu\",\"labels\":[\"ui\"],\"faellig\":\"2026-12-24\""), (b, "\"titel\":\"B neu\",\"beschreibung\":\"Text\""));

        var antwort = await fall.RufeUeberHttp2Async("PATCH", "/api/aufgaben", koerper, "entw");

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        var zeilen = await fall.LiesTextAsync($"""
            SELECT STRING_AGG(CAST(CONCAT(b.Anmeldename, '/', p.Kuerzel) AS NVARCHAR(MAX)), ',')
              FROM dbo.AufgabeEreignis e
              JOIN dbo.Benutzer        b ON b.Id = e.BenutzerId
              JOIN dbo.Person          p ON p.Id = e.PersonId
             WHERE e.AufgabeId IN ('{a}', '{b}')
               AND e.Art IN ('aufgabe.titel', 'aufgabe.labels', 'aufgabe.faellig', 'aufgabe.beschreibung');
            """);
        Assert.That(zeilen.Split(','), Has.Length.EqualTo(5).And.All.EqualTo("mi/entw"), "jede Zeile, nicht nur die erste: " + zeilen);
    }

    [Test]
    public async Task B1_3_Wenn_dieselbe_Aufgabe_ueber_HTTP2_zweimal_kommt_dann_400_sammel_doppelt_mit_Index_1_und_nichts_geaendert()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();

        var antwort = await fall.WennSammelGesendetWirdAsync(mi, AufgabeLesen.Sammelkoerper((fall.Login, $"\"titel\":\"{Marke}\""), (fall.Login, "")), http2: true);

        Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((400, """{"fehler":"sammel.doppelt","eintrag":1}""")));
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.StartWith("1|").And.Not.Contain(Marke));
    }

    // Die Körpergrenze (8 MiB) gilt unter HTTP/2 wie unter HTTP/1.1, mit Länge im Kopf und ohne (gestückelt).
    [TestCase(Grenze, false, 200)]
    [TestCase(Grenze + 1, false, 413)]
    [TestCase(Grenze, true, 200)]
    [TestCase(Grenze + 1, true, 413)]
    public async Task B1_5_Wenn_der_Koerper_ueber_HTTP2_an_der_Grenze_liegt_dann_gilt_dieselbe_Grenze(int laenge, bool gestueckelt, int erwartet)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var anfang = AufgabeLesen.Sammelkoerper((fall.Login, $"\"titel\":\"{Marke}\""))[..^2];
        var koerper = anfang + new string(' ', laenge - anfang.Length - 2) + "]}";

        var antwort = await fall.WennSammelGesendetWirdAsync(mi, koerper, gestueckelt: gestueckelt, http2: true);

        Assert.That(antwort.Status, Is.EqualTo(erwartet), antwort.Inhalt);
        if (erwartet == 413)
        {
            Assert.That(antwort.Inhalt, Is.EqualTo("""{"fehler":"anfrage.zu-gross"}"""));
            Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.Not.Contain(Marke));
        }
        else
        {
            Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.Contain(Marke));
        }
    }

    // Die Lesedauer ist unter HTTP/2 begrenzt (ohne Mindestrate je Anfrage): wer den angekündigten Körper langsamer liefert, als die Mindestrate von 64 KiB/s nach 10 s Karenz
    // erlaubt, wird mit 408 abgewiesen, ohne dass etwas geschrieben ist.
    [Test]
    public async Task B1_5_Wenn_der_Koerper_ueber_HTTP2_langsam_ankommt_dann_408_und_nichts_geschrieben()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var koerper = new string(' ', 16_000) + AufgabeLesen.Sammelkoerper((fall.Login, $"\"titel\":\"{Marke}\""));

        var status = await fall.Instanz.SendeHttp2TroepfelndAsync(AufgabeLesen.Sammelpfad, Encoding.UTF8.GetBytes(koerper), 60, 100, 0, budgetInSekunden: 40, methode: "PATCH", cookie: mi);

        Assert.That(status, Is.EqualTo(408), "408 zu langsam binnen der Frist, nicht erst der Abbruch des Clients");
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.Not.Contain(Marke));
        Assert.That(fall.Instanz.Konsolenprotokoll().Any(zeile => zeile.Ereignis == "anfrage.beantwortet" && zeile.Zahl("status") >= 500), Is.False, "nie 5xx");
    }

    // Positivkontrolle der Lesedauer: ein Körper, der einige Sekunden braucht (die Karenz der Frist), wird über HTTP/2 nicht abgewiesen — die Frist ist keine Null. Der Körper kommt
    // mit etwa 3000 B/s: Kestrels eigene Mindestrate für Körper (240 B/s nach 5 s Karenz, auch unter HTTP/2) bricht die Verbindung ab, wer darunter bleibt — ein Körper von gut 100 Byte
    // in Fünferschritten (16 B/s) kam so nie über die fünf Sekunden hinaus. Die Polsterung vorne sind JSON-Leerzeichen wie im Langsam-Test.
    [Test]
    public async Task B1_5_Wenn_der_Koerper_ueber_HTTP2_zuegig_ankommt_dann_schlaegt_die_Lesefrist_nicht_zu()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var koerper = new string(' ', 18_000) + AufgabeLesen.Sammelkoerper((fall.Login, $"\"titel\":\"{Marke}\""));

        var uhr = Stopwatch.StartNew();
        var status = await fall.Instanz.SendeHttp2TroepfelndAsync(AufgabeLesen.Sammelpfad, Encoding.UTF8.GetBytes(koerper), 300, 100, 0, budgetInSekunden: 30, methode: "PATCH", cookie: mi);
        uhr.Stop();

        Assert.That(status, Is.EqualTo(200));
        Assert.That(uhr.Elapsed, Is.GreaterThan(TimeSpan.FromSeconds(5)), "der Körper brauchte länger als Kestrels Karenz, sonst beweist die Probe die Frist nicht");
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.Contain(Marke));
    }

    private static async Task<Guid> LegeAnAsync(AlsAgent fall, string titel)
    {
        var antwort = await fall.LegeAufgabeAnAsync(titel, "entw");
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        return JsonDocument.Parse(antwort.Inhalt).RootElement.GetProperty("id").GetGuid();
    }
}
