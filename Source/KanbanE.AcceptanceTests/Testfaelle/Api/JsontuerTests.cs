using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Api.Koerper;

namespace KanbanE.AcceptanceTests.Testfaelle.Api;

// R00060 K1, K2, K6 und Angriffsmatrix I0207 A, B, C, D, G, H an „Aufgabe anlegen“ (Linie L2, roher Körper).
[TestFixture]
[Category("Akzeptanz")]
public sealed class JsontuerTests
{
    private const string AnfrageUngueltig = "anfrage.ungueltig";
    private const string Zuerledigen = "Zu erledigen";

    [Test]
    public async Task Wenn_ein_Agent_ein_abgeschnittenes_Emoji_in_Zustaendigen_oder_Titel_sendet_dann_400_und_nichts_halb_angelegt()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await fall.GegebenAufgabenAsync("A", "B", "C");
        var mi = await fall.MiAsync();
        var bestand = await fall.BestandAsync();

        var zustaendigeAllein = await fall.WennEinClientDieBytesSendetAsync(mi, Text("""{"titel":"t","board":"entwicklung","zustaendige":["\ud800"]}"""));
        var zustaendigeMitText = await fall.WennEinClientDieBytesSendetAsync(mi, Text("""{"titel":"t","board":"entwicklung","zustaendige":["mi\ud800"]}"""));
        var titel = await fall.WennEinClientDieBytesSendetAsync(mi, Text("""{"titel":"\ud800","board":"entwicklung"}"""));

        AufgabeAnlegen.DannWurdeAbgewiesen(zustaendigeAllein, 400, AnfrageUngueltig);
        AufgabeAnlegen.DannWurdeAbgewiesen(zustaendigeMitText, 400, AnfrageUngueltig);
        AufgabeAnlegen.DannWurdeAbgewiesen(titel, 400, AnfrageUngueltig);
        Assert.That(await fall.BestandAsync(), Is.EqualTo(bestand));
        Assert.That(await fall.KartenAsync(Zuerledigen), Has.Count.EqualTo(3));
    }

    [Test]
    public async Task Wenn_ein_Agent_ein_ganzes_Emoji_maskiert_und_roh_sendet_dann_entstehen_zwei_Aufgaben_mit_dem_Emoji()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await fall.GegebenAufgabenAsync("A", "B", "C");
        var mi = await fall.MiAsync();

        var maskiert = await fall.WennEinClientDieBytesSendetAsync(mi, Text("""{"titel":"\ud83d\ude00","board":"entwicklung"}"""));
        var roh = await fall.WennEinClientDieBytesSendetAsync(mi, MitRohenBytes("{\"titel\":\"", "F0 9F 98 80", "\",\"board\":\"entwicklung\"}"));

        AufgabeAnlegen.DannIstAngelegt(maskiert, "entwicklung#4", "\U0001F600", Zuerledigen);
        AufgabeAnlegen.DannIstAngelegt(roh, "entwicklung#5", "\U0001F600", Zuerledigen);
        Assert.That(await fall.KartenAsync(Zuerledigen), Has.Count.EqualTo(5));
    }

    // Matrix A in L2: jede Variante ungültigen Unicodes im Titel.
    [Test]
    public async Task Wenn_der_Titel_in_irgendeiner_Form_kein_gueltiges_Unicode_ist_dann_400_anfrage_ungueltig_und_Bestand_gleich()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();
        var bestand = await fall.BestandAsync();
        (string Fall, byte[] Koerper)[] varianten =
        [
            ("A1", Titel("\\ud800")), ("A1", Titel("\\ud83d")), ("A2", Titel("\\udc00")), ("A2", Titel("\\ude00")),
            ("A3", Titel("\\ude00\\ud83d")), ("A4", Titel("\\ud83dA")), ("A4", Titel("a\\ud83d")),
            ("A5", MitRohenBytes("""{"board":"entwicklung","titel":"\ud83d""", "ED B8 80", "\"}")),
            ("A6", RoherTitel("ED A0 80")), ("A7", RoherTitel("ED A0 BD ED B8 80")), ("A8", RoherTitel("C0 AF")), ("A8", RoherTitel("E0 80 AF")),
            ("A9", RoherTitel("F0 9F 98")), ("A10", RoherTitel("FF")), ("A10", RoherTitel("F4 90 80 80")),
            ("A11", MitRohenBytes("{\"board\":\"entwicklung\",\"titel\":\"t\"", "FF", "}"))
        ];

        foreach (var (name, koerper) in varianten)
        {
            AufgabeAnlegen.DannWurdeAbgewiesen(await fall.WennEinClientDieBytesSendetAsync(mi, koerper), 400, AnfrageUngueltig);
            Assert.That(await fall.BestandAsync(), Is.EqualTo(bestand), name);
        }

        AufgabeAnlegen.DannIstAngelegt(await fall.WennEinClientDieBytesSendetAsync(mi, Text("""{"titel":"t","board":"entwicklung"}""")),
            "entwicklung#1", "t", Zuerledigen);
    }

    // Matrix B: jede Stelle im Körper, auch Felder, die der Weg nie liest; K2.
    [Test]
    public async Task Wenn_das_Ersatzzeichen_an_irgendeiner_Stelle_des_Koerpers_steht_dann_400_anfrage_ungueltig_und_Bestand_gleich()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await fall.GegebenAufgabenAsync("A", "B", "C");
        var mi = await fall.MiAsync();
        var bestand = await fall.BestandAsync();
        var tief = string.Concat(Enumerable.Repeat("[", 61)) + """{"y":["\ud800"]}""" + string.Concat(Enumerable.Repeat("]", 61));
        (string Fall, byte[] Koerper)[] stellen =
        [
            ("B1 Wert", Text("""{"titel":"\ud800","board":"entwicklung"}""")),
            ("B2 Liste", Text("""{"titel":"t","board":"entwicklung","zustaendige":["\ud800"]}""")),
            ("B3 Name vorn", Text("""{"\ud83d":"a","titel":"t","board":"entwicklung"}""")),
            ("B4 Name hinten", Text("""{"titel":"t","board":"entwicklung","\ud83d":"a"}""")),
            ("B5 Name roh", MitRohenBytes("{\"", "ED A0 80", "\":1,\"titel\":\"t\",\"board\":\"entwicklung\"}")),
            ("B6 ungelesenes Feld", Text("""{"titel":"t","board":"entwicklung","x":"\ud800"}""")),
            ("B7 Tiefe 63", Text("""{"titel":"t","board":"entwicklung","x":""" + tief + "}")),
            ("B8 Doppelfeld ungültig zuerst", Text("""{"titel":"\ud800","titel":"t","board":"entwicklung"}""")),
            ("B9 Doppelfeld ungültig zuletzt", Text("""{"titel":"t","titel":"\ud800","board":"entwicklung"}""")),
            ("B10 Name mit Surrogat und Nullzeichen im Titel", Text("""{"\ud83d":1,"titel":"a\u0000","board":"entwicklung"}""")),
            ("K2 roh Surrogat im Titel", RoherTitel("ED A0 80")),
            ("K2 roh überlang im Titel", RoherTitel("C0 AF")),
            ("K2 roh abgeschnitten im Titel", RoherTitel("F0 9F 98"))
        ];

        foreach (var (name, koerper) in stellen)
        {
            var antwort = await fall.WennEinClientDieBytesSendetAsync(mi, koerper);

            Assert.That(antwort.Status, Is.EqualTo(400), $"{name}: {antwort.Inhalt}");
            Assert.That(antwort.Inhalt, Is.EqualTo("""{"fehler":"anfrage.ungueltig"}"""), $"{name}: H3 nur der Code, kein Echo");
            Assert.That(await fall.BestandAsync(), Is.EqualTo(bestand), name);
        }

        Assert.That(await fall.KartenAsync(Zuerledigen), Has.Count.EqualTo(3));
    }

    // Matrix C: Tür und Parser sehen dasselbe.
    [Test]
    public async Task Wenn_der_Koerper_an_die_Strukturgrenzen_geht_dann_nimmt_die_Tuer_genau_das_an_was_der_Parser_annimmt()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();
        var tiefe64 = string.Concat(Enumerable.Repeat("[", 62)) + "[\"a\"]" + string.Concat(Enumerable.Repeat("]", 62));
        var tiefe65 = "[" + tiefe64 + "]";

        var c1 = await fall.WennEinClientDieBytesSendetAsync(mi, Text("""{"titel":"t","board":"entwicklung","x":""" + tiefe64 + "}"));
        var c2 = await fall.WennEinClientDieBytesSendetAsync(mi, Text("""{"titel":"t","board":"entwicklung","x":""" + tiefe65 + "}"));
        var kommentar = await fall.WennEinClientDieBytesSendetAsync(mi, Text("""{"titel":"t","board":"entwicklung" /* \ud800 */}"""));
        var kommaAmEnde = await fall.WennEinClientDieBytesSendetAsync(mi, Text("""{"titel":"t","board":"entwicklung",}"""));
        var bom = await fall.WennEinClientDieBytesSendetAsync(mi, MitRohenBytes("", "EF BB BF", """{"titel":"t","board":"entwicklung"}"""));
        var liste = await fall.WennEinClientDieBytesSendetAsync(mi, Text("""["\ud800"]"""));
        var text = await fall.WennEinClientDieBytesSendetAsync(mi, Text("\"\\ud800\""));

        AufgabeAnlegen.DannIstAngelegt(c1, "entwicklung#1", "t", Zuerledigen);
        foreach (var antwort in new[] { c2, kommentar, kommaAmEnde, bom, liste, text })
        {
            AufgabeAnlegen.DannWurdeAbgewiesen(antwort, 400, AnfrageUngueltig);
        }

        Assert.That(await fall.KartenAsync(Zuerledigen), Has.Count.EqualTo(1));
    }

    // Matrix D: die Tür steht hinter Anmeldung, Herkunft, Inhaltstyp und Größe; ihr Urteil verrät weder Board noch Recht.
    [Test]
    public async Task Wenn_ein_kaputter_Koerper_auf_eine_fruehere_Abweisung_trifft_dann_gewinnt_die_fruehere_und_die_Tuer_ist_kein_Orakel()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await fall.GegebenMiHatPlanungAngelegtAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        const string kaputt = """{"titel":"\ud800","board":"entwicklung","zustaendige":["\ud800"]}""";
        var bestand = await fall.BestandAsync();

        AufgabeAnlegen.DannWurdeAbgewiesen(await fall.WennEinClientDenRumpfSendetAsync(null, kaputt), 401, "anmeldung.erforderlich");
        AufgabeAnlegen.DannWurdeAbgewiesen(await fall.WennEinClientDenRumpfSendetAsync(mi, kaputt, "text/plain"), 415, "anfrage.kein-json");
        AufgabeAnlegen.DannWurdeAbgewiesen(await fall.WennEinClientDenRumpfSendetAsync(mi, kaputt, "application/json; charset=utf-16"), 415, "anfrage.kein-json");
        AufgabeAnlegen.DannWurdeAbgewiesen(await fall.WennEinClientDenRumpfSendetAsync(mi, kaputt.PadRight(16 * 1024 + 1)), 413, "anfrage.zu-gross");
        AufgabeAnlegen.DannWurdeAbgewiesen(await fall.WennEinClientDenRumpfSendetAsync(mi, kaputt.PadRight(17 * 1024), gestueckelt: true), 413, "anfrage.zu-gross");
        AufgabeAnlegen.DannWurdeAbgewiesen(await fall.WennEinClientDenRumpfSendetAsync(mi, kaputt, gestueckelt: true), 400, AnfrageUngueltig);
        AufgabeAnlegen.DannWurdeAbgewiesen(await fall.WennEinClientDenRumpfSendetAsync(mi, kaputt, herkunft: "https://fremd.example"), 403, "herkunft.unzulaessig");
        var antwortenOhneRecht = new List<Apiantwort>();
        foreach (var board in new[] { "entwicklung", "planung", "gibt-es-nicht" })
        {
            antwortenOhneRecht.Add(await fall.WennEinClientDenRumpfSendetAsync(jb, kaputt.Replace("entwicklung", board, StringComparison.Ordinal)));
        }

        Assert.That(antwortenOhneRecht.Select(antwort => (antwort.Status, antwort.Inhalt)).Distinct().ToArray(),
            Is.EqualTo(new[] { (400, """{"fehler":"anfrage.ungueltig"}""") }), "D11 gleiche Antwort für eigenes, fremdes und fehlendes Board");
        AufgabeAnlegen.DannWurdeAbgewiesen(await fall.WennEinClientAnlegtAsync(jb, "t", "gibt-es-nicht"), 404, "board.nicht-gefunden");
        foreach (var board in new[] { "entwicklung", "planung" })
        {
            var kontrolle = await fall.WennEinClientAnlegtAsync(jb, "t", board);
            Assert.That(kontrolle.Status, Is.AnyOf(403, 404), $"D11-K {board}: {kontrolle.Inhalt}");
        }

        Assert.That(await fall.BestandAsync(), Is.EqualTo(bestand));
    }

    // Matrix G: gültiger Text antwortet wie bisher.
    [Test]
    public async Task Wenn_der_Titel_gueltiges_Unicode_mit_Kombinationszeichen_Nichtzeichen_oder_Emoji_Folge_traegt_dann_wird_er_angelegt_wie_bisher()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();
        (string Gesendet, string Gespeichert)[] titel =
        [
            ("e\\u0301", "\u00e9"),
            ("a\\u0308\\u0301", "\u00e4\u0301"),
            ("a\\uffff", "a\uffff"),
            ("\\ud83d\\udc68\\u200d\\ud83d\\udc69\\u200d\\ud83d\\udc67 \\u2764\\ufe0f", "\U0001F468\u200d\U0001F469\u200d\U0001F467 \u2764\ufe0f")
        ];

        var nummer = 0;
        foreach (var (gesendet, gespeichert) in titel)
        {
            nummer++;
            var antwort = await fall.WennEinClientDieBytesSendetAsync(mi, Titel(gesendet));
            AufgabeAnlegen.DannIstAngelegt(antwort, $"entwicklung#{nummer}", gespeichert, Zuerledigen);
        }
    }

    // K6, Matrix H1/H2: die Abweisung steht im Protokoll mit Ursache, das Markenwort nirgends.
    [Test]
    public async Task Wenn_Zwiebelkuchen_mit_Ersatzzeichen_im_Titel_oder_Feldnamen_kommt_dann_steht_die_Abweisung_ohne_das_Wort_im_Protokoll()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await fall.MiAsync();

        var imTitel = await fall.WennEinClientDieBytesSendetAsync(mi, Text("""{"titel":"Zwiebelkuchen\ud800","board":"entwicklung"}"""));
        var imNamen = await fall.WennEinClientDieBytesSendetAsync(mi, Text("""{"Zwiebelkuchen\ud800":1,"titel":"t","board":"entwicklung"}"""));

        AufgabeAnlegen.DannWurdeAbgewiesen(imTitel, 400, AnfrageUngueltig);
        AufgabeAnlegen.DannWurdeAbgewiesen(imNamen, 400, AnfrageUngueltig);
        await fall.ProtokollEnthaeltAsync(_ => AbweisungenDerTuer(fall) >= 2);
        Assert.That(AbweisungenDerTuer(fall), Is.EqualTo(2), "Positivkontrolle: beide Abweisungen stehen im Mitschnitt");
        var mitschnitt = fall.Konsolenprotokoll().Concat(fall.Dateiprotokoll()).Select(zeile => zeile.Roh).ToArray();
        Assert.That(mitschnitt, Is.Not.Empty);
        Assert.That(mitschnitt.Where(zeile => zeile.Contains("Zwiebelkuchen", StringComparison.Ordinal)), Is.Empty);
        Assert.That(fall.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anfrage.fehlgeschlagen"), Is.Empty);
    }

    private static int AbweisungenDerTuer(AufgabeAnlegen fall) => fall.Konsolenprotokoll()
        .Count(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Zahl("status") == 400 && zeile.Text("grund") == AnfrageUngueltig);

    private static byte[] Titel(string maskiert) => Text($$"""{"board":"entwicklung","titel":"{{maskiert}}"}""");

    private static byte[] RoherTitel(string hex) => MitRohenBytes("{\"board\":\"entwicklung\",\"titel\":\"", hex, "\"}");
}
