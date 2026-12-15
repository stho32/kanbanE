using System.Text;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00144 (Angriffsmatrix I0036 F2, F3, F6, F7; ADR-0098 Entscheidung 2): wie der Körper des Sammelwegs ankommt — gestückelt, widersprüchlich, im Schneckentempo, abgebrochen.
// Rohe TLS-Lieferung, weil HttpClient Rahmen und Abbruch selbst normalisiert. Nie 5xx, nie etwas geschrieben, wo abgewiesen wird.
[TestFixture]
[Category("Akzeptanz")]
internal sealed class SammelnKoerperTests
{
    private const int Grenze = 8 * 1024 * 1024;
    private const string Marke = "ZZ-Koerper-I0036";

    [TestCase(Grenze + 1, 413)]
    [TestCase(Grenze, 200)]
    [TestCase(Grenze - 1, 200)]
    [TestCase(9 * 1024 * 1024, 413)]
    public async Task F2_Wenn_der_Koerper_in_einem_Chunk_kommt_dann_gilt_dieselbe_Grenze_wie_mit_Laenge(int laenge, int erwartet)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var koerper = Fuelle(fall.Login, laenge);

        var antwort = await fall.Instanz.LiefereKoerperAsync(Koerpertransport.Gestueckelt(AufgabeLesen.Sammelpfad, mi, $"{laenge:x}\r\n{koerper}\r\n0\r\n\r\n", methode: "PATCH"));

        Assert.That(antwort.Status, Is.EqualTo(erwartet), antwort.RohAntwort.Length > 400 ? antwort.RohAntwort[..400] : antwort.RohAntwort);
        if (erwartet == 413)
        {
            Assert.That(antwort.Koerper.Trim(), Is.EqualTo("""{"fehler":"anfrage.zu-gross"}"""));
            Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.Not.Contain(Marke));
        }
        else
        {
            Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.Contain(Marke));
        }
    }

    [Test]
    public async Task F2_Wenn_viele_kleine_Chunks_zusammen_die_Grenze_ueberschreiten_dann_413_und_nichts_geschrieben()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var koerper = Fuelle(fall.Login, Grenze + 1);
        var rumpf = new StringBuilder();
        for (var start = 0; start < koerper.Length; start += 1_000_000)
        {
            var teil = koerper.AsSpan(start, Math.Min(1_000_000, koerper.Length - start)).ToString();
            rumpf.Append($"{teil.Length:x}\r\n{teil}\r\n");
        }

        rumpf.Append("0\r\n\r\n");
        var antwort = await fall.Instanz.LiefereKoerperAsync(Koerpertransport.Gestueckelt(AufgabeLesen.Sammelpfad, mi, rumpf.ToString(), methode: "PATCH"));

        Assert.That(antwort.Status, Is.EqualTo(413), antwort.RohAntwort.Length > 400 ? antwort.RohAntwort[..400] : antwort.RohAntwort);
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.Not.Contain(Marke));
    }

    [TestCase("ffffffff\r\n{}\r\n0\r\n\r\n", "chunk-laenge 4 GiB ohne Daten")]
    [TestCase("ffffffffffffffffffff\r\n{}\r\n0\r\n\r\n", "chunk-laenge ueberlaeuft")]
    [TestCase("zz\r\n{}\r\n0\r\n\r\n", "chunk-laenge kaputt")]
    [TestCase("2\r\n{}XX\r\n0\r\n\r\n", "Daten laenger als angekuendigt")]
    public async Task F2_Wenn_der_Chunk_Rahmen_kaputt_ist_dann_4xx_nie_5xx_und_nichts_geschrieben(string rumpf, string name)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();

        var antwort = await fall.Instanz.LiefereKoerperAsync(Koerpertransport.Gestueckelt(AufgabeLesen.Sammelpfad, mi, rumpf, methode: "PATCH"));

        Assert.That(antwort.Status, Is.InRange(400, 413), $"{name}: {antwort.RohAntwort}");
        Assert.That(antwort.AnzahlAntworten, Is.EqualTo(1), $"{name}: der Server liest hinter dem Rahmenfehler nicht weiter");
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.Not.Contain(Marke));
    }

    [Test]
    public async Task F3_Wenn_zwei_verschiedene_Laengen_oder_eine_zu_kurze_kommen_dann_4xx_und_nichts_geschrieben()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var koerper = AufgabeLesen.Sammelkoerper((fall.Login, $"\"titel\":\"{Marke}\""));
        var lieferungen = new Dictionary<string, Koerperlieferung>
        {
            ["zwei verschiedene Längen"] = Koerpertransport.MitInhaltslaenge(AufgabeLesen.Sammelpfad, mi, koerper, koerper.Length, 0, "PATCH", $"Content-Length: {koerper.Length + 5}"),
            ["Länge kürzer als der Körper"] = Koerpertransport.MitInhaltslaenge(AufgabeLesen.Sammelpfad, mi, koerper, koerper.Length - 4, 0, "PATCH")
        };

        foreach (var (name, lieferung) in lieferungen)
        {
            var antwort = await fall.Instanz.LiefereKoerperAsync(lieferung);

            Assert.That(antwort.Status, Is.InRange(400, 413), $"{name}: {antwort.RohAntwort}");
            Assert.That(antwort.AnzahlAntworten, Is.EqualTo(1), name);
            Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.Not.Contain(Marke), name);
        }
    }

    // Länge und Chunking zugleich: Kestrel lässt die Stückelung gelten (RFC 9112 6.3); dann wird der Körper genau einmal gelesen und es antwortet genau eine Antwort.
    [Test]
    public async Task F3_Wenn_Laenge_und_Chunking_zugleich_kommen_dann_wird_genau_einmal_geschrieben_oder_abgewiesen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var koerper = AufgabeLesen.Sammelkoerper((fall.Login, $"\"titel\":\"{Marke}\""));
        var stueckelung = $"{koerper.Length:x}\r\n{koerper}\r\n0\r\n\r\n";
        var lieferung = Koerpertransport.Gestueckelt(AufgabeLesen.Sammelpfad, mi, stueckelung, 0, "PATCH", $"Content-Length: {stueckelung.Length}");

        var antwort = await fall.Instanz.LiefereKoerperAsync(lieferung);

        Assert.That(antwort.Status, Is.Not.EqualTo(500), antwort.RohAntwort);
        Assert.That(antwort.AnzahlAntworten, Is.EqualTo(1));
        var bestand = await fall.FelderbestandVonAsync(fall.Login);
        Assert.That(bestand, antwort.Status == 200 ? Does.StartWith("2|").And.Contain(Marke) : Does.StartWith("1|").And.Not.Contain(Marke), "einmal geschrieben (Version 2) oder gar nicht");
    }

    // Mindestrate 64 KiB/s nach 10 s (ADR-0098 Entscheidung 2): wer langsamer liefert, wird abgewiesen, ohne dass etwas geschrieben ist.
    [TestCase(5)]
    [TestCase(600)]
    public async Task F6_Wenn_der_Koerper_langsam_ankommt_dann_408_zu_langsam_und_nichts_geschrieben(int bytesJeSekunde)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var koerper = new string(' ', 16_000) + AufgabeLesen.Sammelkoerper((fall.Login, $"\"titel\":\"{Marke}\""));
        var lieferung = Koerpertransport.MitInhaltslaenge(AufgabeLesen.Sammelpfad, mi, koerper, koerper.Length, bytesJeSekunde, "PATCH");

        var antwort = await fall.Instanz.LiefereKoerperAsync(lieferung);

        Assert.That(antwort.Status, Is.EqualTo(408), antwort.RohAntwort.Length > 400 ? antwort.RohAntwort[..400] : antwort.RohAntwort);
        Assert.That(antwort.Koerper.Trim(), Is.EqualTo($$"""{"fehler":"{{Koerpertransport.ZuLangsam}}"}"""));
        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Does.Not.Contain(Marke));
        Assert.That(fall.GanzesProtokoll().Where(zeile => zeile.Contains(Marke, StringComparison.Ordinal)), Is.Empty);
    }

    [TestCase(Lieferende.OhneAbschlussSchliessen)]
    [TestCase(Lieferende.Zuruecksetzen)]
    [TestCase(Lieferende.MitTlsAbschlussSchliessen)]
    public async Task F7_Wenn_der_Client_mitten_im_Koerper_aufgibt_dann_ist_nichts_geschrieben_und_der_Server_antwortet_weiter(Lieferende ende)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var lieferung = Koerpertransport.Abgebrochen(AufgabeLesen.Sammelpfad, mi, ende, "PATCH");

        var ergebnis = await fall.Instanz.LiefereKoerperAsync(lieferung);

        Assert.That(ergebnis.AnzahlAntworten, Is.LessThanOrEqualTo(1));
        var danach = await fall.WennSammelGesendetWirdAsync(mi, AufgabeLesen.Sammelkoerper((fall.Login, $"\"titel\":\"{Marke}\"")));
        Assert.That(danach.Status, Is.EqualTo(200), "der nächste Aufruf läuft: nichts hängt");
        Assert.That(fall.GanzesProtokoll().Where(zeile => zeile.Contains("\"Error\"", StringComparison.Ordinal) || zeile.Contains("anfrage.fehlgeschlagen", StringComparison.Ordinal)), Is.Empty,
            "ein Abbruch des Clients ist kein Fehler des Servers");
    }

    private static string Fuelle(Guid aufgabe, int laenge)
    {
        var anfang = AufgabeLesen.Sammelkoerper((aufgabe, $"\"titel\":\"{Marke}\""))[..^2];
        return anfang + new string(' ', laenge - anfang.Length - 2) + "]}";
    }
}
