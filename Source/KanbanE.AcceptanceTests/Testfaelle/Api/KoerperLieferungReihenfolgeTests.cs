using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Api;

// R00075 / I0221: Die Reihenfolge Herkunft, Ausweis, Recht, Körper bleibt, wie sie war: ein getröpfelter Körper verschiebt keine Prüfung
// und gibt kein Orakel her. Dazu die Lieferarten, die nicht über den Mengenvergleich der Wege laufen (Chunked, Expect, HTTP/2, Flut).
[TestFixture]
internal sealed class KoerperLieferungReihenfolgeTests
{
    private const int Gross = 4096;

    private static string Leer(int laenge) => new(' ', laenge);

    [Test]
    public async Task B4_Wenn_gueltige_Chunks_mit_5_Bytes_je_Sekunde_kommen_dann_408_zu_langsam()
    {
        await using var fall = await Koerpertransport.GegebenMiMitEinemBoardAsync();
        // Je Chunk ein Leerzeichen, sechs Bytes auf der Leitung.
        var rahmen = string.Concat(Enumerable.Repeat("1\r\n \r\n", 800));
        var lieferung = Koerpertransport.Gestueckelt(Koerpertransport.Anmeldeweg, null, rahmen, Koerpertransport.FuenfBytesJeSekunde);

        var antwort = await fall.WennGeliefertWirdAsync(lieferung);

        fall.DannIstAbgewiesen(antwort, 408, Koerpertransport.ZuLangsam);
        fall.DannSteht_je_Abweisung_genau_eine_Zeile_und_kein_Fehler(1, 408, Koerpertransport.ZuLangsam);
    }

    [Test]
    public async Task B5_Wenn_nach_Expect_100_continue_mit_5_Bytes_je_Sekunde_getroepfelt_wird_dann_100_und_dann_408()
    {
        await using var fall = await Koerpertransport.GegebenMiMitEinemBoardAsync();
        var lieferung = Koerpertransport.MitInhaltslaenge(Koerpertransport.Anmeldeweg, null, "{\"anmeldename\":\"mi\",\"passwort\":\"" + Leer(Gross), Gross,
            Koerpertransport.FuenfBytesJeSekunde, "POST", "Expect: 100-continue") with { ErwartetFortsetzung = true };

        var antwort = await fall.WennGeliefertWirdAsync(lieferung);

        Assert.That(antwort.HatteFortsetzung, Is.True, "Erst „100 Continue“, dann der Körper.");
        fall.DannIstAbgewiesen(antwort, 408, Koerpertransport.ZuLangsam);
        fall.DannSteht_keine_Fehlerzeile();
    }

    [Test]
    public async Task B16_Wenn_der_Rahmen_kaputt_ist_dann_gibt_es_nur_eine_Antwort_und_die_angehaengte_Anfrage_bleibt_unbeantwortet()
    {
        await using var fall = await Koerpertransport.GegebenMiMitEinemBoardAsync();
        var angehaengt = "GET /api/instanz HTTP/1.1\r\nHost: 127.0.0.1\r\n\r\n";
        var lieferung = Koerpertransport.Gestueckelt(Koerpertransport.Anmeldeweg, null, "zz\r\n" + angehaengt);

        var antwort = await fall.WennGeliefertWirdAsync(lieferung);

        Assert.That(antwort.Status, Is.EqualTo(400), antwort.RohAntwort);
        Assert.That(antwort.AnzahlAntworten, Is.EqualTo(1), antwort.RohAntwort);
        Assert.That(antwort.HatKopfzeile("Connection: close"), Is.True);
        fall.DannSteht_keine_Fehlerzeile();
    }

    [Test]
    public async Task O1_Ohne_Ausweis_antwortet_jeder_Weg_sofort_401_gleich_und_nie_408()
    {
        await using var fall = await Koerpertransport.GegebenMiMitEinemBoardAsync();
        var wege = new[] { (Koerpertransport.Boardweg, "POST"), ("/api/gibt-es-nicht", "POST"), (Koerpertransport.Einrichtungsweg, "POST") };

        var antworten = await Task.WhenAll(wege.Select(weg => fall.WennGeliefertWirdAsync(
            Koerpertransport.MitInhaltslaenge(weg.Item1, null, "{" + Leer(Gross), Gross, Koerpertransport.FuenfBytesJeSekunde, weg.Item2))));

        Assert.That(antworten.Select(antwort => antwort.Status), Is.All.EqualTo(401), string.Join('\n', antworten.Select(antwort => antwort.RohAntwort)));
        Assert.That(antworten.Select(antwort => antwort.Koerper).Distinct().Single().Trim(), Is.EqualTo("""{"fehler":"anmeldung.erforderlich"}"""));
        Assert.That(fall.Protokoll().Any(zeile => zeile.Text("grund") == Koerpertransport.ZuLangsam), Is.False, "der Körper wird nie gelesen");
    }

    [Test]
    public async Task O2_Eine_fremde_Herkunft_antwortet_sofort_403_und_nie_408()
    {
        await using var fall = await Koerpertransport.GegebenMiMitEinemBoardAsync();
        var lieferung = Koerpertransport.MitInhaltslaenge(Koerpertransport.Boardweg, fall.Cookie, "{" + Leer(Gross), Gross,
            Koerpertransport.FuenfBytesJeSekunde, "POST", "Origin: https://boese.example", "Sec-Fetch-Site: cross-site");

        var antwort = await fall.WennGeliefertWirdAsync(lieferung);

        Assert.That((antwort.Status, antwort.Koerper.Trim()), Is.EqualTo((403, """{"fehler":"herkunft.unzulaessig"}""")), antwort.RohAntwort);
        Assert.That(await fall.BoardzahlAsync(), Is.EqualTo(1));
    }

    [Test]
    public async Task O4_O5_O6_Recht_und_Lesen_vor_dem_Board_bleiben_wie_sie_waren_und_nichts_wird_geschrieben()
    {
        await using var fall = await Koerpertransport.GegebenMiMitEinemBoardAsync();
        await fall.GegebenEinFremdesBoardAsync("Personal");
        var koerper = "{" + Leer(Gross - 1);
        Koerperlieferung Rechte(string slug, string weg) => Koerpertransport.MitInhaltslaenge($"/api/boards/{slug}/{weg}", fall.Cookie, koerper, 200,
            Koerpertransport.FuenfBytesJeSekunde, "PUT");

        var rechteUnbekannt = fall.WennGeliefertWirdAsync(Rechte("gibt-es-nicht", "rechte/x"));
        var rechteFremd = fall.WennGeliefertWirdAsync(Rechte("personal", "rechte/x"));
        var rechteEigenes = fall.WennGeliefertWirdAsync(Rechte("entwicklung", "rechte/niemand"));
        var infoUnbekannt = fall.WennGeliefertWirdAsync(Rechte("gibt-es-nicht", "info"));
        var infoFremd = fall.WennGeliefertWirdAsync(Rechte("personal", "info"));
        var infoEigenes = fall.WennGeliefertWirdAsync(Rechte("entwicklung", "info"));
        await Task.WhenAll(rechteUnbekannt, rechteFremd, rechteEigenes, infoUnbekannt, infoFremd, infoEigenes);

        var unbekannt = await rechteUnbekannt;
        var fremd = await rechteFremd;
        Assert.That((unbekannt.Status, unbekannt.Koerper.Trim()), Is.EqualTo((404, """{"fehler":"board.nicht-gefunden"}""")), unbekannt.RohAntwort);
        Assert.That((fremd.Status, fremd.Koerper), Is.EqualTo((unbekannt.Status, unbekannt.Koerper)), "unbekannt und fremd antworten gleich");
        fall.DannIstAbgewiesen(await rechteEigenes, 408, Koerpertransport.ZuLangsam);
        foreach (var info in new[] { await infoUnbekannt, await infoFremd, await infoEigenes })
        {
            fall.DannIstAbgewiesen(info, 408, Koerpertransport.ZuLangsam);
        }

        var recht = fall.Protokoll().Where(zeile => zeile.Ereignis == "recht.abgewiesen").ToList();
        Assert.That(recht.Count(zeile => zeile.Text("grund") == "board-unbekannt" && !zeile.Hat("boardId") && !zeile.Hat("boardid")), Is.EqualTo(2));
        Assert.That(recht.Count(zeile => zeile.Text("grund") == "zu-langsam" && (zeile.Hat("boardId") || zeile.Hat("boardid"))), Is.EqualTo(1));
        fall.DannSteht_keine_Fehlerzeile();
        Assert.That(await fall.BoardzahlAsync(), Is.EqualTo(1), "O7: nichts geschrieben");
    }

    [Test]
    public async Task R1_Wenn_fuenfzig_Anonyme_gleichzeitig_troepfeln_dann_50_mal_408_ohne_Fehlerzeile_und_die_Instanz_bleibt_erreichbar()
    {
        await using var fall = await Koerpertransport.GegebenMiMitEinemBoardAsync();
        var proben = Enumerable.Range(0, 50).Select(_ => fall.WennGeliefertWirdAsync(
            Koerpertransport.MitInhaltslaenge(Koerpertransport.Anmeldeweg, null, "{" + Leer(Gross), Gross, Koerpertransport.FuenfBytesJeSekunde))).ToList();

        var instanz = await fall.Instanz.RufeAsync("/api/instanz");
        var warenNochNichtFertig = proben.Any(probe => !probe.IsCompleted);
        var ergebnisse = await Task.WhenAll(proben);

        Assert.That(instanz.Status, Is.EqualTo(200));
        Assert.That(warenNochNichtFertig, Is.True, "Die Instanz antwortete, während die Proben noch liefen.");
        Assert.That(ergebnisse.Select(ergebnis => ergebnis.Status), Is.All.EqualTo(408));
        fall.DannSteht_je_Abweisung_genau_eine_Zeile_und_kein_Fehler(50, 408, Koerpertransport.ZuLangsam);
        Assert.That((await fall.WennMiSichAnmeldetAsync()).Status, Is.EqualTo(200), "C3: die Anmeldung geht nach der Flut");
    }

    [TestCase(0, TestName = "B11_HTTP2_5_Bytes_je_Sekunde")]
    [TestCase(2000, TestName = "B12_HTTP2_Abbruch_mitten_im_Upload")]
    public async Task B11_B12_Ueber_HTTP2_steht_weder_ein_500_noch_eine_Fehlerzeile(int abbruchNachMillisekunden)
    {
        await using var fall = await Koerpertransport.GegebenMiMitEinemBoardAsync();
        var rumpf = Koerperlieferung.Text("{" + Leer(Gross - 1));
        var jeTakt = abbruchNachMillisekunden == 0 ? 1 : 10;

        await fall.WennBeendetWirdAsync("POST", Koerpertransport.Anmeldeweg,
            () => fall.Instanz.SendeHttp2TroepfelndAsync(Koerpertransport.Anmeldeweg, rumpf, jeTakt, 200, abbruchNachMillisekunden));

        fall.DannSteht_keine_Fehlerzeile();
        Assert.That(fall.Protokoll().Any(zeile => zeile.Ereignis == "anfrage.beantwortet" && zeile.Zahl("status") >= 500), Is.False);
    }
}
