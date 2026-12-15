using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00146 (I0039, F0118; B1501), Angriffsmatrix I0039: US-1 bis US-3 über die API mit dem Feld `key` im Körper von POST /api/aufgaben.
[TestFixture]
[Category("Akzeptanz")]
public sealed class AufgabeAnlegenMitSchluesselTests
{
    private const string Zu = "Zu erledigen";
    private static string[] Mi => ["mi"];

    private static string Rumpf(object? key, string titel = "Login reparieren", string board = "entwicklung") =>
        JsonSerializer.Serialize(new Dictionary<string, object?> { ["titel"] = titel, ["board"] = board, ["zustaendige"] = Mi, ["key"] = key });

    private static JsonElement Antwort(Apiantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.Clone();
    }

    [Test]
    public async Task Wenn_mit_key_angelegt_und_wiederholt_wird_dann_201_dann_200_mit_derselben_Karte_und_dem_Schluessel_und_nichts_Neues_entsteht()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();

        var erste = await fall.WennEinClientDenRumpfSendetAsync(mi, Rumpf(" lauf-4711 "));
        var bestandNachErster = await fall.BestandAsync();
        var zweite = await fall.WennEinClientDenRumpfSendetAsync(mi, Rumpf("lauf-4711", "Ganz anderer Titel"));

        Assert.That(erste.Status, Is.EqualTo(201), erste.Inhalt);
        Assert.That(zweite.Status, Is.EqualTo(200), zweite.Inhalt);
        Assert.That(Antwort(erste).GetProperty("key").GetString(), Is.EqualTo("lauf-4711"), "die Speicherform steht in der Antwort");
        Assert.That(Antwort(zweite).GetProperty("id").GetGuid(), Is.EqualTo(Antwort(erste).GetProperty("id").GetGuid()));
        Assert.That(Antwort(zweite).GetProperty("titel").GetString(), Is.EqualTo("Login reparieren"), "der gespeicherte Stand gilt, nicht die Wiederholung");
        Assert.That(Antwort(zweite).GetProperty("key").GetString(), Is.EqualTo("lauf-4711"));
        Assert.That(await fall.BestandAsync(), Is.EqualTo(bestandNachErster), "ein Treffer schreibt nichts");
        Assert.That(await fall.AnzahlImKopfAsync(Zu), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_ohne_key_oder_mit_key_null_angelegt_wird_dann_gibt_es_201_ohne_key_in_der_Antwort_und_jede_Wiederholung_legt_neu_an()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();

        var ohne = await fall.WennEinClientDenRumpfSendetAsync(mi, """{"titel":"Eins","board":"entwicklung","zustaendige":["mi"]}""");
        var mitNull = await fall.WennEinClientDenRumpfSendetAsync(mi, Rumpf(null, "Zwei"));
        var nochmal = await fall.WennEinClientDenRumpfSendetAsync(mi, Rumpf(null, "Zwei"));

        Assert.That(new[] { ohne.Status, mitNull.Status, nochmal.Status }, Is.EqualTo(new[] { 201, 201, 201 }));
        Assert.That(ohne.Inhalt, Does.Not.Contain("\"key\""), "das Feld fehlt, es ist nicht null");
        Assert.That(mitNull.Inhalt, Does.Not.Contain("\"key\""));
        Assert.That(await fall.AnzahlImKopfAsync(Zu), Is.EqualTo(3));
    }

    [TestCase("\u3164")]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("a\nb")]
    [TestCase("a\u202Eb")]
    public async Task Wenn_der_key_ungueltig_ist_dann_400_key_ungueltig_und_nichts_entsteht(string key)
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();
        var vorher = await fall.BestandAsync();

        var antwort = await fall.WennEinClientDenRumpfSendetAsync(mi, Rumpf(key));

        AufgabeAnlegen.DannWurdeAbgewiesen(antwort, 400, "key.ungueltig");
        Assert.That(await fall.BestandAsync(), Is.EqualTo(vorher));
    }

    [TestCase("""{"titel":"T","board":"entwicklung","zustaendige":["mi"],"key":42}""")]
    [TestCase("""{"titel":"T","board":"entwicklung","zustaendige":["mi"],"key":true}""")]
    [TestCase("""{"titel":"T","board":"entwicklung","zustaendige":["mi"],"key":["a"]}""")]
    [TestCase("""{"titel":"T","board":"entwicklung","zustaendige":["mi"],"key":{"a":1}}""")]
    public async Task Wenn_der_key_kein_Text_ist_dann_400_key_ungueltig(string rumpf)
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();

        var antwort = await fall.WennEinClientDenRumpfSendetAsync(await fall.MiAsync(), rumpf);

        AufgabeAnlegen.DannWurdeAbgewiesen(antwort, 400, "key.ungueltig");
    }

    [Test]
    public async Task Wenn_der_key_128_Zeichen_hat_dann_gilt_er_und_129_nicht_und_vier_Byte_Zeichen_zaehlen_als_eines()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();

        var genau = await fall.WennEinClientDenRumpfSendetAsync(mi, Rumpf(new string('k', 128)));
        var zuLang = await fall.WennEinClientDenRumpfSendetAsync(mi, Rumpf(new string('k', 129)));
        var vierByte = await fall.WennEinClientDenRumpfSendetAsync(mi, Rumpf(string.Concat(Enumerable.Repeat("\U0001F600", 128))));
        var vierByteZuLang = await fall.WennEinClientDenRumpfSendetAsync(mi, Rumpf(string.Concat(Enumerable.Repeat("\U0001F600", 129))));

        Assert.That(genau.Status, Is.EqualTo(201), genau.Inhalt);
        AufgabeAnlegen.DannWurdeAbgewiesen(zuLang, 400, "key.ungueltig");
        Assert.That(vierByte.Status, Is.EqualTo(201), vierByte.Inhalt);
        AufgabeAnlegen.DannWurdeAbgewiesen(vierByteZuLang, 400, "key.ungueltig");
    }

    [Test]
    public async Task Wenn_ein_Treffer_ohne_Recht_oder_auf_unsichtbarem_Board_gesendet_wird_dann_entscheidet_das_Recht_und_der_Treffer_bleibt_verborgen()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();
        Assert.That((await fall.WennEinClientDenRumpfSendetAsync(mi, Rumpf("k4"))).Status, Is.EqualTo(201));
        var jb = await fall.JbAsync();

        var ohneRecht = await fall.WennEinClientDenRumpfSendetAsync(jb, Rumpf("k4"));
        var ohneRechtUngueltig = await fall.WennEinClientDenRumpfSendetAsync(jb, Rumpf("\u3164"));
        await fall.GegebenJbHatAufEntwicklungDieStufeAsync(1);
        var eingeladen = await fall.WennEinClientDenRumpfSendetAsync(jb, Rumpf("k4"));
        var eingeladenUngueltig = await fall.WennEinClientDenRumpfSendetAsync(jb, Rumpf("\u3164"));

        Assert.That(ohneRecht.Status, Is.EqualTo(404));
        Assert.That(ohneRecht.Inhalt, Is.EqualTo(AufgabeAnlegen.NichtGefunden));
        Assert.That(ohneRechtUngueltig.Inhalt, Is.EqualTo(ohneRecht.Inhalt), "Recht vor Wert: ein ungültiger key verrät nichts");
        AufgabeAnlegen.DannWurdeAbgewiesen(eingeladen, 403, "recht.fehlt");
        AufgabeAnlegen.DannWurdeAbgewiesen(eingeladenUngueltig, 403, "recht.fehlt");
    }

    [Test]
    public async Task Wenn_ein_Benutzer_ohne_Sicht_oder_nur_eingeladen_mit_vergebenem_freiem_ungueltigem_und_ohne_key_anlegt_dann_sind_die_Antworten_byte_gleich()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        Assert.That((await fall.WennEinClientDenRumpfSendetAsync(await fall.MiAsync(), Rumpf("k4"))).Status, Is.EqualTo(201));
        var jb = await fall.JbAsync();

        var ohneSicht = new List<Apiantwort>();
        foreach (var key in new object?[] { "k4", "frei", "\u3164", null })
        {
            ohneSicht.Add(await fall.WennEinClientDenRumpfSendetAsync(jb, Rumpf(key)));
        }

        await fall.GegebenJbHatAufEntwicklungDieStufeAsync(1);
        var eingeladen = new List<Apiantwort>();
        foreach (var key in new object?[] { "k4", "frei", "\u3164", null })
        {
            eingeladen.Add(await fall.WennEinClientDenRumpfSendetAsync(jb, Rumpf(key)));
        }

        Assert.That(ohneSicht.Select(antwort => antwort.Status), Is.All.EqualTo(404));
        Assert.That(ohneSicht.Select(antwort => antwort.Inhalt).Distinct().Count(), Is.EqualTo(1), "Byte für Byte derselbe Körper");
        Assert.That(eingeladen.Select(antwort => antwort.Status), Is.All.EqualTo(403));
        Assert.That(eingeladen.Select(antwort => antwort.Inhalt).Distinct().Count(), Is.EqualTo(1));
        Assert.That(ohneSicht.Select(Kopfzeilen).Distinct().Count(), Is.EqualTo(1), "auch die Kopfzeilen (ohne Zeitstempel) gleichen sich");
        Assert.That(eingeladen.Select(Kopfzeilen).Distinct().Count(), Is.EqualTo(1));
    }

    private static string Kopfzeilen(Apiantwort antwort) =>
        string.Join("|", antwort.Kopfzeilen.Where(zeile => !zeile.StartsWith("date:", StringComparison.OrdinalIgnoreCase)));

    [Test]
    public async Task Wenn_key_ohne_board_gesendet_wird_dann_400_board_fehlt_und_zerlegte_Zeichen_treffen_die_zusammengesetzte_Karte_und_K4_ist_neu()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();

        var ohneBoard = await fall.WennEinClientDenRumpfSendetAsync(mi, """{"titel":"T","zustaendige":["mi"],"key":"k4"}""");
        var erste = await fall.WennEinClientDenRumpfSendetAsync(mi, Rumpf("\u00E4"));
        var zerlegt = await fall.WennEinClientDenRumpfSendetAsync(mi, Rumpf("a\u0308"));
        var klein = await fall.WennEinClientDenRumpfSendetAsync(mi, Rumpf("k4"));
        var gross = await fall.WennEinClientDenRumpfSendetAsync(mi, Rumpf("K4"));

        AufgabeAnlegen.DannWurdeAbgewiesen(ohneBoard, 400, "board.fehlt");
        Assert.That((erste.Status, zerlegt.Status), Is.EqualTo((201, 200)));
        Assert.That(Antwort(zerlegt).GetProperty("id").GetGuid(), Is.EqualTo(Antwort(erste).GetProperty("id").GetGuid()));
        Assert.That(Antwort(zerlegt).GetProperty("key").GetString(), Is.EqualTo("\u00E4"));
        Assert.That((klein.Status, gross.Status), Is.EqualTo((201, 201)));
        Assert.That(Antwort(gross).GetProperty("id").GetGuid(), Is.Not.EqualTo(Antwort(klein).GetProperty("id").GetGuid()));
    }

    [Test]
    public async Task Wenn_die_Karte_in_der_Abschlussspalte_liegt_dann_ist_ein_Treffer_200_und_sie_liegt_weiter_in_Erledigt()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();
        var erledigt = await fall.SpalteAsync("entwicklung", "Erledigt");
        var angelegt = await fall.WennEinClientAnlegtAsync(mi, "Login reparieren", spalte: erledigt);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        var mitKey = await fall.WennEinClientDenRumpfSendetAsync(mi, JsonSerializer.Serialize(new { titel = "Mit Key", board = "entwicklung", zustaendige = Mi, spalte = erledigt, key = "k4" }));
        var vorher = await fall.BestandAsync();

        var treffer = await fall.WennEinClientDenRumpfSendetAsync(mi, Rumpf("k4"));

        Assert.That((mitKey.Status, treffer.Status), Is.EqualTo((201, 200)));
        Assert.That(Antwort(treffer).GetProperty("spalte").GetProperty("name").GetString(), Is.EqualTo("Erledigt"));
        Assert.That(await fall.BestandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_derselbe_key_auf_zwei_Boards_gesendet_wird_dann_entstehen_zwei_Karten()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await fall.GegebenMiHatPlanungAngelegtAsync();
        var mi = await fall.MiAsync();

        var entwicklung = await fall.WennEinClientDenRumpfSendetAsync(mi, Rumpf("k4"));
        var planung = await fall.WennEinClientDenRumpfSendetAsync(mi, Rumpf("k4", board: "planung"));

        Assert.That((entwicklung.Status, planung.Status), Is.EqualTo((201, 201)));
        Assert.That(Antwort(planung).GetProperty("id").GetGuid(), Is.Not.EqualTo(Antwort(entwicklung).GetProperty("id").GetGuid()));
    }

    [Test]
    public async Task Wenn_zwanzig_Clients_gleichzeitig_denselben_key_senden_dann_gibt_es_genau_eine_201_neunzehn_200_und_nie_500()
    {
        const string marke = "Wettlauf-Zebra-4711";
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync(logStufe: "Debug");
        var mi = await fall.MiAsync();

        var antworten = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => fall.WennEinClientDenRumpfSendetAsync(mi, Rumpf(marke))));

        Assert.That(antworten.Count(antwort => antwort.Status == 201), Is.EqualTo(1));
        Assert.That(antworten.Count(antwort => antwort.Status == 200), Is.EqualTo(19), string.Join(" ", antworten.Select(antwort => antwort.Status)));
        Assert.That(antworten.Select(antwort => Antwort(antwort).GetProperty("id").GetGuid()).Distinct().Count(), Is.EqualTo(1));
        Assert.That(await fall.AnzahlImKopfAsync(Zu), Is.EqualTo(1));
        await fall.WennDerServerGeordnetBeendetWirdAsync();
        Assert.That(fall.Konsolenprotokoll().Select(zeile => zeile.Roh), Has.None.Contain(marke), "auch ein Wettlauf schreibt den Schlüsselwert in keine Zeile");
        Assert.That(fall.Konsolenprotokoll().Count(zeile => zeile.Ereignis == "anfrage.fehlgeschlagen"), Is.Zero, "kein 5xx");
    }

    [Test]
    public async Task Wenn_ein_key_gesendet_wird_dann_steht_im_Protokoll_nur_die_Laenge_nie_der_Wortlaut_und_der_Treffer_hat_seine_eigene_Zeile()
    {
        const string marke = "Schluessel-Zebra-4711";
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync(logStufe: "Debug");
        var mi = await fall.MiAsync();
        await fall.WennEinClientDenRumpfSendetAsync(mi, Rumpf(marke));
        await fall.WennEinClientDenRumpfSendetAsync(mi, Rumpf(marke));
        await fall.WennEinClientDenRumpfSendetAsync(mi, Rumpf("\u3164" + marke + "\u3164 \n"));
        await fall.WennDerServerGeordnetBeendetWirdAsync();

        var protokoll = fall.Konsolenprotokoll();

        var angelegt = protokoll.Single(zeile => zeile.Ereignis == "aufgabe.angelegt");
        Assert.That(angelegt.Zahl("schluessellaenge"), Is.EqualTo(marke.Length));
        var treffer = protokoll.Where(zeile => zeile.Ereignis == "aufgabe.schluessel-getroffen").ToList();
        Assert.That(treffer, Has.Count.EqualTo(1));
        Assert.That(treffer[0].Text("wiedergeoeffnet"), Is.EqualTo("nein"));
        Assert.That(protokoll.Select(zeile => zeile.Roh), Has.None.Contain(marke), "kein Schlüsselwert in keiner Zeile");
        Assert.That(protokoll.Any(zeile => zeile.Ereignis == "aufgabe.schluessel-wettlauf"), Is.False, "ohne Wettlauf keine Wettlaufzeile");
    }

    [Test]
    public async Task Wenn_PATCH_ein_key_traegt_dann_400_anfrage_ungueltig_und_der_Schluessel_der_Karte_bleibt()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();
        var angelegt = Antwort(await fall.WennEinClientDenRumpfSendetAsync(mi, Rumpf("k4")));
        var aufgabe = angelegt.GetProperty("id").GetGuid();

        var antwort = await new AufgabeApi(fall.Instanz).RufeKennungMitMethodeAsync(HttpMethod.Patch, mi, aufgabe.ToString(), """{"key":"anders"}""");
        var wieder = await fall.WennEinClientDenRumpfSendetAsync(mi, Rumpf("k4"));

        var k5 = await fall.WennEinClientDenRumpfSendetAsync(mi, Rumpf("k5"));

        AufgabeAnlegen.DannWurdeAbgewiesen(antwort, 400, "anfrage.ungueltig");
        Assert.That(wieder.Status, Is.EqualTo(200));
        Assert.That(Antwort(wieder).GetProperty("id").GetGuid(), Is.EqualTo(aufgabe));
        Assert.That(k5.Status, Is.EqualTo(201), "k5 gehört der Karte nicht, es entsteht eine neue");
        Assert.That(Antwort(k5).GetProperty("id").GetGuid(), Is.Not.EqualTo(aufgabe));
    }

    [Test]
    public async Task Wenn_Key_gross_geschrieben_gesendet_wird_dann_ist_es_ein_unbekanntes_Feld_und_kein_Schluessel()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();

        var grossKey = await fall.WennEinClientDenRumpfSendetAsync(mi, """{"titel":"T","board":"entwicklung","zustaendige":["mi"],"Key":"k4"}""");
        var nochmal = await fall.WennEinClientDenRumpfSendetAsync(mi, """{"titel":"T","board":"entwicklung","zustaendige":["mi"],"Key":"k4"}""");

        Assert.That((grossKey.Status, nochmal.Status), Is.EqualTo((201, 201)), "Key ist ein unbekanntes Feld, kein Schlüssel");
        Assert.That(grossKey.Inhalt, Does.Not.Contain("\"key\""));
    }

    [Test]
    public async Task Wenn_die_API_beschrieben_wird_dann_nennt_POST_Aufgaben_das_Feld_key_die_Antwort_200_und_key_ungueltig_und_die_Groessen_halten_die_Grenzen()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var api = new BeschreibungApi(fall.Instanz);

        var dokument = await api.DokumentAsync();
        var kurz = await api.ListeAsync();
        var voll = await api.ListeAsync("?format=voll");

        var post = dokument.GetProperty("paths").GetProperty("/api/aufgaben").GetProperty("post");
        Assert.That(post.GetProperty("responses").TryGetProperty("200", out _), Is.True, "die Antwort 200 des Treffers");
        Assert.That(post.GetProperty("responses").TryGetProperty("201", out _), Is.True);
        Assert.That(dokument.GetRawText(), Does.Contain("key.ungueltig"));
        Assert.That(post.GetRawText(), Does.Contain("\"key\""), "der Körper nennt das Feld key");
        TestContext.Out.WriteLine($"Messung Kurzform {kurz.Koerperbytes.Length} Byte, Vollform {voll.Koerperbytes.Length} Byte (Grenzen 24576 und 49152)");
        Assert.That(kurz.Koerperbytes.Length, Is.LessThanOrEqualTo(Testsprache.Api.Endpunktgrenzen.Kurzformschwelle));
        Assert.That(voll.Koerperbytes.Length, Is.LessThanOrEqualTo(Testsprache.Api.Endpunktgrenzen.Vollform));
    }

    [Test]
    public async Task Wenn_der_key_ein_einzelnes_Surrogat_traegt_dann_400_anfrage_ungueltig_und_es_entsteht_nichts()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var vorher = await fall.BestandAsync();

        var antwort = await fall.WennEinClientDenRumpfSendetAsync(await fall.MiAsync(),
            "{\"titel\":\"T\",\"board\":\"entwicklung\",\"zustaendige\":[\"mi\"],\"key\":\"k\\ud800\"}");

        AufgabeAnlegen.DannWurdeAbgewiesen(antwort, 400, "anfrage.ungueltig");
        Assert.That(await fall.BestandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_derselbe_key_auf_einem_fuer_den_Aufrufer_unsichtbaren_Board_vergeben_ist_dann_legt_er_auf_seinem_Board_neu_an()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await fall.GegebenMiHatPlanungAngelegtAsync();
        var mi = await fall.MiAsync();
        Assert.That((await fall.WennEinClientDenRumpfSendetAsync(mi, Rumpf("k4", board: "planung"))).Status, Is.EqualTo(201));
        await fall.GegebenJbHatAufEntwicklungDieStufeAsync(2);

        var jb = await fall.WennEinClientDenRumpfSendetAsync(await fall.JbAsync(), Rumpf("k4"));

        Assert.That(jb.Status, Is.EqualTo(201), "der Schlüssel auf dem fremden Board ändert die Antwort nicht: " + jb.Inhalt);
        Assert.That(Antwort(jb).GetProperty("board").GetString(), Is.EqualTo("entwicklung"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_der_Rumpf_mit_key_16_KiB_ueberschreitet_dann_413_und_knapp_darunter_gilt_er(bool gestueckelt)
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();
        const string json = """{"titel":"Login reparieren","board":"entwicklung","zustaendige":["mi"],"key":"k4"}""";

        var zuGross = await fall.WennEinClientDenRumpfSendetAsync(mi, json.PadRight(16 * 1024 + 1), gestueckelt: gestueckelt);
        var genau = await fall.WennEinClientDenRumpfSendetAsync(mi, json.PadRight(16 * 1024), gestueckelt: gestueckelt);

        AufgabeAnlegen.DannWurdeAbgewiesen(zuGross, 413, "anfrage.zu-gross");
        Assert.That(genau.Status, Is.EqualTo(201), genau.Inhalt);
    }
}
