using System.Text;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00138 K1–K3 über den API-Treiber mit rohem Request-Target gegen das echte Programm; Zeilen der Angriffsmatrix I0122 im Namen.
[TestFixture]
[Category("Akzeptanz")]
public sealed class CommitsHinterlegenUeberDieApiTests
{
    private const string Json = "Content-Type: application/json";

    [Test]
    public async Task Fertig_Wenn_ein_Aufruf_ein_unbekanntes_Kuerzel_enthaelt_dann_400_und_nichts_gespeichert_und_der_eine_allein_wird_gespeichert_und_wiederholt_200_ohne_Aenderung()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        var mi = await fall.MiAsync();

        var beide = await HinterlegeAsync(fall, mi, fall.Rechnung, """{"commits":["kd:3f2a9c1","xx:9c6b91f"]}""");
        var nachBeiden = await ZaehleCommitsAsync(fall);
        var allein = await HinterlegeAsync(fall, mi, fall.Rechnung, """{"commits":["kd:3f2a9c1"]}""");
        var nochmal = await HinterlegeAsync(fall, mi, fall.Rechnung, """{"commits":["kd:3f2a9c1"]}""");

        AufgabeLesen.DannWurdeRohAbgewiesen(beide, 400, "commits.anwendung-unbekannt");
        Assert.That(nachBeiden, Is.Zero, "keiner ist gespeichert");
        Assert.That(allein.Status, Is.EqualTo(200), AufgabeLesen.Text(allein));
        Assert.That(allein.Kopfzeilen, Does.Contain("cache-control: no-store"));
        Assert.That(Commits(allein), Is.EqualTo(new[] { "kd:3f2a9c1" }), "wie er kam");
        Assert.That(nochmal.Status, Is.EqualTo(200), AufgabeLesen.Text(nochmal));
        Assert.That(AufgabeLesen.Text(nochmal), Is.EqualTo(AufgabeLesen.Text(allein)), "ohne Änderung, auch die Version");
        Assert.That(await ZaehleCommitsAsync(fall), Is.EqualTo(1));
        using var antwort = JsonDocument.Parse(allein.Koerper);
        Assert.That(antwort.RootElement.GetProperty("ansichten").EnumerateArray().Select(name => name.GetString()),
            Is.EqualTo(new[] { "inhalt", "zeiten", "details", "commits", "verlauf" }));
    }

    [Test]
    public async Task R1_R2_Wenn_jb_nur_liest_oder_die_Aufgabe_fremd_oder_unbekannt_ist_dann_403_bzw_404_byte_gleich_und_nichts_gespeichert()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        const string koerper = """{"commits":["kd:3f2a9c1"]}""";

        var vonJb = await HinterlegeAsync(fall, jb, fall.Login, koerper);
        var fremd = await HinterlegeAsync(fall, mi, fall.Gehalt, koerper);
        var unbekannt = await HinterlegeAsync(fall, mi, Guid.NewGuid(), koerper);
        var ohneAusweis = await HinterlegeAsync(fall, null, fall.Login, koerper);

        AufgabeLesen.DannWurdeRohAbgewiesen(vonJb, 403, "recht.fehlt");
        AufgabeLesen.DannWurdeRohAbgewiesen(fremd, 404, "aufgabe.nicht-gefunden");
        AufgabeLesen.DannWurdeRohAbgewiesen(unbekannt, 404, "aufgabe.nicht-gefunden");
        Assert.That(fremd.Koerper, Is.EqualTo(unbekannt.Koerper), "byte-gleich");
        Assert.That(ohneAusweis.Status, Is.EqualTo(401));
        Assert.That(await ZaehleCommitsAsync(fall), Is.Zero);
    }

    [Test]
    public async Task B1_B6_Wenn_Pfad_Typ_Groesse_oder_Form_nicht_stimmen_dann_die_Abweisung_in_der_festen_Reihenfolge_und_nichts_gespeichert()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        var mi = await fall.MiAsync();
        var gross = "{\"commits\":[\"" + new string('a', 66000) + "\"]}";
        var einhunderteins = "{\"commits\":[" + string.Join(",", Enumerable.Range(0, 501).Select(nummer => $"\"kd:{nummer:x8}\"")) + "]}";
        (string Rohrumpf, int Status, string Code)[] faelle =
        [
            ("", 400, "anfrage.ungueltig"), ("[]", 400, "anfrage.ungueltig"), ("{}", 400, "anfrage.ungueltig"),
            ("""{"commits":"kd:3f2a9c1"}""", 400, "anfrage.ungueltig"), ("""{"commits":[1]}""", 400, "anfrage.ungueltig"),
            ("""{"commits":["kd:3f2a9c1"],"zeitpunkt":"2020-01-01T00:00:00Z"}""", 400, "anfrage.ungueltig"),
            ("""{"commits":["kd:3f2a9c1"],"commits":["kd:3f2a9c1"]}""", 400, "anfrage.ungueltig"),
            ("""{"commits":[]}""", 400, "commits.ungueltig"), ("""{"commits":["KD:3f2a9c1"]}""", 400, "commits.ungueltig"),
            ("""{"commits":["kd:3F2A9C1"]}""", 400, "commits.ungueltig"), ("""{"commits":["kd:3f2a9c"]}""", 400, "commits.ungueltig"),
            ("""{"commits":["kd:3f2a9c1\n"]}""", 400, "commits.ungueltig"), ("""{"commits":["kd:３f2a9c1"]}""", 400, "commits.ungueltig"),
            ("""{"commits":["kd3f2a9c1"]}""", 400, "commits.ungueltig"),
            (einhunderteins, 400, "commits.zu-viele"), (gross, 413, "anfrage.zu-gross")
        ];

        var abweichungen = new List<string>();
        foreach (var (rumpf, status, code) in faelle)
        {
            var antwort = await HinterlegeAsync(fall, mi, fall.Rechnung, rumpf);
            var istRichtig = antwort.Status == status && AufgabeLesen.Text(antwort) == $"{{\"fehler\":\"{code}\"}}";
            if (!istRichtig)
            {
                abweichungen.Add($"{rumpf[..Math.Min(rumpf.Length, 60)]} → {antwort.Status} {AufgabeLesen.Text(antwort)}");
            }
        }

        var kein = await fall.WennHerkunftGerufenWirdAsync("POST", mi, CommitsWeg(fall.Rechnung), [], """{"commits":["kd:3f2a9c1"]}""");
        var text = await fall.WennHerkunftGerufenWirdAsync("POST", mi, CommitsWeg(fall.Rechnung), ["Content-Type: text/plain"], """{"commits":["kd:3f2a9c1"]}""");
        var kaputtePfad = await fall.WennHerkunftGerufenWirdAsync("POST", mi, $"/api/aufgaben/keine-guid/commits", [Json], """{"commits":["kd:3f2a9c1"]}""");
        var falscheMethode = await fall.WennHerkunftGerufenWirdAsync("PUT", mi, CommitsWeg(fall.Rechnung), [Json], """{"commits":["kd:3f2a9c1"]}""");

        Assert.That(abweichungen, Is.Empty);
        AufgabeLesen.DannWurdeRohAbgewiesen(kein, 415, "anfrage.kein-json");
        AufgabeLesen.DannWurdeRohAbgewiesen(text, 415, "anfrage.kein-json");
        AufgabeLesen.DannWurdeRohAbgewiesen(kaputtePfad, 400, "aufgabe.ungueltig");
        Assert.That(falscheMethode.Status, Is.EqualTo(405).Or.EqualTo(404));
        Assert.That(await ZaehleCommitsAsync(fall), Is.Zero);
    }

    [Test]
    public async Task E1_Wenn_kd_nur_Commit_Verweise_traegt_dann_409_anwendung_verwendet_mit_der_Zahl_und_nach_dem_Leeren_laesst_sie_sich_entfernen()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        var mi = await fall.MiAsync();
        Assert.That((await HinterlegeAsync(fall, mi, fall.Rechnung, """{"commits":["kd:3f2a9c1","kd:aaaaaaa"]}""")).Status, Is.EqualTo(200));
        Assert.That((await HinterlegeAsync(fall, mi, fall.Login, """{"commits":["kd:3f2a9c1"]}""")).Status, Is.EqualTo(200));

        var entfernen = await fall.WennDieAnwendungEntferntWirdAsync(fall.Superadmin, "kd");

        Assert.That(entfernen.Status, Is.EqualTo(409));
        Assert.That(entfernen.Inhalt, Is.EqualTo("""{"fehler":"anwendung.verwendet","aufgaben":2}"""), "Aufgaben, nicht Verweise");
        Assert.That(await ZaehleCommitsAsync(fall), Is.EqualTo(3), "nie mitgelöscht");
    }

    [Test]
    public async Task Wenn_derselbe_Verweis_zweimal_im_Aufruf_steht_dann_wird_er_einmal_gespeichert()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        var mi = await fall.MiAsync();

        var antwort = await HinterlegeAsync(fall, mi, fall.Rechnung, """{"commits":["kd:3f2a9c1","kd:3f2a9c1","kd:3f2a9c1de"]}""");

        Assert.That(antwort.Status, Is.EqualTo(200), AufgabeLesen.Text(antwort));
        Assert.That(Commits(antwort), Is.EqualTo(new[] { "kd:3f2a9c1" }), "ein Präfix gilt als doppelt");
        Assert.That(await ZaehleCommitsAsync(fall), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_500_Verweise_mit_64_Zeichen_Hash_kommen_dann_passt_der_Koerper_in_die_Grenze_und_alle_werden_gespeichert()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        var mi = await fall.MiAsync();
        var verweise = Enumerable.Range(0, 500).Select(nummer => "\"kd:" + nummer.ToString("x4") + new string('a', 60) + "\"");
        var koerper = "{\"commits\":[" + string.Join(",", verweise) + "]}";

        var antwort = await HinterlegeAsync(fall, mi, fall.Rechnung, koerper);

        Assert.That(Encoding.UTF8.GetByteCount(koerper), Is.GreaterThan(16 * 1024).And.LessThan(64 * 1024), "mehr als die Standardgrenze, unter der Grenze des Wegs");
        Assert.That(antwort.Status, Is.EqualTo(200), AufgabeLesen.Text(antwort)[..Math.Min(200, AufgabeLesen.Text(antwort).Length)]);
        Assert.That(await ZaehleCommitsAsync(fall), Is.EqualTo(500));
    }

    [Test]
    public async Task Z_Wenn_mi_die_Aufgabe_im_Fenster_offen_hat_und_der_Agent_Commits_hinterlegt_dann_speichert_mi_ohne_aufgabe_veraltet()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        var mi = await fall.MiAsync();
        var gelesen = await fall.WennGelesenWirdAsync(mi, fall.Login.ToString());
        Assert.That(JsonDocument.Parse(gelesen.Inhalt).RootElement.GetProperty("version").GetInt32(), Is.EqualTo(1));

        var hinterlegt = await HinterlegeAsync(fall, mi, fall.Login, """{"commits":["kd:3f2a9c1"]}""");
        var gespeichert = await fall.WennBeschreibungGespeichertWirdAsync(mi, fall.Login, "Neuer Text", 1);

        Assert.That(hinterlegt.Status, Is.EqualTo(200));
        Assert.That(JsonDocument.Parse(hinterlegt.Koerper).RootElement.GetProperty("version").GetInt32(), Is.EqualTo(1), "kein Versionssprung");
        Assert.That(gespeichert.Status, Is.EqualTo(200), gespeichert.Inhalt);
    }

    [Test]
    public async Task P_Wenn_hinterlegt_und_abgewiesen_wird_dann_nennt_das_Protokoll_Zahlen_und_Benutzer_aber_nie_Hash_Kuerzel_oder_Koerper()
    {
        await using var fall = await GegebenDieTestweltMitRegisterAsync();
        var mi = await fall.MiAsync();

        await HinterlegeAsync(fall, mi, fall.Rechnung, """{"commits":["kd:3f2a9c1","xx:9c6b91f"]}""");
        await HinterlegeAsync(fall, mi, fall.Rechnung, """{"commits":["kd:3f2a9c1","gw:aaaaaaa"]}""");
        var zeilen = await fall.CommitzeilenAsync(1);

        var erfolg = zeilen.Single(zeile => zeile.Ereignis == "aufgabe.commits").Roh;
        Assert.That(erfolg, Does.Contain("\"angefragt\":2").And.Contain("\"neu\":2").And.Contain("\"uebersprungen\":0"));
        Assert.That(zeilen.Single(zeile => zeile.Ereignis == "aufgabe.abgewiesen").Roh, Does.Contain("commits.anwendung-unbekannt"));
        foreach (var zeile in zeilen)
        {
            Assert.That(zeile.Roh, Does.Not.Contain("3f2a9c1").And.Not.Contain("9c6b91f").And.Not.Contain("aaaaaaa").And.Not.Contain("kd:"));
        }
    }

    private static string CommitsWeg(Guid aufgabe) => $"/api/aufgaben/{aufgabe}/commits";

    private static Task<Rohantwort> HinterlegeAsync(AufgabeLesen fall, string? cookie, Guid aufgabe, string rumpf) =>
        fall.WennHerkunftGerufenWirdAsync("POST", cookie, CommitsWeg(aufgabe), [Json], rumpf);

    private static string[] Commits(Rohantwort antwort)
    {
        using var json = JsonDocument.Parse(antwort.Koerper);
        return json.RootElement.GetProperty("commits").EnumerateArray()
            .Select(angabe => angabe.GetProperty("anwendung").GetString() + ":" + angabe.GetProperty("hash").GetString()).ToArray();
    }

    private static async Task<int> ZaehleCommitsAsync(AufgabeLesen fall)
    {
        await using var verbindung = new SqlConnection(fall.Testdatenbank);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT COUNT(*) FROM dbo.AufgabeCommit;";
        return (int)(await befehl.ExecuteScalarAsync())!;
    }

    private static async Task<AufgabeLesen> GegebenDieTestweltMitRegisterAsync()
    {
        var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        try
        {
            await fall.GegebenDieAnwendungAsync("kd", "kanbanD");
            await fall.GegebenDieAnwendungAsync("gw", "gitreviewA");
            return fall;
        }
        catch
        {
            await fall.DisposeAsync();
            throw;
        }
    }
}
