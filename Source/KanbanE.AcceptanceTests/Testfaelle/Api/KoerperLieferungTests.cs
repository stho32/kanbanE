using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Api;

// R00075 / I0221: Wie der Körper ankommt, ändert nie den Statuscode zu 5xx. Die Zeit bis zur 408 legt Kestrel fest (Mindestrate 240 B/s
// nach 5 s Schonfrist); der Test misst Status, Verbindung und Protokoll, keine Wanduhr, und wartet höchstens 60 s (Budget).
[TestFixture]
internal sealed class KoerperLieferungTests
{
    [Test]
    public async Task K1_Wenn_der_Boardkoerper_mit_5_Bytes_je_Sekunde_ankommt_dann_408_zu_langsam_und_kein_Board_entsteht()
    {
        await using var fall = await Koerpertransport.GegebenMiMitEinemBoardAsync();
        var lieferung = Koerpertransport.MitInhaltslaenge(Koerpertransport.Boardweg, fall.Cookie, Koerpertransport.BoardKoerper(), 8023,
            Koerpertransport.FuenfBytesJeSekunde);

        var antwort = await fall.WennGeliefertWirdAsync(lieferung);

        fall.DannIstAbgewiesen(antwort, 408, Koerpertransport.ZuLangsam);
        Assert.That(await fall.BoardzahlAsync(), Is.EqualTo(1), "Nichts wurde geschrieben.");
        fall.DannSteht_je_Abweisung_genau_eine_Zeile_und_kein_Fehler(1, 408, Koerpertransport.ZuLangsam);
        fall.DannStehtKeinWortAusDemKoerperImProtokoll(lieferung, Koerpertransport.Getroepfelt);
    }

    [Test]
    public async Task C1_Wenn_derselbe_Boardkoerper_mit_1000_Bytes_je_Sekunde_ankommt_dann_201_und_zwei_Boards()
    {
        await using var fall = await Koerpertransport.GegebenMiMitEinemBoardAsync();
        var lieferung = Koerpertransport.MitInhaltslaenge(Koerpertransport.Boardweg, fall.Cookie, Koerpertransport.BoardKoerper(), 8023,
            Koerpertransport.TausendBytesJeSekunde);

        var antwort = await fall.WennGeliefertWirdAsync(lieferung);

        Assert.That(antwort.Status, Is.EqualTo(201), antwort.RohAntwort);
        Assert.That(await fall.BoardzahlAsync(), Is.EqualTo(2));
        fall.DannSteht_keine_Fehlerzeile();
    }

    private static readonly Koerperweg[] AlleWege = [Koerperweg.Einrichtung, Koerperweg.Anmeldung, Koerperweg.Boards, Koerperweg.Rechte];

    [TestCaseSource(nameof(AlleWege))]
    public async Task B6_Wenn_die_Chunk_Laenge_kaputt_ist_dann_400_ungueltig_und_nichts_geschrieben(Koerperweg weg)
    {
        await using var fall = await Koerpertransport.GegebenAmWegAsync(weg);
        var lieferung = Koerpertransport.Gestueckelt(Koerpertransport.PfadVon(weg), fall.Cookie, "zz\r\n{}\r\n0\r\n\r\n",
            methode: Koerpertransport.MethodeVon(weg));

        var antwort = await fall.WennGeliefertWirdAsync(lieferung);

        fall.DannIstAbgewiesen(antwort, 400, Koerpertransport.Ungueltig);
        await fall.DannIstNichtsGeschriebenAsync(weg);
        fall.DannSteht_je_Abweisung_genau_eine_Zeile_und_kein_Fehler(1, 400, Koerpertransport.Ungueltig);
    }

    [TestCase(Koerperweg.Anmeldung)]
    [TestCase(Koerperweg.Rechte)]
    public async Task B7_Wenn_die_Chunk_Laenge_ueberlaeuft_dann_400_ungueltig_und_keine_Fehlerzeile(Koerperweg weg)
    {
        await using var fall = await Koerpertransport.GegebenAmWegAsync(weg);
        var lieferung = Koerpertransport.Gestueckelt(Koerpertransport.PfadVon(weg), fall.Cookie, "ffffffffffffffffffff\r\n{}\r\n0\r\n\r\n",
            methode: Koerpertransport.MethodeVon(weg));

        var antwort = await fall.WennGeliefertWirdAsync(lieferung);

        fall.DannIstAbgewiesen(antwort, 400, Koerpertransport.Ungueltig);
        fall.DannSteht_je_Abweisung_genau_eine_Zeile_und_kein_Fehler(1, 400, Koerpertransport.Ungueltig);
    }

    [Test]
    public async Task B8_P2_Wenn_der_Rahmen_auf_andere_Weise_kaputt_ist_dann_je_Variante_400_ohne_Fremdtext_im_Protokoll()
    {
        await using var fall = await Koerpertransport.GegebenAmWegAsync(Koerperweg.Anmeldung);
        var weg = Koerpertransport.Anmeldeweg;
        var lang = new string('x', 5000);
        var rahmen = new Dictionary<string, Koerperlieferung>
        {
            ["Daten länger als angekündigt"] = Koerpertransport.Gestueckelt(weg, null, "2\r\n{}XX\r\n0\r\n\r\n"),
            ["Längenangabe und Chunking zugleich"] = Koerpertransport.Gestueckelt(weg, null, "zz\r\n{}\r\n0\r\n\r\n", 0, "POST", "Content-Length: 4"),
            ["Chunk-Erweiterung über 4 KiB"] = Koerpertransport.Gestueckelt(weg, null, $"2;x={lang}\r\n{{}}\r\n0\r\n\r\n"),
            ["Fremdtext als Chunk-Länge"] = Koerpertransport.Gestueckelt(weg, null, "Marke218zz\r\n{}\r\n0\r\n\r\n")
        };

        foreach (var (name, lieferung) in rahmen)
        {
            var antwort = await fall.WennGeliefertWirdAsync(lieferung);
            Assert.That(antwort.Status, Is.EqualTo(400).Or.EqualTo(413), name + ": " + antwort.RohAntwort);
            Assert.That(antwort.AnzahlAntworten, Is.EqualTo(1), name);
        }

        fall.DannSteht_keine_Fehlerzeile();
        Assert.That(fall.Protokoll().Where(zeile => zeile.Ereignis == "anfrage.abgewiesen").Select(zeile => zeile.Text("grund")),
            Is.All.AnyOf("anfrage.ungueltig", "anfrage.zu-gross"), "der Grund ist eines der festen Wörter");
        Assert.That(fall.Instanz.Konsolenausgabe().Any(zeile => zeile.Contains("Marke218", StringComparison.Ordinal)), Is.False,
            "kein Fremdtext aus dem Rahmen in einer Zeile");
    }

    [TestCase(Koerperweg.Einrichtung)]
    [TestCase(Koerperweg.Anmeldung)]
    public async Task B10_Wenn_der_Client_mitten_im_Koerper_aufgibt_dann_steht_keine_Fehlerzeile(Koerperweg weg)
    {
        await using var fall = await Koerpertransport.GegebenAmWegAsync(weg);
        var enden = new[]
        {
            Lieferende.OhneAbschlussSchliessen, Lieferende.Zuruecksetzen, Lieferende.MitTlsAbschlussSchliessen, Lieferende.SendenBeenden
        };

        foreach (var ende in enden)
        {
            await fall.WennAbgebrochenWirdAsync(Koerpertransport.Abgebrochen(Koerpertransport.PfadVon(weg), fall.Cookie, ende));
        }

        fall.DannSteht_keine_Fehlerzeile();
        Assert.That(fall.Protokoll().Any(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Zahl("status") >= 500), Is.False);
        await fall.DannIstNichtsGeschriebenAsync(weg);
    }

    [Test]
    public async Task B14_Eine_zu_grosse_Anfrage_bleibt_413()
    {
        await using var fall = await Koerpertransport.GegebenAmWegAsync(Koerperweg.Anmeldung);
        var gross = new string('a', 20_000);
        var gestueckelt = Koerpertransport.Gestueckelt(Koerpertransport.Anmeldeweg, null, $"4e20\r\n{gross}\r\n0\r\n\r\n");
        var mitLaenge = Koerpertransport.MitInhaltslaenge(Koerpertransport.Anmeldeweg, null, gross, 20_000, 0);

        fall.DannIstAbgewiesen(await fall.WennGeliefertWirdAsync(gestueckelt), 413, "anfrage.zu-gross", verbindungIstZu: false);
        fall.DannIstAbgewiesen(await fall.WennGeliefertWirdAsync(mitLaenge), 413, "anfrage.zu-gross", verbindungIstZu: false);
        fall.DannSteht_keine_Fehlerzeile();
    }
}
