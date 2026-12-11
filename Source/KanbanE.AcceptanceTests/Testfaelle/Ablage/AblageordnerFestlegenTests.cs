using System.Text.Json;
using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Ablage;

public sealed class AblageordnerFestlegenTests
{
    [Test]
    public async Task EinVorhandenerOrdnerSchliesstDieEinrichtungAb()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        var (cookie, ordner) = await EingerichteteInstanz.RichteEinAsync(einrichtung.Instanz);

        Assert.That(await einrichtung.WennDieInstanzNachDerEinrichtungGefragtWirdAsync(), Is.EqualTo("abgeschlossen"));
        Assert.That((await einrichtung.WennEinClientRuftAsync("GET", "/api/boards", cookie)).Status, Is.EqualTo(200));
        Assert.That(Directory.GetFileSystemEntries(ordner), Is.Empty);
        Assert.That(einrichtung.Konsolenprotokoll().Count(zeile =>
            zeile.Ereignis == "einrichtung.ablage-festgelegt" && zeile.Text("ordner") == ordner), Is.EqualTo(1));
        var angelegt = await einrichtung.Instanz.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/boards",
            """{"titel":"Erstes Board"}""", "application/json", cookie));
        Assert.That(angelegt.Status, Is.EqualTo(201));
        Directory.Delete(ordner);
        await einrichtung.StarteNeuAsync();
        Assert.That(await einrichtung.WennDieInstanzNachDerEinrichtungGefragtWirdAsync(), Is.EqualTo("abgeschlossen"));
        var boards = await einrichtung.WennEinClientRuftAsync("GET", "/api/boards?q=Erstes%20Board", cookie);
        Assert.That(boards.Status, Is.EqualTo(200));
        Assert.That(boards.Inhalt, Does.Contain("Erstes Board"));
    }

    [Test]
    public async Task OhneVermerkBleibtDerBetriebGesperrt()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        var cookie = await EingerichteteInstanz.LegeNurSuperadminFestAsync(einrichtung.Instanz);

        Assert.That(await einrichtung.WennDieInstanzNachDerEinrichtungGefragtWirdAsync(), Is.EqualTo("ablage"));
        var boards = await einrichtung.WennEinClientRuftAsync("GET", "/api/boards", cookie);
        Assert.That(boards.Status, Is.EqualTo(409));
        Assert.That(SuperadminFestlegen.FehlercodeAus(boards), Is.EqualTo("einrichtung.ablage-fehlt"));
        Assert.That((await einrichtung.WerBinIchAsync(cookie)).Status, Is.EqualTo(200));
        await PruefeGesperrteWegeAsync(einrichtung, cookie);
        await einrichtung.LegeBestandsbenutzerAnAsync();
        var mi = await EingerichteteInstanz.MeldeAnAsync(einrichtung.Instanz, "mi", AnmeldenUndAbmelden.PasswortVonMi);
        await PruefeGesperrteWegeAsync(einrichtung, mi);
        await einrichtung.StarteNeuAsync();
        await PruefeGesperrteWegeAsync(einrichtung, cookie);
        await PruefeGesperrteWegeAsync(einrichtung, mi);
    }

    [Test]
    public async Task FehlausgaengeLassenDenSchrittOffen()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        var cookie = await EingerichteteInstanz.LegeNurSuperadminFestAsync(einrichtung.Instanz);
        var testordner = einrichtung.Instanz.NeuerAblageordner();
        var datei = Path.Combine(testordner, "datei.txt");
        await File.WriteAllTextAsync(datei, "Bestand");
        foreach (var (pfad, fehler) in new[]
        {
            ("ablage/relativ", "ablage.pfad-ungueltig"),
            (Path.Combine(testordner, "fehlt"), "ablage.nicht-vorhanden"),
            (datei, "ablage.kein-ordner"),
            (einrichtung.Instanz.Logordner, "ablage.nicht-erlaubt")
        })
        {
            var antwort = await EingerichteteInstanz.SendeAblageAsync(einrichtung.Instanz, pfad, cookie);
            Assert.That(antwort.Status, Is.EqualTo(400));
            Assert.That(SuperadminFestlegen.FehlercodeAus(antwort), Is.EqualTo(fehler));
            Assert.That(await einrichtung.WennDieInstanzNachDerEinrichtungGefragtWirdAsync(), Is.EqualTo("ablage"));
        }

        var erfolg = await EingerichteteInstanz.SendeAblageAsync(einrichtung.Instanz, testordner, cookie);
        Assert.That(erfolg.Status, Is.EqualTo(200));
        using var inhalt = JsonDocument.Parse(erfolg.Inhalt);
        Assert.That(inhalt.RootElement.GetProperty("pfad").GetString(), Is.EqualTo(testordner));
        Assert.That(await File.ReadAllTextAsync(datei), Is.EqualTo("Bestand"));
    }

    [Test]
    public async Task NurDieSuperadminSitzungKannDenOrdnerEinmalFestlegen()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        var instanz = einrichtung.Instanz;
        var ordner = instanz.NeuerAblageordner();
        var datei = Path.Combine(ordner, "bestand");
        await File.WriteAllTextAsync(datei, "bleibt");
        string[] varianten = [ordner, Path.Combine(ordner, "fehlt"), datei, instanz.Logordner, "relativ"];
        foreach (var variante in varianten)
        {
            PruefeFehler(await EingerichteteInstanz.SendeAblageAsync(instanz, variante, null), 409, "einrichtung.offen");
        }
        var cookie = await EingerichteteInstanz.LegeNurSuperadminFestAsync(instanz);
        await einrichtung.LegeBestandsbenutzerAnAsync();
        var mi = await EingerichteteInstanz.MeldeAnAsync(instanz, "mi", AnmeldenUndAbmelden.PasswortVonMi);
        var alterCookie = cookie;
        Assert.That((await einrichtung.WennEinClientRuftAsync("DELETE", "/api/sitzung", alterCookie)).Status, Is.EqualTo(204));
        cookie = await EingerichteteInstanz.MeldeAnAsync(instanz, "superadmin", SuperadminFestlegen.Beispielpasswort);

        foreach (var ungueltigeSitzung in new[] { null, "__Host-kanbanE-sitzung=erfunden", alterCookie })
        {
            PruefeFehler(await EingerichteteInstanz.SendeAblageAsync(instanz, ordner, ungueltigeSitzung), 401, "anmeldung.erforderlich");
        }
        PruefeFehler(await EingerichteteInstanz.SendeAblageAsync(instanz, ordner, mi), 403, "recht.fehlt");
        PruefeFehler(await EingerichteteInstanz.SendeAblageAsync(instanz, ordner, cookie, herkunft: "https://fremd.example"),
            403, "herkunft.unzulaessig");
        PruefeFehler(await EingerichteteInstanz.SendeAblageAsync(instanz, ordner, cookie, abrufStelle: "cross-site"),
            403, "herkunft.unzulaessig");
        PruefeFehler(await EingerichteteInstanz.SendeAblageAsync(instanz, ordner, cookie, typ: "text/plain"),
            415, "anfrage.kein-json");
        Assert.That(await einrichtung.WennDieInstanzNachDerEinrichtungGefragtWirdAsync(), Is.EqualTo("ablage"));
        Assert.That(Directory.GetFileSystemEntries(ordner), Is.EqualTo(new[] { datei }));

        var erster = await EingerichteteInstanz.LegeAblageFestAsync(instanz, cookie);
        foreach (var variante in varianten)
        {
            PruefeFehler(await EingerichteteInstanz.SendeAblageAsync(instanz, variante, cookie), 409, "ablage.bereits-festgelegt");
            PruefeFehler(await EingerichteteInstanz.SendeAblageAsync(instanz, variante, mi), 403, "recht.fehlt");
        }
        Assert.That(einrichtung.Konsolenprotokoll().Single(zeile => zeile.Ereignis == "einrichtung.ablage-festgelegt").Text("ordner"),
            Is.EqualTo(erster));
        Assert.That(await File.ReadAllTextAsync(datei), Is.EqualTo("bleibt"));
    }

    [Test]
    public async Task UngueltigeEingabenWerdenNichtInsProtokollUebernommen()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        var instanz = einrichtung.Instanz;
        var cookie = await EingerichteteInstanz.LegeNurSuperadminFestAsync(instanz);
        const string marke = "Marke-Ablage-4711";
        var ordner = instanz.NeuerAblageordner();
        foreach (var zeichen in "\n\u202E")
        {
            var antwort = await EingerichteteInstanz.SendeAblageAsync(instanz, Path.Combine(ordner, marke + zeichen), cookie);
            PruefeFehler(antwort, 400, "ablage.pfad-ungueltig");
        }
        foreach (var koerper in new[] { """{"pfad":7}""", """{"pfad":[]}""", """{"pfad":null}""", "{}", """{"pfad":"\ud83d"}""" })
        {
            PruefeFehler(await EingerichteteInstanz.SendeAblagekoerperAsync(instanz, koerper, cookie), 400, "anfrage.ungueltig");
        }

        await einrichtung.StarteNeuAsync();
        Assert.That(await einrichtung.WennDieInstanzNachDerEinrichtungGefragtWirdAsync(), Is.EqualTo("ablage"));
        Assert.That(einrichtung.Instanz.RoheDateizeilen(), Has.None.Contains(marke));
        var abweisungen = einrichtung.Instanz.Dateiprotokoll().Where(zeile => zeile.Ereignis == "einrichtung.abgewiesen").ToArray();
        Assert.That(abweisungen.Count(zeile => zeile.Text("grund") == "ablage-pfad-ungueltig" && string.IsNullOrEmpty(zeile.Text("ordner"))), Is.EqualTo(7));

        var erlaubterPfad = Directory.CreateDirectory(Path.Combine(ordner, marke)).FullName;
        Assert.That((await EingerichteteInstanz.SendeAblageAsync(einrichtung.Instanz, erlaubterPfad, cookie)).Status, Is.EqualTo(200));
        await einrichtung.StarteNeuAsync();
        Assert.That(einrichtung.Instanz.RoheDateizeilen(), Has.Some.Contains(marke));
    }

    [Test]
    [Platform(Exclude = "Win")]
    public async Task EinDateisystemfehlerGibtDenBetroffenenPfadNichtPreis()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        var instanz = einrichtung.Instanz;
        var cookie = await EingerichteteInstanz.LegeNurSuperadminFestAsync(instanz);
        var ordner = instanz.NeuerAblageordner();
        const string marke = "Marke-Ablage-Dateisystem";
        var unlesbaresSegment = new string('a', 260) + marke;

        var antwort = await EingerichteteInstanz.SendeAblageAsync(instanz, Path.Combine(ordner, unlesbaresSegment), cookie);

        PruefeFehler(antwort, 400, "ablage.nicht-schreibbar");
        Assert.That(await einrichtung.WennDieInstanzNachDerEinrichtungGefragtWirdAsync(), Is.EqualTo("ablage"));
        Assert.That(Directory.GetFileSystemEntries(ordner), Is.Empty);
        await einrichtung.StarteNeuAsync();
        Assert.That(einrichtung.Instanz.RoheDateizeilen(), Has.None.Contains(marke));
    }

    [Test]
    [Platform(Exclude = "Win")]
    public async Task NurDerAufgeloesteErlaubteOrdnerWirdBekanntGegeben()
    {
        await using var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        var instanz = einrichtung.Instanz;
        var cookie = await EingerichteteInstanz.LegeNurSuperadminFestAsync(instanz);
        var ordner = instanz.NeuerAblageordner();
        var namenVorher = Directory.GetFileSystemEntries(instanz.Zertifikatsordner).Order().ToArray();
        var leererZielordner = Directory.CreateDirectory(Path.Combine(ordner, "ablage")).FullName;
        var erlaubt = Path.Combine(ordner, "erlaubt");
        Directory.CreateSymbolicLink(erlaubt, leererZielordner);
        var gesperrt = Path.Combine(ordner, "gesperrt");
        Directory.CreateSymbolicLink(gesperrt, instanz.Zertifikatsordner);
        foreach (var pfad in new[] { gesperrt, instanz.Zertifikatsordner, Path.Combine(ordner, "..", "zertifikate") })
        {
            var ergebnis = await EingerichteteInstanz.SendeAblageAsync(instanz, pfad, cookie);
            PruefeFehler(ergebnis, 400, "ablage.nicht-erlaubt");
        }
        Assert.That(await einrichtung.WennDieInstanzNachDerEinrichtungGefragtWirdAsync(), Is.EqualTo("ablage"));
        Assert.That(Directory.GetFileSystemEntries(instanz.Zertifikatsordner).Order(), Is.EqualTo(namenVorher));

        var erfolg = await EingerichteteInstanz.SendeAblageAsync(instanz, erlaubt, cookie);
        Assert.That(erfolg.Status, Is.EqualTo(200), erfolg.Inhalt);
        using var inhalt = JsonDocument.Parse(erfolg.Inhalt);
        Assert.That(inhalt.RootElement.GetProperty("pfad").GetString(), Is.EqualTo(leererZielordner));
        Assert.That(Directory.GetFileSystemEntries(leererZielordner), Is.Empty);
        await einrichtung.StarteNeuAsync();
        Assert.That(await einrichtung.WennDieInstanzNachDerEinrichtungGefragtWirdAsync(), Is.EqualTo("abgeschlossen"));
    }

    private static async Task PruefeGesperrteWegeAsync(SuperadminFestlegen einrichtung, string cookie)
    {
        string[] frei = ["POST /api/sitzung", "DELETE /api/sitzung", "GET /api/wer", "GET /api/instanz",
            "GET /api", "GET /api/endpunkte", "GET /api/openapi.json", "POST /api/einrichtung/ablage",
            "POST /api/einrichtung/superadmin", "GET /api/zertifikat"];
        var registrierte = einrichtung.RegistrierteApiWege().Except(frei).ToArray();
        Assert.That(registrierte.Length, Is.GreaterThanOrEqualTo(3));
        Assert.That(registrierte, Is.SupersetOf(["GET /api/signale", "POST /api/signale", "PUT /api/signale/{schluessel}", "DELETE /api/signale/{schluessel}"]));
        var wege = registrierte.Concat(["GET /API/boards", "GET /api/boards/", "PUT /api/einrichtung/ablage"]);
        foreach (var weg in wege)
        {
            var teile = weg.Split(' ', 2);
            var konkreterPfad = Regex.Replace(teile[1], "\\{[^}]+\\}", "beispiel");
            PruefeFehler(await einrichtung.WennEinClientRuftAsync(teile[0], konkreterPfad, cookie), 409, "einrichtung.ablage-fehlt");
        }
        PruefeFehler(await einrichtung.WennEinClientRuftAsync("GET", "/api/instanz/../boards", cookie), 400, "pfad.ungueltig");
        Assert.That((await einrichtung.WennEinClientRuftAsync("HEAD", "/api/boards", cookie)).Status, Is.EqualTo(409));
        var doppelterTrenner = await einrichtung.WennEinClientRuftAsync("GET", "//api/boards", cookie);
        Assert.That(doppelterTrenner.Inhalt, Does.Not.Contain("\"boards\":"));
        var alt = await einrichtung.WennDerSuperadminSeinPasswortFestlegtAsync("anderes-passwort-42", cookie);
        PruefeFehler(alt, 409, "einrichtung.abgeschlossen");
    }

    private static void PruefeFehler(Apiantwort antwort, int status, string fehler)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        Assert.That(antwort.Inhalt, Is.EqualTo($$"""{"fehler":"{{fehler}}"}"""));
    }
}
