using System.Text;
using KanbanE.AcceptanceTests.Testsprache.Agenten;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Ziehen;

// Angriffsmatrix I0038 (L2: das echte Programm), Teil 3: Körper und Übertragung des Weges Ziehen (E2 chunked bis 32 MiB ohne Puffern, E3 Tröpfeln unter HTTP/1.1, E4/E5 Rahmen,
// E8 HTTP/2) und Protokoll (F1–F3: weder Kennung noch Spaltenname in irgendeiner Zeile). Jede Abweisung prüft, dass nichts gezogen wurde, die Positivkontrolle läuft im selben Test.
[TestFixture]
[Category("Akzeptanz")]
public sealed class ZiehenTransportApiTests
{
    private const string Pfad = "/api/boards/entwicklung/ziehen";
    private const string Instanz = "X-KanbanE-Instanz: lauf-7";
    private const string Marke = "zqx7marke";

    [Test]
    public async Task E2_Gestueckelt_bis_32_MiB_wird_abgewiesen_ohne_den_Koerper_zu_puffern_und_ein_kleiner_gestueckelter_Koerper_kommt_durch()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var kontrolle = await LiefereAsync(fall, Gestueckelt(fall, "16\r\n{\"von\":\"Zu erledigen\"}\r\n0\r\n\r\n", Instanz));
        Assert.That(kontrolle.Status, Is.EqualTo(200), "Positivkontrolle: ein kleiner gestückelter Körper wird gelesen: " + kontrolle.RohAntwort);
        var vorher = await fall.ZugzustandAsync();

        var einMebibyte = await LiefereAsync(fall, Gestueckelt(fall, GrosserChunkKoerper(1), Instanz));
        Assert.That(einMebibyte.Status, Is.EqualTo(413), "E2 chunked 1 MiB: " + einMebibyte.RohAntwort);
        Assert.That(einMebibyte.Koerper.Trim(), Is.EqualTo("{\"fehler\":\"anfrage.zu-gross\"}"));

        var speicherVorher = Prozessspeicher.AnonymResidentInByte(fall.Keys.Instanz.ProzessId);
        var gross = await LiefereAsync(fall, Gestueckelt(fall, GrosserChunkKoerper(32), Instanz));
        var zuwachs = Prozessspeicher.AnonymResidentInByte(fall.Keys.Instanz.ProzessId) - speicherVorher;

        Assert.That(gross.Status, Is.AnyOf(413, 0), "E2 chunked 32 MiB: abgewiesen oder Verbindung beendet, nie 200/204");
        Prozessspeicher.PruefeGegenVollpufferung(zuwachs);
        Assert.That(await fall.ZugzustandAsync(), Is.EqualTo(vorher), "nichts gezogen");
        Assert.That(fall.Keys.Instanz.Konsolenprotokoll().Any(zeile => zeile.Stufe == "Error"), Is.False);
    }

    [Test]
    public async Task E4_E5_Ein_kaputter_Chunk_und_Expect_mit_16385_Byte_weisen_ab_ohne_zu_ziehen()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var vorher = await fall.ZugzustandAsync();

        var kaputt = await LiefereAsync(fall, Gestueckelt(fall, "zz\r\n{}\r\n0\r\n\r\n", Instanz));
        Assert.That(kaputt.Status, Is.EqualTo(400), kaputt.RohAntwort);
        Assert.That(kaputt.Koerper.Trim(), Is.EqualTo("{\"fehler\":\"anfrage.ungueltig\"}"));

        var zuGross = await LiefereAsync(fall, Lieferung(fall, "x", Instanz, "Content-Length: 16385", "Expect: 100-continue") with { ErwartetFortsetzung = true });
        Assert.That(zuGross.Status, Is.EqualTo(413), zuGross.RohAntwort);
        Assert.That(zuGross.HatteFortsetzung, Is.False, "E5 vor dem Körper abgewiesen: nie 100 Continue für einen zu großen Körper");

        Assert.That(await fall.ZugzustandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task E3_Troepfelnder_Koerper_ueber_HTTP_1_1_wird_mit_408_abgewiesen_waehrend_ein_anderer_Zug_schnell_antwortet_und_nichts_ist_gezogen()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var koerper = new string(' ', 8000) + "{\"von\":\"Zu erledigen\"}";
        var lieferung = Lieferung(fall, koerper, Instanz, "Content-Length: 8023") with { BytesJeTakt = 1, TaktInMillisekunden = 200 };

        var langsam = LiefereAsync(fall, lieferung);
        await Task.Delay(1500);
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        var anderer = await fall.ZieheVonAsync(fall.Factory, "entw", AlsAgent.ErsteSpalte, "lauf-8");
        uhr.Stop();
        var zustandDanach = await fall.ZugzustandAsync();
        var ergebnis = await langsam;

        Assert.That(anderer.Status, Is.EqualTo(200), "ein anderer Zug während des Tröpfelns: " + anderer.Inhalt);
        Assert.That(uhr.Elapsed, Is.LessThan(TimeSpan.FromSeconds(5)), "ein tröpfelnder Körper hält keine Sperre und keinen Worker fest");
        Assert.That(ergebnis.Status, Is.EqualTo(408), ergebnis.RohAntwort);
        Assert.That(ergebnis.Koerper.Trim(), Is.EqualTo("{\"fehler\":\"anfrage.zu-langsam\"}"));
        Assert.That(await fall.ZugzustandAsync(), Is.EqualTo(zustandDanach), "der Tröpfler hat nichts gezogen");
        Assert.That(fall.Keys.Instanz.Konsolenausgabe().Any(zeile => zeile.Contains("Zu erledigen", StringComparison.Ordinal)), Is.False, "der Körper steht nie im Protokoll");
    }

    [Test]
    public async Task E8_Troepfelnder_Koerper_ueber_HTTP_2_wird_mit_408_abgewiesen_und_nichts_ist_gezogen()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var vorher = await fall.ZugzustandAsync();
        var koerper = new string(' ', 16_000) + "{\"von\":\"Zu erledigen\"}";
        var cookie = await fall.SitzungVonMiAsync();

        var status = await fall.Keys.Instanz.SendeHttp2TroepfelndAsync(Pfad, Encoding.UTF8.GetBytes(koerper), 60, 100, 0, budgetInSekunden: 40, cookie: cookie);

        Assert.That(status, Is.EqualTo(408), "408 zu langsam binnen der Frist");
        Assert.That(await fall.ZugzustandAsync(), Is.EqualTo(vorher));
        Assert.That(fall.Keys.Instanz.Konsolenprotokoll().Any(zeile => zeile.Ereignis == "anfrage.beantwortet" && zeile.Zahl("status") >= 500), Is.False, "nie 5xx");
    }

    [Test]
    public async Task F1_F2_F3_Weder_Kennung_noch_Spaltenname_noch_Wer_stehen_in_irgendeiner_Zeile_und_die_Zeilen_des_Weges_sind_da()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.LiesTextAsync($"UPDATE dbo.Spalte SET Name = N'{Marke}-spalte' WHERE Name = N'Zu erledigen'; SELECT 0");
        var kennung = Marke + "-lauf";

        var gezogen = await fall.ZieheVonAsync(fall.Factory, "entw", Marke + "-spalte", kennung);
        var leer = await fall.ZieheVonAsync(fall.Factory, "entw", "In Arbeit", kennung + "2");
        var abgewiesenSpalte = await fall.ZieheVonAsync(fall.Factory, "entw", Marke + "-gibtesnicht", kennung);
        var abgewiesenKennung = await fall.ZieheVonAsync(fall.Factory, "entw", Marke + "-spalte", Marke + " lauf");
        var abgewiesenBoard = await fall.ZieheAufPfadAsync("/api/boards/" + Marke + "-board/ziehen", fall.Factory, "entw", "{\"von\":\"" + Marke + "-spalte\"}", kennung);

        Assert.That(gezogen.Status, Is.EqualTo(200), gezogen.Inhalt);
        Assert.That(leer.Status, Is.EqualTo(204), leer.Inhalt);
        Assert.That(new[] { abgewiesenSpalte.Status, abgewiesenKennung.Status, abgewiesenBoard.Status }, Is.EqualTo(new[] { 400, 400, 404 }));
        var konsole = fall.Keys.Instanz.Konsolenausgabe();
        var datei = fall.Keys.Instanz.Dateiprotokoll().Select(zeile => zeile.Roh).ToList();
        Assert.That(konsole, Has.None.Contains(Marke).IgnoreCase, "Konsole");
        Assert.That(datei, Has.None.Contains(Marke).IgnoreCase, "Protokolldatei");
        var zeilen = fall.Keys.Instanz.Konsolenprotokoll();
        Assert.That(zeilen.Select(zeile => zeile.Ereignis), Has.Member("aufgabe.gezogen").And.Member("aufgabe.ziehen-leer").And.Member("aufgabe.ziehen-abgewiesen"),
            "Positivkontrolle: die Zeilen des Weges sind da");
        Assert.That(zeilen.First(zeile => zeile.Ereignis == "aufgabe.gezogen").Zahl("instanzlaenge"), Is.EqualTo(kennung.Length), "nur die Länge der Kennung");
    }

    private static string GrosserChunkKoerper(int mebibyte)
    {
        var stuecke = new StringBuilder();
        for (var index = 0; index < mebibyte * 256; index++)
        {
            stuecke.Append("1000\r\n").Append(new string('x', 4096)).Append("\r\n");
        }

        return stuecke.Append("0\r\n\r\n").ToString();
    }

    private static Koerperlieferung Lieferung(AlsAgent fall, string rumpf, params string[] kopfzeilen) =>
        new("POST", Pfad, ["Content-Type: application/json", $"Authorization: {fall.Factory}", "X-KanbanE-Wer: entw", .. kopfzeilen], Encoding.UTF8.GetBytes(rumpf));

    private static Koerperlieferung Gestueckelt(AlsAgent fall, string rohRumpf, params string[] kopfzeilen) =>
        Lieferung(fall, rohRumpf, [.. kopfzeilen, "Transfer-Encoding: chunked"]);

    // Liefert und wartet, bis der Server die Anfrage beendet hat (Zeile `anfrage.beantwortet`): erst dann ist das Protokoll vollständig.
    private static async Task<Lieferergebnis> LiefereAsync(AlsAgent fall, Koerperlieferung lieferung)
    {
        int Beantwortete() => fall.Keys.Instanz.Konsolenprotokoll().Count(zeile => zeile.Ereignis == "anfrage.beantwortet" && zeile.Text("methode") == "POST" && zeile.Zahl("pfad_laenge") == Pfad.Length);
        var vorher = Beantwortete();
        var ergebnis = await fall.Keys.Instanz.LiefereKoerperAsync(lieferung);
        var ende = DateTime.UtcNow.AddSeconds(15);
        while (Beantwortete() <= vorher && DateTime.UtcNow < ende)
        {
            await Task.Delay(50);
        }

        Assert.That(Beantwortete(), Is.GreaterThan(vorher), "Der Server hat die Anfrage nicht beendet.");
        return ergebnis;
    }
}
