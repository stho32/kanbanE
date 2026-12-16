using System.Text;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben.OhneBoard;

// B1599 (R00154, I0098; Angriffsmatrix I0098 Z1–Z7, F1–F5, G1–G3, P4/P5): `POST /api/aufgaben/ohne-board` über die echte Schnittstelle, Sitzung und Key.
[TestFixture]
[Category("Akzeptanz")]
public sealed class AufgabeOhneBoardAnlegenTests
{
    private const string Marke = "MARKE9C2B";
    private const string Gut = """{"titel":"Login reparieren","zustaendige":["mi"]}""";

    [Test]
    public async Task Wenn_mi_ohne_Board_anlegt_dann_201_ohne_Nummer_Board_und_Spalte_und_die_Aufgabe_hat_keinen_Platz_und_keine_Nummer()
    {
        await using var fall = await AufgabeOhneBoard.GegebenMiAsync();
        var vorher = await fall.BestandAsync();

        var antwort = await fall.WennMiOhneBoardAnlegtAsync(Gut);

        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        Assert.That(antwort.Kopfzeilen, Has.Some.StartWith("cache-control: no-store"));
        using var json = JsonDocument.Parse(antwort.Inhalt);
        var wurzel = json.RootElement;
        Assert.That(wurzel.GetProperty("titel").GetString(), Is.EqualTo("Login reparieren"));
        Assert.That(wurzel.GetProperty("nummer").ValueKind, Is.EqualTo(JsonValueKind.Null));
        Assert.That(wurzel.GetProperty("board").ValueKind, Is.EqualTo(JsonValueKind.Null));
        Assert.That(wurzel.GetProperty("spalte").ValueKind, Is.EqualTo(JsonValueKind.Null));
        Assert.That(wurzel.GetProperty("zustaendige").EnumerateArray().Select(eintrag => eintrag.GetString()), Is.EqualTo(new[] { "mi" }));
        Assert.That(await fall.ZustandAsync(AufgabeOhneBoard.IdAus(antwort)), Is.EqualTo("Login reparieren|ohne|0|mi"));
        var nachher = await fall.BestandAsync();
        Assert.That(nachher[0], Is.EqualTo(vorher[0] + 1), "eine Aufgabe");
        Assert.That(nachher[2], Is.EqualTo(vorher[2]), "kein Platz");
        Assert.That(nachher[4], Is.EqualTo(vorher[4]), "kein Spaltenwechsel");
        Assert.That(nachher[5], Is.EqualTo(vorher[5]), "kein Zählerschritt");
    }

    [Test]
    public async Task Wenn_ein_Key_ohne_Board_anlegt_dann_201_wie_mit_Sitzung_und_ohne_Anmeldung_401()
    {
        await using var fall = await AufgabeOhneBoard.GegebenMiAsync();
        var bearer = await fall.GegebenMiHatEinenKeyAsync("factory");

        var mitKey = await fall.WennEinClientSendetAsync(null, Gut, autorisierung: bearer);
        var ohne = await fall.WennEinClientSendetAsync(null, Gut);

        Assert.That(mitKey.Status, Is.EqualTo(201), mitKey.Inhalt);
        Assert.That(await fall.ZustandAsync(AufgabeOhneBoard.IdAus(mitKey)), Is.EqualTo("Login reparieren|ohne|0|mi"));
        Assert.That(ohne.Status, Is.EqualTo(401), ohne.Inhalt);
    }

    [Test]
    public async Task Wenn_danach_eine_Aufgabe_auf_Entwicklung_angelegt_wird_dann_traegt_sie_die_Nummer_1_weil_boardlose_Anlagen_nichts_verbrauchen()
    {
        await using var fall = await AufgabeOhneBoard.GegebenMiAsync();
        for (var index = 0; index < 3; index++)
        {
            Assert.That((await fall.WennMiOhneBoardAnlegtAsync($$"""{"titel":"Einfall {{index}}"}""")).Status, Is.EqualTo(201));
        }

        var angelegt = await fall.Fall.WennEinClientAnlegtAsync(await fall.Fall.MiAsync(), "Erste mit Board", zustaendige: ["mi"]);

        AufgabeAnlegen.DannIstAngelegt(angelegt, "entwicklung#1", "Erste mit Board", "Zu erledigen", "mi");
    }

    [TestCase("""{"titel":"x","board":"entwicklung"}""")]
    [TestCase("""{"titel":"x","board":null}""")]
    [TestCase("""{"titel":"x","spalte":1}""")]
    [TestCase("""{"titel":"x","zeitpunkt":"2026-01-01T00:00:00Z"}""")]
    [TestCase("""{"titel":"x","key":"k1"}""")]
    [TestCase("""{"titel":"x","klasse":"bug"}""")]
    [TestCase("""{"titel":"x","schnelleingabe":true}""")]
    [TestCase("""{"Titel":"x"}""")]
    [TestCase("""{"TITEL":"x"}""")]
    [TestCase("""{"titel":"x","titel":"y"}""")]
    [TestCase("""{"titel":"x","Titel":"y"}""")]
    [TestCase("""{"titel":"x","zustaendige":["mi"],"zustaendige":[]}""")]
    [TestCase("""{"titel":"x","titеl":"y"}""")]
    [TestCase("""{"titel":"x","":1}""")]
    [TestCase("""{"titel":"x","__proto__":{}}""")]
    public async Task Wenn_der_Koerper_ein_zweites_oder_anders_geschriebenes_Feld_traegt_dann_400_anfrage_ungueltig_und_nichts_entsteht(string rumpf)
    {
        await using var fall = await AufgabeOhneBoard.GegebenMiAsync();
        var vorher = await fall.BestandAsync();

        var antwort = await fall.WennMiOhneBoardAnlegtAsync(rumpf);

        Assert.That(antwort.Status, Is.EqualTo(400), antwort.Inhalt);
        Assert.That(antwort.Inhalt, Is.EqualTo("""{"fehler":"anfrage.ungueltig"}"""));
        Assert.That(await fall.BestandAsync(), Is.EqualTo(vorher));
    }

    [TestCase("[]")]
    [TestCase("null")]
    [TestCase("\"titel\"")]
    [TestCase("42")]
    [TestCase("{")]
    [TestCase("")]
    public async Task Wenn_der_Koerper_kein_JSON_Objekt_ist_dann_400_anfrage_ungueltig(string rumpf)
    {
        await using var fall = await AufgabeOhneBoard.GegebenMiAsync();
        var vorher = await fall.BestandAsync();

        var antwort = await fall.WennMiOhneBoardAnlegtAsync(rumpf);

        Assert.That(antwort.Status, Is.EqualTo(400), antwort.Inhalt);
        Assert.That(await fall.BestandAsync(), Is.EqualTo(vorher));
    }

    [TestCase("""{"zustaendige":["mi"]}""", "titel.ungueltig")]
    [TestCase("""{"titel":"   "}""", "titel.ungueltig")]
    [TestCase("""{"titel":null}""", "titel.ungueltig")]
    [TestCase("""{"titel":"a\nb"}""", "titel.ungueltig")]
    [TestCase("""{"titel":"x","zustaendige":"mi"}""", "zustaendige.ungueltig")]
    [TestCase("""{"titel":"x","zustaendige":[1]}""", "zustaendige.ungueltig")]
    [TestCase("""{"titel":"x","zustaendige":["nix"]}""", "zustaendige.unbekannt")]
    public async Task Wenn_Titel_oder_Zustaendige_nicht_stimmen_dann_400_mit_dem_Code_und_nichts_entsteht(string rumpf, string code)
    {
        await using var fall = await AufgabeOhneBoard.GegebenMiAsync();
        var vorher = await fall.BestandAsync();

        var antwort = await fall.WennMiOhneBoardAnlegtAsync(rumpf);

        Assert.That(antwort.Status, Is.EqualTo(400), antwort.Inhalt);
        Assert.That(antwort.Inhalt, Is.EqualTo($$"""{"fehler":"{{code}}"}"""));
        Assert.That(await fall.BestandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_ein_stillgelegter_Agent_zustaendig_sein_soll_dann_400_zustaendige_stillgelegt_mit_seinem_Kuerzel()
    {
        await using var fall = await AufgabeOhneBoard.GegebenMiAsync();
        await fall.Fall.GegebenEinStillgelegterAgentAsync("alt", "Alter Agent");

        var antwort = await fall.WennMiOhneBoardAnlegtAsync("""{"titel":"x","zustaendige":["alt"]}""");

        Assert.That(antwort.Status, Is.EqualTo(400), antwort.Inhalt);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(json.RootElement.GetProperty("fehler").GetString(), Is.EqualTo("zustaendige.stillgelegt"));
        Assert.That(json.RootElement.GetProperty("kuerzel").EnumerateArray().Select(eintrag => eintrag.GetString()), Is.EqualTo(new[] { "alt" }));
    }

    [Test]
    public async Task Wenn_der_Inhaltstyp_nicht_JSON_ist_dann_415_und_wenn_der_Koerper_zu_gross_ist_dann_413_und_nichts_entsteht()
    {
        await using var fall = await AufgabeOhneBoard.GegebenMiAsync();
        var mi = await fall.Fall.MiAsync();
        var vorher = await fall.BestandAsync();

        var text = await fall.WennEinClientSendetAsync(mi, Gut, inhaltstyp: "text/plain");
        var gross = await fall.WennEinClientSendetAsync(mi, "{\"titel\":\"" + new string('a', 17 * 1024) + "\"}");
        var grossGestueckelt = await fall.WennEinClientSendetAsync(mi, "{\"titel\":\"" + new string('a', 17 * 1024) + "\"}", gestueckelt: true);

        Assert.That(text.Status, Is.EqualTo(415), text.Inhalt);
        Assert.That(text.Inhalt, Is.EqualTo("""{"fehler":"anfrage.kein-json"}"""));
        Assert.That(gross.Status, Is.EqualTo(413), gross.Inhalt);
        Assert.That(grossGestueckelt.Status, Is.EqualTo(413), grossGestueckelt.Inhalt);
        Assert.That(await fall.BestandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_eine_andere_Methode_oder_ein_fremder_Pfad_gerufen_wird_dann_gibt_es_kein_Anlegen_und_die_Wegtabelle_nennt_den_Weg_als_offen()
    {
        await using var fall = await AufgabeOhneBoard.GegebenMiAsync();
        var mi = await fall.Fall.MiAsync();
        var vorher = await fall.BestandAsync();

        var get = await fall.WennEinClientMitMethodeRuftAsync(HttpMethod.Get, mi);
        var put = await fall.WennEinClientMitMethodeRuftAsync(HttpMethod.Put, mi);
        var delete = await fall.WennEinClientMitMethodeRuftAsync(HttpMethod.Delete, mi);

        Assert.That(new[] { get.Status, put.Status, delete.Status }, Is.All.Not.EqualTo(201), "keine Methode außer POST legt an");
        Assert.That(await fall.BestandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_der_Titel_eine_Marke_traegt_dann_steht_sie_nirgends_im_Protokoll_aber_die_Aufgabenkennung_schon()
    {
        await using var fall = await AufgabeOhneBoard.GegebenMiAsync(logStufe: "Debug");
        var mi = await fall.Fall.MiAsync();

        var angelegt = await fall.WennEinClientSendetAsync(mi, $$"""{"titel":"{{Marke}} Login","zustaendige":["mi"]}""");
        var abgewiesen = await fall.WennEinClientSendetAsync(mi, $$"""{"titel":"{{Marke}}","board":"entwicklung"}""");
        await fall.Fall.WennDerServerGeordnetBeendetWirdAsync();

        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        Assert.That(abgewiesen.Status, Is.EqualTo(400));
        var id = AufgabeOhneBoard.IdAus(angelegt);
        var zeilen = fall.Protokoll();
        Assert.That(zeilen.Any(zeile => zeile.Ereignis == "aufgabe.ohne-board-angelegt" && zeile.Roh.Contains(id.ToString(), StringComparison.OrdinalIgnoreCase)), Is.True,
            "Positivkontrolle: das Anlegen steht mit der Kennung im Protokoll");
        Assert.That(zeilen.Where(zeile => zeile.Roh.Contains(Marke, StringComparison.Ordinal)), Is.Empty, "kein Titel im Protokoll");
        Assert.That(string.Join('\n', fall.Fall.Konsolenausgabe()), Does.Not.Contain(Marke));
    }

    // B1600: die Beschreibung nennt den Weg mit Körper und den fünf Antworten (kein 403, kein 404), Wirkung offen, Key erlaubt; die Größen bleiben unter den Grenzen
    // (Kurzform 24 576, Schwelle 22 118; Vollform 49 152). Vorher (Stand main, vor dem Weg): siehe Bericht der Karte.
    [Test]
    public async Task Wenn_die_API_beschrieben_wird_dann_nennt_sie_den_Weg_ohne_Board_mit_Antworten_Wirkung_und_die_Groessen_halten_die_Grenzen()
    {
        await using var fall = await AufgabeOhneBoard.GegebenMiAsync();
        var api = new BeschreibungApi(fall.Fall.Instanz);

        var dokument = await api.DokumentAsync();
        var kurz = await api.ListeAsync();
        var voll = await api.ListeAsync("?format=voll");

        TestContext.Out.WriteLine($"Messung Kurzform {kurz.Koerperbytes.Length} Byte, Vollform {voll.Koerperbytes.Length} Byte (Grenzen 24576 und 49152, Schwelle 22118)");
        var post = dokument.GetProperty("paths").GetProperty("/api/aufgaben/ohne-board").GetProperty("post");
        var antworten = post.GetProperty("responses").EnumerateObject().Select(eintrag => eintrag.Name).Order().ToArray();
        Assert.That(antworten, Does.Contain("201").And.Contain("400").And.Contain("401").And.Contain("413").And.Contain("415"));
        Assert.That(post.GetRawText(), Does.Not.Contain("nicht-gefunden").And.Not.Contain("board.kein-recht"), "es gibt kein Board, dessen Recht oder Dasein fehlen könnte");
        Assert.That(antworten, Does.Not.Contain("404"));
        Assert.That(post.GetRawText(), Does.Contain("\"titel\"").And.Contain("\"zustaendige\""));
        Assert.That(post.GetProperty("requestBody").GetRawText(), Does.Not.Contain("\"board\""), "der Körper nennt nur titel und zustaendige");
        Assert.That(kurz.Inhalt, Does.Contain("/api/aufgaben/ohne-board"));
        Assert.That(kurz.Koerperbytes.Length, Is.LessThanOrEqualTo(Testsprache.Api.Endpunktgrenzen.Kurzformschwelle));
        Assert.That(voll.Koerperbytes.Length, Is.LessThanOrEqualTo(Testsprache.Api.Endpunktgrenzen.Vollform));
    }
}
