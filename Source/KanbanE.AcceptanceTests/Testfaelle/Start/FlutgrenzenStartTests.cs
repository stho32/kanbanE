using System.Text.Json.Nodes;
using KanbanE.AcceptanceTests.Testsprache;
using KanbanE.AcceptanceTests.Testumgebung;

namespace KanbanE.AcceptanceTests.Testfaelle.Start;

// R00161 (I0047, B1684, B1691): die drei Grenzen der Flut sind nur beim Start setzbar — aus Datei, Umgebung und Befehlszeile gleich; ungültig verweigert den Start
// mit dem Exit-Code für Konfiguration und nennt den Schlüssel, ein Tippfehler im Namen lässt still den Standard und die Startzeile `flut.grenzen` zeigt ihn
// (Angriffsmatrix-I0047 E1–E5).
[TestFixture]
[Category("Akzeptanz")]
public sealed class FlutgrenzenStartTests
{
    [TestCase("datei", "key-anfragen-je-sekunde", "0", "key-anfragen-je-sekunde")]
    [TestCase("datei", "key-anfragen-je-sekunde", "\"\"", "key-anfragen-je-sekunde")]
    [TestCase("datei", "key-anfragen-je-sekunde", "[20]", "key-anfragen-je-sekunde")]
    [TestCase("datei", "key-anfragen-je-sekunde", "true", "key-anfragen-je-sekunde")]
    [TestCase("datei", "key-anfragen-je-sekunde", "20.5", "key-anfragen-je-sekunde")]
    [TestCase("datei", "key-anfragen-je-sekunde", "1e1", "key-anfragen-je-sekunde")]
    [TestCase("datei", "key-anfragen-je-sekunde", "1001", "key-anfragen-je-sekunde")]
    [TestCase("datei", "key-anfragen-je-sekunde", "2147483648", "key-anfragen-je-sekunde")]
    [TestCase("datei", "key-anfragen-je-sekunde", "\" 20\"", "key-anfragen-je-sekunde")]
    [TestCase("datei", "key-anfragen-je-sekunde", "\"+20\"", "key-anfragen-je-sekunde")]
    [TestCase("datei", "key-anfragen-je-sekunde", "\"٢٠\"", "key-anfragen-je-sekunde")]
    [TestCase("datei", "benutzer-stroeme", "0", "benutzer-stroeme")]
    [TestCase("datei", "benutzer-stroeme", "101", "benutzer-stroeme")]
    [TestCase("datei", "benutzer-key-stroeme", "11", "benutzer-key-stroeme")]
    [TestCase("datei", "benutzer-key-stroeme", "7.5", "benutzer-key-stroeme")]
    [TestCase("datei", "benutzer-stroeme", "5", "benutzer-stroeme", Description = "Gesamt 5 ohne Key-Grenze: der Standard 7 liegt darüber")]
    [TestCase("umgebung", "benutzer-stroeme", "5", "benutzer-stroeme", Description = "Datei 7 + Umgebung 5: die Kopplung gilt am zusammengesetzten Wert")]
    [TestCase("umgebung", "key-anfragen-je-sekunde", "0", "key-anfragen-je-sekunde")]
    [TestCase("befehlszeile", "benutzer-key-stroeme", "11", "benutzer-key-stroeme")]
    [TestCase("befehlszeile", "key-anfragen-je-sekunde", "3600", "key-anfragen-je-sekunde")]
    public async Task Wenn_eine_Grenze_der_Flut_ungueltig_ist_dann_scheitert_der_Start_mit_Exit_2_und_nennt_den_Schluessel(string quelle, string schluessel, string wert,
        string genannt)
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        await using var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(datenbank.Verbindungszeichenfolge, "127.0.0.1", out var port);
        IReadOnlyDictionary<string, string>? umgebung = null;
        IReadOnlyList<string>? argumente = null;
        if (quelle == "datei")
        {
            var datei = JsonNode.Parse(konfiguration.LiesDatei())!.AsObject();
            datei[schluessel] = JsonNode.Parse(wert);
            File.WriteAllText(konfiguration.Pfad, datei.ToJsonString());
        }
        else if (quelle == "umgebung")
        {
            var datei = JsonNode.Parse(konfiguration.LiesDatei())!.AsObject();
            datei["benutzer-stroeme"] = 7;
            File.WriteAllText(konfiguration.Pfad, datei.ToJsonString());
            umgebung = new Dictionary<string, string> { ["KANBANE_" + schluessel] = wert };
        }
        else
        {
            argumente = [$"--{schluessel}={wert}"];
        }

        var fehler = Assert.CatchAsync<InvalidOperationException>(async () =>
        {
            await using var instanz = await Testinstanz.StarteAsync(konfiguration, port, umgebung, argumente);
        });

        Assert.That(fehler!.Message, Does.Contain("Das Programm endete vor der Bereitschaft mit 2.").And.Contain(genannt));
        if (schluessel == "benutzer-stroeme" && wert == "5")
        {
            Assert.That(fehler.Message, Does.Contain("benutzer-key-stroeme"), "die Meldung nennt beide Schlüssel");
        }
    }

    [Test]
    public async Task Wenn_keine_Grenze_angegeben_ist_dann_gelten_zwanzig_zehn_und_sieben_und_die_Startzeile_nennt_sie()
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        await using var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(datenbank.Verbindungszeichenfolge, "127.0.0.1", out var port);
        konfiguration.EntferneEinstellung(Testkonfiguration.Keygrenze);

        await using var instanz = await Testinstanz.StarteAsync(konfiguration, port, null, null);

        var zeile = instanz.Konsolenprotokoll().Single(eintrag => eintrag.Ereignis == "flut.grenzen");
        Assert.That(zeile.Text("nachricht"), Is.EqualTo("key_anfragen_je_sekunde=20 benutzer_stroeme=10 benutzer_key_stroeme=7"));
    }

    [TestCase("""{"key-anfragen-je-sekunde": null}""", "key_anfragen_je_sekunde=20 benutzer_stroeme=10 benutzer_key_stroeme=7")]
    [TestCase("""{"key-anfragen-je-sekund": 3}""", "key_anfragen_je_sekunde=20 benutzer_stroeme=10 benutzer_key_stroeme=7")]
    [TestCase("""{"key-anfragen-je-sekunde": "020", "benutzer-stroeme": 4, "benutzer-key-stroeme": 2}""", "key_anfragen_je_sekunde=20 benutzer_stroeme=4 benutzer_key_stroeme=2")]
    [TestCase("""{"key-anfragen-je-sekunde": 1, "benutzer-stroeme": 100, "benutzer-key-stroeme": 100}""", "key_anfragen_je_sekunde=1 benutzer_stroeme=100 benutzer_key_stroeme=100")]
    public async Task Wenn_die_Datei_null_einen_Tippfehler_oder_gueltige_Werte_traegt_dann_startet_kanbanE_und_die_Startzeile_ist_die_Kontrolle(string zusatz, string erwartet)
    {
        await using var datenbank = await Testdatenbank.AnlegenAsync();
        await using var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(datenbank.Verbindungszeichenfolge, "127.0.0.1", out var port);
        konfiguration.EntferneEinstellung(Testkonfiguration.Keygrenze);
        var datei = JsonNode.Parse(konfiguration.LiesDatei())!.AsObject();
        foreach (var (name, wert) in JsonNode.Parse(zusatz)!.AsObject().ToList())
        {
            datei[name] = wert?.DeepClone();
        }

        File.WriteAllText(konfiguration.Pfad, datei.ToJsonString());

        await using var instanz = await Testinstanz.StarteAsync(konfiguration, port, null, null);

        var zeile = instanz.Konsolenprotokoll().Single(eintrag => eintrag.Ereignis == "flut.grenzen");
        Assert.That(zeile.Text("nachricht"), Is.EqualTo(erwartet));
    }

    [Test]
    public async Task Wenn_die_Grenze_per_Konfiguration_drei_ist_dann_bekommt_der_vierte_Aufruf_desselben_Keys_503()
    {
        await using var keys = await Testsprache.Keys.KeyAufrufe.GegebenDieEingerichteteInstanzAsync(Testsprache.Keys.KeyAufrufe.MitKeytakt(3));
        var a = await keys.LegeBearerAnAsync("a", await keys.MiAsync());

        await keys.ErschoepfeAsync(a, 3);

        Testsprache.Keys.KeyAufrufe.PruefeFlut(await keys.RufeAsync("GET", "/api/boards", a), "der 4. Aufruf bei der eingestellten Grenze 3");
    }
}
