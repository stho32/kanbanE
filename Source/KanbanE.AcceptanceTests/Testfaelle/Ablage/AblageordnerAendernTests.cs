using System.Security.Cryptography;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Ablage;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Ablage;

public sealed class AblageordnerAendernTests
{
    [Test]
    public async Task Wenn_der_superadmin_auf_einen_leeren_ordner_wechselt_dann_gilt_er_nach_neuladen_und_neustart_und_die_alte_datei_bleibt()
    {
        await using var instanz = await Ablageverwaltung.GegebenEineEingerichteteInstanzAsync();
        var datei = Path.Combine(instanz.OrdnerA, "x.bin");
        await File.WriteAllBytesAsync(datei, RandomNumberGenerator.GetBytes(4096));
        var pruefsumme = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(datei)));
        var ordnerB = instanz.Ordner("b");

        var antwort = await instanz.WennDerSuperadminAendertAsync(1, ordnerB);

        var nachher = Ablageverwaltung.AnsichtAus(antwort);
        Assert.That((nachher.Id, nachher.Pfad, nachher.Schreibbar), Is.EqualTo((2, ordnerB, true)));
        Assert.That(nachher.Frueher, Is.EqualTo(new List<(int, string)> { (1, instanz.OrdnerA) }));
        Assert.That(AblageApi.VerbietetZwischenspeicher(antwort), Is.True);
        Assert.That(Ablageverwaltung.AnsichtAus(await instanz.WennDerSuperadminDenAblageordnerAnsiehtAsync()), Is.EqualTo(nachher).Using<Ablageverwaltung.Ansicht>(Gleich));
        Assert.That(instanz.Protokoll().Count(zeile => zeile.Ereignis == "ablage.geaendert" && zeile.Text("ordner") == ordnerB), Is.EqualTo(1));
        await instanz.StarteNeuAsync();
        Assert.That(Ablageverwaltung.AnsichtAus(await instanz.WennDerSuperadminDenAblageordnerAnsiehtAsync()), Is.EqualTo(nachher).Using<Ablageverwaltung.Ansicht>(Gleich));
        Assert.That(Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(datei))), Is.EqualTo(pruefsumme));
        Assert.That(Directory.GetFileSystemEntries(instanz.OrdnerA), Is.EqualTo(new[] { datei }));
        Assert.That(Directory.GetFileSystemEntries(ordnerB), Is.Empty);
        Assert.That((await instanz.Api.RufeAsync("GET", "/api/boards", instanz.Sa)).Status, Is.EqualTo(200));
    }

    [Test]
    public async Task Wenn_ungeeignete_ziele_genannt_werden_dann_je_grund_ein_code_ohne_pfad_eine_protokollzeile_und_danach_wird_b_angenommen()
    {
        await using var instanz = await Ablageverwaltung.GegebenEineEingerichteteInstanzAsync();
        var datei = Path.Combine(instanz.Wegwerfordner, "datei.txt");
        await File.WriteAllTextAsync(datei, "Bestand");
        var zertifikate = instanz.Einrichtung.Instanz.Zertifikatsordner;
        var verweis = Path.Combine(instanz.Wegwerfordner, "link-zert");
        File.CreateSymbolicLink(verweis, zertifikate);
        var faelle = new List<(string Pfad, string Code)>
        {
            ("relativ/ordner", "ablage.pfad-ungueltig"),
            (Path.Combine(instanz.Wegwerfordner, "fehlt"), "ablage.nicht-vorhanden"),
            (datei, "ablage.kein-ordner"),
            (zertifikate, "ablage.nicht-erlaubt"),
            (verweis, "ablage.nicht-erlaubt"),
            (Path.Combine(instanz.Wegwerfordner, "Marke\nfalsch"), "ablage.pfad-ungueltig")
        };
        var istWurzel = Environment.UserName == "root";
        if (!istWurzel)
        {
            var nurLesen = instanz.Ordner("nur-lesen");
            File.SetUnixFileMode(nurLesen, UnixFileMode.UserRead | UnixFileMode.UserExecute);
            faelle.Add((nurLesen, "ablage.nicht-schreibbar"));
        }

        foreach (var (pfad, code) in faelle)
        {
            var antwort = await instanz.WennDerSuperadminAendertAsync(1, pfad);
            Assert.That((antwort.Status, AblageApi.Fehlercode(antwort)), Is.EqualTo((400, code)), pfad);
            Assert.That(antwort.Inhalt, Is.EqualTo($$"""{"fehler":"{{code}}"}"""));
        }
        var abweisungen = instanz.Protokoll().Where(zeile => zeile.Ereignis == "ablage.abgewiesen").ToList();
        var nachher = Ablageverwaltung.AnsichtAus(await instanz.WennDerSuperadminDenAblageordnerAnsiehtAsync());
        var angenommen = await instanz.WennDerSuperadminAendertAsync(1, instanz.Ordner("b"));

        Assert.That(abweisungen.Select(zeile => zeile.Text("grund")), Is.EqualTo(faelle.Select(fall => fall.Code.Replace('.', '-'))));
        Assert.That(instanz.Einrichtung.Konsolenausgabe(), Has.None.Contain("relativ/ordner").And.None.Contain("Marke"));
        Assert.That((nachher.Id, nachher.Pfad), Is.EqualTo((1, instanz.OrdnerA)));
        Assert.That(Directory.GetFileSystemEntries(zertifikate).Where(eintrag => eintrag.Contains("kanbane-probe")), Is.Empty);
        Assert.That(angenommen.Status, Is.EqualTo(200));
    }

    [Test]
    public async Task Wenn_gleiche_oder_ineinander_liegende_ordner_genannt_werden_dann_abgewiesen_nachbar_angenommen_und_zurueck_ohne_neue_zeile()
    {
        await using var instanz = await Ablageverwaltung.GegebenEineEingerichteteInstanzAsync();
        var ordnerB = instanz.Ordner("b");
        instanz.Ordner("b/y");
        var ax = instanz.Ordner("a/x");
        var linkAx = Path.Combine(instanz.Wegwerfordner, "link-ax");
        var linkA = Path.Combine(instanz.Wegwerfordner, "link-a");
        File.CreateSymbolicLink(linkAx, ax);
        File.CreateSymbolicLink(linkA, instanz.OrdnerA);
        Assert.That((await instanz.WennDerSuperadminAendertAsync(1, ordnerB)).Status, Is.EqualTo(200));
        Assert.That((await instanz.WennDerSuperadminAendertAsync(2, instanz.OrdnerA)).Status, Is.EqualTo(200));

        var faelle = new (string Pfad, int Status, string Code)[]
        {
            (instanz.OrdnerA, 409, "ablage.unveraendert"),
            (linkA, 409, "ablage.unveraendert"),
            (ax, 400, "ablage.ineinander"),
            (Path.Combine(ordnerB, "y"), 400, "ablage.ineinander"),
            (linkAx, 400, "ablage.ineinander"),
            (instanz.Wegwerfordner, 400, "ablage.ineinander")
        };
        foreach (var (pfad, status, code) in faelle)
        {
            var antwort = await instanz.WennDerSuperadminAendertAsync(1, pfad);
            Assert.That((antwort.Status, AblageApi.Fehlercode(antwort)), Is.EqualTo((status, code)), pfad);
        }
        var nachbar = Ablageverwaltung.AnsichtAus(await instanz.WennDerSuperadminAendertAsync(1, instanz.Ordner("ab")));
        var zurueck = Ablageverwaltung.AnsichtAus(await instanz.WennDerSuperadminAendertAsync(nachbar.Id, ordnerB));

        Assert.That((nachbar.Id, nachbar.Pfad), Is.EqualTo((3, Path.Combine(instanz.Wegwerfordner, "ab"))));
        Assert.That((zurueck.Id, zurueck.Pfad), Is.EqualTo((2, ordnerB)));
        Assert.That(zurueck.Frueher.Select(ordner => ordner.Id), Is.EquivalentTo(new[] { 1, 3 }));
        Assert.That(zurueck.Frueher[0].Id, Is.EqualTo(3), "Zuletzt abgelöst zuerst.");
    }

    [Test]
    public async Task Wenn_ohne_recht_mit_key_fremder_herkunft_oder_falschem_koerper_geaendert_wird_dann_abgewiesen_und_a_bleibt()
    {
        await using var instanz = await Ablageverwaltung.GegebenEineEingerichteteInstanzAsync();
        var api = instanz.Api;
        var mi = await instanz.MiMeldetSichAnAsync();
        var keyVonSa = await instanz.KeyVonAsync(instanz.Sa);
        var ordnerB = instanz.Ordner("b");
        var gueltig = JsonSerializer.Serialize(new { bisher = 1, pfad = ordnerB });
        var marke = JsonSerializer.Serialize(new { bisher = 1, pfad = "relativ/Marke-Ablage-4711" });
        var zuGross = gueltig[..^1] + new string(' ', 16385 - gueltig.Length) + "}";

        var faelle = new (Apiantwort Antwort, int Status, string Code)[]
        {
            (await api.SendeAenderungAsync(gueltig, null), 401, "anmeldung.erforderlich"),
            (await api.SendeAenderungAsync(gueltig, mi), 403, "recht.fehlt"),
            (await api.SendeAenderungAsync(marke, mi), 403, "recht.fehlt"),
            (await api.SendeAenderungAsync(zuGross, mi), 403, "recht.fehlt"),
            (await api.SendeAenderungAsync("kein json", mi, "text/plain"), 403, "recht.fehlt"),
            (await api.SendeAenderungAsync(gueltig, null, autorisierung: keyVonSa), 403, "anmeldung.sitzung-erforderlich"),
            (await api.SendeAenderungAsync(gueltig, instanz.Sa, herkunft: "https://boese.example"), 403, "herkunft.unzulaessig"),
            (await api.SendeAenderungAsync(gueltig, instanz.Sa, "text/plain"), 415, "anfrage.kein-json"),
            (await api.SendeAenderungAsync(zuGross, instanz.Sa), 413, "anfrage.zu-gross"),
            (await api.SendeAenderungAsync(zuGross, instanz.Sa, gestueckelt: true), 413, "anfrage.zu-gross")
        };
        foreach (var koerper in new[] { "{}", """{"pfad":"/x"}""", """{"bisher":1}""", """{"bisher":"1","pfad":"/x"}""", """{"bisher":1.5,"pfad":"/x"}""",
                     """{"bisher":2147483648,"pfad":"/x"}""", """{"bisher":null,"pfad":"/x"}""", """{"bisher":1,"pfad":7}""", """{"bisher":1,"pfad":null}""",
                     """{"bisher":1,"pfad":["/x"]}""", """{"bisher":0,"pfad":"/x"}""", """{"bisher":-1,"pfad":"/x"}""", "[]", "null", """{"bisher":1,"pfad":"\ud83d"}""" })
        {
            faelle = faelle.Append((await api.SendeAenderungAsync(koerper, instanz.Sa), 400, "anfrage.ungueltig")).ToArray();
        }
        var genauGrenze = gueltig[..^1] + new string(' ', 16384 - gueltig.Length) + "}";
        var grenze = await api.SendeAenderungAsync(genauGrenze, instanz.Sa);

        foreach (var (antwort, status, code) in faelle)
        {
            Assert.That((antwort.Status, AblageApi.Fehlercode(antwort)), Is.EqualTo((status, code)), antwort.Inhalt);
        }
        Assert.That(faelle.Select(fall => fall.Antwort.Inhalt), Has.None.Contain("Marke-Ablage-4711"));
        Assert.That(instanz.Einrichtung.Konsolenausgabe(), Has.None.Contain("Marke-Ablage-4711"));
        Assert.That(instanz.Protokoll().Count(zeile => zeile.Ereignis == "ablage.abgewiesen"), Is.EqualTo(faelle.Length));
        Assert.That(Directory.GetFileSystemEntries(ordnerB), Is.Empty);
        Assert.That(grenze.Status, Is.EqualTo(200), "16384 Byte werden gelesen.");
    }

    [Test]
    public async Task Wenn_ein_abgeloester_ordner_zum_verweis_auf_einen_geschuetzten_ort_wurde_dann_wird_der_rueckwechsel_neu_geprueft_und_ein_erlaubtes_ziel_ist_eine_neue_zeile()
    {
        await using var instanz = await Ablageverwaltung.GegebenEineEingerichteteInstanzAsync();
        var zertifikate = instanz.Einrichtung.Instanz.Zertifikatsordner;
        var c2 = instanz.Ordner("c2");
        var c3 = instanz.Ordner("c3");
        Assert.That((await instanz.WennDerSuperadminAendertAsync(1, c2)).Status, Is.EqualTo(200));
        Assert.That((await instanz.WennDerSuperadminAendertAsync(2, instanz.OrdnerA)).Status, Is.EqualTo(200));
        var vorher = Ablageverwaltung.AnsichtAus(await instanz.WennDerSuperadminDenAblageordnerAnsiehtAsync());
        Assert.That((vorher.Id, vorher.Frueher), Is.EqualTo((1, new List<(int, string)> { (2, c2) })), "Ausgang: a aktuell, c2 abgelöst");
        var dateienVorher = Directory.GetFileSystemEntries(zertifikate);
        Directory.Delete(c2);
        File.CreateSymbolicLink(c2, zertifikate);
        var linkAufC2 = Path.Combine(instanz.Wegwerfordner, "link-c2");
        File.CreateSymbolicLink(linkAufC2, c2);

        var abweisungen = new List<Apiantwort>();
        foreach (var pfad in new[] { c2, linkAufC2 })
        {
            abweisungen.Add(await instanz.WennDerSuperadminAendertAsync(1, pfad));
        }
        var nachAbweisung = Ablageverwaltung.AnsichtAus(await instanz.WennDerSuperadminDenAblageordnerAnsiehtAsync());
        File.Delete(c2);
        File.CreateSymbolicLink(c2, c3);
        var erlaubt = await instanz.WennDerSuperadminAendertAsync(1, c2);

        Assert.That(abweisungen.Select(antwort => (antwort.Status, antwort.Status == 400 ? AblageApi.Fehlercode(antwort) : antwort.Inhalt)), Is.All.EqualTo((400, "ablage.nicht-erlaubt")));
        Assert.That((nachAbweisung.Id, nachAbweisung.Pfad, nachAbweisung.Frueher), Is.EqualTo((1, instanz.OrdnerA, vorher.Frueher)));
        Assert.That(Directory.GetFileSystemEntries(zertifikate), Is.EquivalentTo(dateienVorher), "Im Zertifikatsordner entsteht keine Datei.");
        var neu = Ablageverwaltung.AnsichtAus(erlaubt);
        Assert.That((neu.Id, neu.Pfad), Is.EqualTo((3, c3)), "c2 wird nicht reaktiviert, der aufgelöste Ordner c3 ist eine neue Zeile.");
        Assert.That(neu.Frueher.Select(zeile => zeile.Id), Is.EquivalentTo(new[] { 1, 2 }));
    }

    [Test]
    public async Task Wenn_unter_der_passwortpflicht_geaendert_wird_dann_403_ohne_pfad_mit_key_403_und_nach_dem_wechsel_200()
    {
        await using var instanz = await Ablageverwaltung.GegebenEineEingerichteteInstanzAsync();
        var keyVonSa = await instanz.KeyVonAsync(instanz.Sa);
        var ordnerB = instanz.Ordner("Marke-Ablage-4712");
        await Passwortpflichtsetzer.SetzeBeiBestehenderSitzungAsync(instanz.Einrichtung.Verbindungszeichenfolge, "superadmin");

        var mitSitzung = await instanz.WennDerSuperadminAendertAsync(1, ordnerB);
        var mitKey = await instanz.Api.AendereAsync(1, ordnerB, null, autorisierung: keyVonSa);
        var wechsel = await instanz.Einrichtung.Instanz.SendeAsync(
            PasswortaenderungApi.Aenderung(instanz.Sa, SuperadminFestlegen.Beispielpasswort, "neues-passwort-197", null, null));
        var danach = await instanz.WennDerSuperadminAendertAsync(1, ordnerB);

        Assert.That((mitSitzung.Status, AblageApi.Fehlercode(mitSitzung)), Is.EqualTo((403, "passwort.wechsel-erforderlich")));
        Assert.That(mitSitzung.Inhalt, Does.Not.Contain("Marke-Ablage-4712"));
        Assert.That((mitKey.Status, AblageApi.Fehlercode(mitKey)), Is.EqualTo((403, "anmeldung.sitzung-erforderlich")));
        Assert.That(wechsel.Status, Is.EqualTo(204), wechsel.Inhalt);
        var ansicht = Ablageverwaltung.AnsichtAus(danach);
        Assert.That((ansicht.Id, ansicht.Pfad), Is.EqualTo((2, ordnerB)), "Der Ordner blieb bis zum Wechsel a (bisher 1 wurde angenommen), danach gilt 200.");
    }

    private static bool Gleich(Ablageverwaltung.Ansicht links, Ablageverwaltung.Ansicht rechts) =>
        (links.Id, links.Pfad, links.Erreichbar, links.FestgelegtVon) == (rechts.Id, rechts.Pfad, rechts.Erreichbar, rechts.FestgelegtVon)
        && links.Frueher.SequenceEqual(rechts.Frueher);
}
