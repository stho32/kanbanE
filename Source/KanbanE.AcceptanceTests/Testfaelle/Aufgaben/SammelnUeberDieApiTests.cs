using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00144 B1473–B1475 über den API-Treiber gegen das echte Programm; Zeilen der Angriffsmatrix I0036 im Namen.
[TestFixture]
[Category("Akzeptanz")]
public sealed class SammelnUeberDieApiTests
{
    [Test]
    public async Task K1_K2_J3_Wenn_mi_drei_Eintraege_sendet_dann_200_mit_Stand_je_Eintrag_in_Anfragereihenfolge_no_store_und_mit_Key_ebenso()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var key = await fall.GegebenMiHatEinenKeyAsync();

        var doppelt = await fall.WennSammelGesendetWirdAsync(mi, AufgabeLesen.Sammelkoerper((fall.Login, "\"titel\":\"x\""), (fall.Login, "")));
        Assert.That((doppelt.Status, doppelt.Inhalt), Is.EqualTo((400, """{"fehler":"sammel.doppelt","eintrag":1}""")));

        var antwort = await fall.WennSammelGesendetWirdAsync(mi, AufgabeLesen.Sammelkoerper((fall.Login, "\"titel\":\"Login absichern\""), (fall.Rechnung, "\"labels\":[\"ui\"]")));
        var mitKey = await fall.WennSammelGesendetWirdAsync(null, AufgabeLesen.Sammelkoerper((fall.Login, "\"titel\":\"Login absichern 2\"")), autorisierung: key);

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        var zeilen = json.RootElement.GetProperty("aufgaben").EnumerateArray().ToArray();
        Assert.That(zeilen.Select(zeile => (zeile.GetProperty("aufgabe").GetString(), zeile.GetProperty("version").GetInt32(), zeile.GetProperty("geaendert").GetBoolean())),
            Is.EqualTo(new[] { (fall.Login.ToString(), 2, true), (fall.Rechnung.ToString(), 2, true) }));
        Assert.That(antwort.Kopfzeilen.Any(zeile => zeile.StartsWith("Cache-Control:", StringComparison.OrdinalIgnoreCase) && zeile.Contains("no-store", StringComparison.OrdinalIgnoreCase)),
            Is.True, "Cache-Control: no-store");
        Assert.That(mitKey.Status, Is.EqualTo(200), mitKey.Inhalt);
    }

    [Test]
    public async Task G1_J3_Wenn_der_zweite_Eintrag_ungueltig_ist_dann_400_mit_Code_und_Index_und_nichts_geaendert()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();

        var antwort = await fall.WennSammelGesendetWirdAsync(mi, AufgabeLesen.Sammelkoerper((fall.Login, "\"titel\":\"Neu\""), (fall.Rechnung, $"\"titel\":\"{new string('x', 201)}\"")));

        Assert.That(antwort.Status, Is.EqualTo(400));
        Assert.That(antwort.Inhalt, Is.EqualTo("""{"fehler":"titel.ungueltig","eintrag":1}"""));
        var login = await fall.WennGelesenWirdAsync(mi, fall.Login.ToString());
        Assert.That(login.Inhalt, Does.Contain("\"titel\":\"Login reparieren\"").And.Contain("\"version\":1"));
    }

    [TestCase("{\"aenderungen\":[]}", "sammel.leer")]
    [TestCase("{}", "anfrage.ungueltig")]
    public async Task D2_Wenn_der_Koerper_leer_ist_dann_400_ohne_eintrag(string koerper, string code)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();

        var antwort = await fall.WennSammelGesendetWirdAsync(await fall.MiAsync(), koerper);

        AufgabeLesen.DannWurdeAbgewiesen(antwort, 400, code);
    }

    [Test]
    public async Task D7_Wenn_ein_Eintrag_kein_Objekt_ist_dann_400_mit_dem_Index_des_Eintrags()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();

        var antwort = await fall.WennSammelGesendetWirdAsync(await fall.MiAsync(), "{\"aenderungen\":[1]}");

        Assert.That(antwort.Status, Is.EqualTo(400));
        Assert.That(antwort.Inhalt, Is.EqualTo("{\"fehler\":\"anfrage.ungueltig\",\"eintrag\":0}"));
    }

    [Test]
    public async Task D1_Wenn_5001_Eintraege_kommen_dann_400_zu_gross_ohne_eintrag()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var koerper = "{\"aenderungen\":[" + string.Join(',', Enumerable.Repeat("{}", 5001)) + "]}";

        var antwort = await fall.WennSammelGesendetWirdAsync(await fall.MiAsync(), koerper);

        Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((400, """{"fehler":"sammel.zu-gross"}""")));
    }

    [Test]
    public async Task A6_A1_Wenn_Inhaltstyp_oder_Ausweis_fehlen_dann_415_vor_Lesen_und_401_vor_allem()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var koerper = AufgabeLesen.Sammelkoerper((fall.Login, "\"titel\":\"Neu\""));

        var keinJson = await fall.WennSammelGesendetWirdAsync(mi, koerper, "text/plain");
        var latin1 = await fall.WennSammelGesendetWirdAsync(mi, koerper, "application/json; charset=latin1");
        var ohneAusweis = await fall.WennSammelGesendetWirdAsync(null, koerper);

        AufgabeLesen.DannWurdeAbgewiesen(keinJson, 415, "anfrage.kein-json");
        AufgabeLesen.DannWurdeAbgewiesen(latin1, 415, "anfrage.kein-json");
        AufgabeLesen.DannWurdeAbgewiesen(ohneAusweis, 401, "anmeldung.erforderlich");
    }

    [Test]
    public async Task F1_Wenn_der_Koerper_genau_8_MiB_hat_dann_wird_er_gelesen_und_ein_Byte_mehr_ergibt_413()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var anfang = System.Text.Encoding.UTF8.GetBytes(AufgabeLesen.Sammelkoerper((fall.Login, "\"titel\":\"Neu\""))[..^2]);
        byte[] Fuelle(int laenge)
        {
            var bytes = new byte[laenge];
            anfang.CopyTo(bytes, 0);
            Array.Fill(bytes, (byte)' ', anfang.Length, laenge - anfang.Length - 2);
            bytes[^2] = (byte)']';
            bytes[^1] = (byte)'}';
            return bytes;
        }

        var genau = await fall.WennSammelBytesGesendetWirdAsync(mi, Fuelle(8 * 1024 * 1024));
        var einsStatuszeile = await fall.WennNurDerKopfAngekuendigtWirdAsync(mi, AufgabeLesen.Sammelpfad, 8 * 1024 * 1024 + 1, "PATCH");
        var gestueckelt = await fall.WennSammelBytesGesendetWirdAsync(mi, Fuelle(8 * 1024 * 1024 + 1), gestueckelt: true);

        Assert.That(genau.Status, Is.EqualTo(200), genau.Inhalt);
        Assert.That(einsStatuszeile, Does.Contain("413"), "ein Byte mehr, schon der Kopf genügt");
        AufgabeLesen.DannWurdeAbgewiesen(gestueckelt, 413, "anfrage.zu-gross");
    }
}
