using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// F0123–F0125 (R00150, Angriffsmatrix I0095): die Felder beim Anlegen, die Deutung mit Flag und die Vorschau über die echte Schnittstelle.
[TestFixture]
[Category("Akzeptanz")]
public sealed class SchnelleingabeUeberDieApiTests
{
    private const string Weg = "/api/aufgaben/schnelleingabe";
    private const string Fertigkriterium = "Login reparieren @jb class:bug label:ui due:2030-01-02 kd:I0007";

    [Test]
    public async Task Wenn_der_Titel_des_Fertig_Kriteriums_gesendet_wird_dann_zeigt_die_Vorschau_dasselbe_wie_die_Anlage_und_die_Vorschau_legt_nichts_an()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await GegebenKlasseUndAnwendungAsync(fall);
        var mi = await fall.MiAsync();
        var vorher = await ZaehleAufgabenAsync(fall);

        var vorschau = await SendeVorschauAsync(fall, mi, Fertigkriterium);
        var nachVorschau = await ZaehleAufgabenAsync(fall);
        var angelegt = await fall.WennEinClientAnlegtAsync(mi, Fertigkriterium, zustaendige: ["mi"], felder: new { schnelleingabe = true });

        Assert.That(vorschau.Status, Is.EqualTo(200), vorschau.Inhalt);
        Assert.That(nachVorschau, Is.EqualTo(vorher), "die Vorschau legt nichts an");
        using var bild = JsonDocument.Parse(vorschau.Inhalt);
        Assert.That(bild.RootElement.GetProperty("titel").GetString(), Is.EqualTo("Login reparieren"));
        Assert.That(bild.RootElement.GetProperty("zustaendige")[0].GetProperty("kuerzel").GetString(), Is.EqualTo("jb"));
        Assert.That(bild.RootElement.GetProperty("klasse").GetProperty("schluessel").GetString(), Is.EqualTo("bug"));
        Assert.That(bild.RootElement.GetProperty("klasse").GetProperty("farbe").GetString(), Is.EqualTo("red"));
        Assert.That(bild.RootElement.GetProperty("faellig").GetString(), Is.EqualTo("2030-01-02"));
        Assert.That(bild.RootElement.GetProperty("labels")[0].GetString(), Is.EqualTo("ui"));
        Assert.That(bild.RootElement.GetProperty("herkunft")[0].GetProperty("verweis").GetString(), Is.EqualTo("I0007"));
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        using var aufgabe = JsonDocument.Parse(angelegt.Inhalt);
        Assert.That(aufgabe.RootElement.GetProperty("titel").GetString(), Is.EqualTo("Login reparieren"));
        Assert.That(aufgabe.RootElement.GetProperty("zustaendige")[0].GetString(), Is.EqualTo("jb"));
        Assert.That(aufgabe.RootElement.GetProperty("klasse").GetString(), Is.EqualTo("bug"));
        Assert.That(aufgabe.RootElement.GetProperty("faellig").GetString(), Is.EqualTo("2030-01-02"));
        Assert.That(aufgabe.RootElement.GetProperty("herkunft")[0].GetString(), Is.EqualTo("kd:I0007"));
    }

    [Test]
    public async Task Wenn_ohne_Flag_und_ohne_Felder_angelegt_wird_dann_bleibt_die_Antwort_byte_gleich_und_der_Titel_woertlich()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();

        var antwort = await fall.WennEinClientAnlegtAsync(mi, "Login @jb class:bug due:morgen", zustaendige: ["mi"]);

        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(json.RootElement.GetProperty("titel").GetString(), Is.EqualTo("Login @jb class:bug due:morgen"));
        Assert.That(json.RootElement.EnumerateObject().Select(eigenschaft => eigenschaft.Name), Is.EqualTo(new[] { "id", "nummer", "titel", "board", "spalte", "zustaendige" }),
            "keine neuen Eigenschaften, solange keine Felder gesetzt wurden");
    }

    [TestCase("""{"titel":"x","board":"entwicklung","schnelleingabe":"true"}""")]
    [TestCase("""{"titel":"x","board":"entwicklung","schnelleingabe":1}""")]
    [TestCase("""{"titel":"x","board":"entwicklung","klasse":5}""")]
    [TestCase("""{"titel":"x","board":"entwicklung","labels":"ui"}""")]
    [TestCase("""{"titel":"x","board":"entwicklung","labels":[1]}""")]
    [TestCase("""{"titel":"x","board":"entwicklung","faellig":20300102}""")]
    [TestCase("""{"titel":"x","board":"entwicklung","herkunft":"kd:1"}""")]
    public async Task Wenn_ein_neues_Feld_den_falschen_Typ_hat_dann_ist_es_ein_400_mit_dem_Code_des_Feldes_und_es_entsteht_nichts(string inhalt)
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var vorher = await ZaehleAufgabenAsync(fall);

        var antwort = await new AufgabeApi(fall.Instanz).SendeAsync(inhalt, await fall.MiAsync());

        Assert.That(antwort.Status, Is.EqualTo(400), antwort.Inhalt);
        Assert.That(antwort.Inhalt, Does.Match("\"fehler\":\"(anfrage.ungueltig|klasse.unbekannt|labels.ungueltig|faellig.ungueltig|herkunft.ungueltig)\""));
        Assert.That(await ZaehleAufgabenAsync(fall), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_null_gesendet_wird_dann_zaehlt_das_Feld_wie_fehlend()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();

        var antwort = await new AufgabeApi(fall.Instanz).SendeAsync(
            """{"titel":"Login @jb","board":"entwicklung","zustaendige":["mi"],"schnelleingabe":null,"klasse":null,"labels":null,"faellig":null,"herkunft":null}""", await fall.MiAsync());

        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(json.RootElement.GetProperty("titel").GetString(), Is.EqualTo("Login @jb"));
    }

    [Test]
    public async Task Wenn_die_Vorschau_ohne_Recht_oder_mit_Key_oder_falsch_gerufen_wird_dann_antwortet_sie_wie_die_Anlage_und_ohne_Wortlaut()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var jb = await fall.JbAsync();
        var mi = await fall.MiAsync();
        var key = await GegebenMiHatEinenKeyAsync(fall, mi);
        var vorlagen = new[] { "x", Fertigkriterium, "@pk", "", new string('a', 2001) };

        var ohneSicht = new List<Apiantwort>();
        var anlageOhneSicht = await new AufgabeApi(fall.Instanz).SendeAsync(JsonSerializer.Serialize(new { titel = "x", board = "entwicklung" }), jb);
        foreach (var text in vorlagen)
        {
            ohneSicht.Add(await SendeVorschauAsync(fall, jb, text));
        }

        var mitKey = await fall.Instanz.SendeAsync(new Apianfrage(HttpMethod.Post, Weg, JsonSerializer.Serialize(new { text = "x", board = "entwicklung" }), "application/json",
            Autorisierung: key));
        var get = await fall.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, Weg, Cookie: mi));
        var ohneAnmeldung = await fall.Instanz.SendeAsync(new Apianfrage(HttpMethod.Post, Weg, "{}", "application/json"));
        var keinJson = await fall.Instanz.SendeAsync(new Apianfrage(HttpMethod.Post, Weg, "x", "text/plain", mi));

        Assert.That(ohneSicht.Select(antwort => antwort.Status).Distinct(), Is.EqualTo(new[] { 404 }));
        Assert.That(ohneSicht.Select(antwort => antwort.Inhalt).Distinct().Count(), Is.EqualTo(1), "für jeden Text dieselben Bytes");
        Assert.That(ohneSicht[0].Inhalt, Is.EqualTo(anlageOhneSicht.Inhalt), "byte-gleich zur Anlage");
        Assert.That(mitKey.Status, Is.EqualTo(403), mitKey.Inhalt);
        Assert.That(mitKey.Inhalt, Does.Contain("anmeldung.sitzung-erforderlich"));
        Assert.That(get.Status, Is.Not.EqualTo(200));
        Assert.That(ohneAnmeldung.Status, Is.EqualTo(401));
        Assert.That(keinJson.Status, Is.EqualTo(415));
    }

    [Test]
    public async Task Wenn_jb_nur_liest_dann_ist_die_Vorschau_403_wie_die_Anlage_und_fuer_jeden_Text_gleich()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await fall.GegebenJbHatAufEntwicklungDieStufeAsync(1);
        var jb = await fall.JbAsync();

        var anlage = await new AufgabeApi(fall.Instanz).SendeAsync(JsonSerializer.Serialize(new { titel = "x", board = "entwicklung" }), jb);
        var a = await SendeVorschauAsync(fall, jb, "x");
        var b = await SendeVorschauAsync(fall, jb, Fertigkriterium);
        var c = await SendeVorschauAsync(fall, jb, new string('a', 2001));

        Assert.That(a.Status, Is.EqualTo(403));
        Assert.That(a.Inhalt, Is.EqualTo(anlage.Inhalt));
        Assert.That(new[] { a.Inhalt, b.Inhalt, c.Inhalt }.Distinct().Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_der_Text_zu_lang_oder_ungueltig_ist_dann_gelten_die_Codes_der_Vorschau()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();

        var zuLang = await SendeVorschauAsync(fall, mi, new string('a', 2001));
        var leer = await SendeVorschauAsync(fall, mi, "");
        var keinText = await new AufgabeApi(fall.Instanz).SendeAsync("{}", mi);
        var vorschauKeinText = await fall.Instanz.SendeAsync(new Apianfrage(HttpMethod.Post, Weg, """{"board":"entwicklung","text":5}""", "application/json", mi));
        var keinBoard = await fall.Instanz.SendeAsync(new Apianfrage(HttpMethod.Post, Weg, """{"text":"x"}""", "application/json", mi));

        Assert.That(zuLang.Status, Is.EqualTo(400));
        Assert.That(zuLang.Inhalt, Does.Contain("schnelleingabe.zu-lang"));
        Assert.That(leer.Status, Is.EqualTo(200), "ein Einzeilerfehler ist ein Befund im Bild, kein Statusfehler");
        Assert.That(leer.Inhalt, Does.Contain("titel.ungueltig"));
        Assert.That(keinText.Status, Is.EqualTo(400));
        Assert.That(vorschauKeinText.Status, Is.EqualTo(400));
        Assert.That(vorschauKeinText.Inhalt, Does.Contain("anfrage.ungueltig"));
        Assert.That(keinBoard.Status, Is.EqualTo(400));
        Assert.That(keinBoard.Inhalt, Does.Contain("board.fehlt"));
    }

    [Test]
    public async Task Wenn_die_Vorschau_gerufen_wird_dann_steht_im_Protokoll_nie_der_Wortlaut_und_nur_Zahlen()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync(logStufe: "Debug");
        var mi = await fall.MiAsync();
        const string marke = "Prüfmarke-Quokka-4711";

        await SendeVorschauAsync(fall, mi, $"{marke} @mi class:bug label:ui");
        await SendeVorschauAsync(fall, mi, new string('x', 2001) + marke);
        await fall.WennDerServerGeordnetBeendetWirdAsync();

        var zeilen = fall.Konsolenprotokoll();
        Assert.That(zeilen.Any(zeile => zeile.Ereignis == "schnelleingabe.vorschau"), Is.True, "Positivkontrolle: die Vorschau ist protokolliert");
        Assert.That(zeilen.Select(zeile => zeile.Roh), Has.None.Contain(marke));
        Assert.That(zeilen.Select(zeile => zeile.Roh), Has.None.Contain("@mi class:bug"));
    }

    private static async Task GegebenKlasseUndAnwendungAsync(AufgabeAnlegen fall)
    {
        var klasse = await new KlassenApi(fall.Instanz).LegeAnAsync(fall.Superadmin, new Klassenzeile("bug", "Fehler", "red"));
        Assert.That(klasse.Status, Is.EqualTo(201), klasse.Inhalt);
        var anwendung = await new AnwendungsregisterApi(fall.Instanz).LegeAnAsync(fall.Superadmin, new Anwendungszeile("kd", "kanbanD", null));
        Assert.That(anwendung.Status, Is.EqualTo(201), anwendung.Inhalt);
    }

    private static async Task<string> GegebenMiHatEinenKeyAsync(AufgabeAnlegen fall, string cookie)
    {
        var angelegt = await new ApiKeyApi(fall.Instanz).LegeAnAsync("schnell", cookie);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        using var json = JsonDocument.Parse(angelegt.Inhalt);
        return "Bearer " + json.RootElement.GetProperty("schluessel").GetString();
    }

    private static Task<Apiantwort> SendeVorschauAsync(AufgabeAnlegen fall, string cookie, string text) =>
        fall.Instanz.SendeAsync(new Apianfrage(HttpMethod.Post, Weg, JsonSerializer.Serialize(new { text, board = "entwicklung" }), "application/json", cookie));

    private static Task<int> ZaehleAufgabenAsync(AufgabeAnlegen fall) =>
        Datenbankleser.LiesIntAsync(fall.Testdatenbank, "SELECT COUNT(*) FROM dbo.Aufgabe;");
}
