using System.Diagnostics;
using KanbanE.AcceptanceTests.Testsprache.Instanz;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Instanz;

// Angriffsmatrix I0009: der anonyme Weg bekommt Prüfungen mit Wirkung auf Datenbank und Dateisystem; die Last hängt nicht vom Anfrager ab.
// Gemessen wird, was der Server tut: eine Ereignissitzung auf der eigenen Test-Datenbank zählt jedes `SELECT 1` der Prüfung.
public sealed class InstanzZustandAngriffTests
{
    private const string Pruefabfrage = "SELECT 1";
    private static readonly TimeSpan Flutdauer = TimeSpan.FromSeconds(10);

    // Höchstens eine Prüfung je 2 s: 10 s / 2 s + 1 (Rand des Fensters).
    private const int HoechstzahlPruefungenInDerFlut = 6;

    private static string[] Abfragen =>
        ["", "?_=1", "?_=2", "?refresh=1", "?streng=1", "?tief=1", "?a=1&a=2", "?cache=no", "?_=%00"];

    private static KeyValuePair<string, string>[][] Kopfsaetze =>
    [
        [],
        [new("Cache-Control", "no-cache"), new("Pragma", "no-cache")],
        [new("Cache-Control", "max-age=0")],
        [new("If-None-Match", "*")],
        [new("If-Modified-Since", "Wed, 21 Oct 2015 07:28:00 GMT")],
        [new("Range", "bytes=0-5")],
        [new("Accept-Encoding", "gzip, br")],
        [new("X-Forwarded-For", "203.0.113.7"), new("X-Forwarded-Host", "marke-host-7")],
        [new("Connection", "close")]
    ];

    [Test]
    public async Task Wenn_beide_teile_benutzbar_sind_und_zehn_sekunden_lang_mit_wechselnden_koepfen_und_parametern_gerufen_wird_dann_prueft_der_server_hoechstens_sechsmal()
    {
        await using var zustand = await Instanzzustand.GegebenEineEingerichteteInstanzAsync();
        await using var zaehler = await Abfragenzaehler.StarteAsync(zustand.Einrichtung.Verbindungszeichenfolge, Pruefabfrage);
        await BeweiseDassDerZaehlerMisstAsync(zustand, zaehler);
        var erste = await zustand.WarteAufAsync(antwort => antwort.IstZustand("abgeschlossen", "ok", "ok"), "beide ok");

        var vorher = await zaehler.StandAsync();
        var kopfsaetze = Kopfsaetze;
        var abfragen = Abfragen;
        var antworten = await FlutAsync(zustand, Flutdauer, nummer =>
            zustand.LiesAsync(koepfe: kopfsaetze[nummer % kopfsaetze.Length], pfad: "/api/instanz" + abfragen[nummer % abfragen.Length]));
        var nachher = await zaehler.StandAsync();

        Assert.That(antworten.Count, Is.GreaterThan(50), "Die Flut hat stattgefunden.");
        Assert.That(nachher - vorher, Is.LessThanOrEqualTo(HoechstzahlPruefungenInDerFlut), $"{antworten.Count} Aufrufe in {Flutdauer.TotalSeconds:0} s");
        Assert.That(antworten.Select(antwort => antwort.Status), Is.All.EqualTo(200));
        Assert.That(antworten.Select(antwort => antwort.Antwort.Inhalt).Distinct(), Is.EqualTo(new[] { erste.Antwort.Inhalt }), "Byte-gleich zur Antwort ohne Kopf und Parameter.");
        Assert.That(antworten.All(antwort => antwort.VerbietetZwischenspeicher), Is.True);
        Assert.That(antworten.SelectMany(antwort => antwort.Antwort.Kopfzeilen), Has.None.StartWith("etag:").And.None.StartWith("last-modified:"));
    }

    [TestCase("offen")]
    [TestCase("ablage")]
    public async Task Wenn_die_einrichtung_noch_nicht_abgeschlossen_ist_und_zehn_sekunden_lang_gerufen_wird_dann_prueft_der_server_hoechstens_sechsmal(string schritt)
    {
        await using var zustand = schritt == "offen"
            ? await Instanzzustand.GegebenEineInstanzMitOffenerEinrichtungAsync()
            : await Instanzzustand.GegebenEineInstanzImEinrichtungsschrittAblageAsync();
        await using var zaehler = await Abfragenzaehler.StarteAsync(zustand.Einrichtung.Verbindungszeichenfolge, Pruefabfrage);
        await BeweiseDassDerZaehlerMisstAsync(zustand, zaehler);
        await zustand.WarteAufAsync(antwort => antwort.IstZustand(schritt, "ok", "offen"), $"Schritt {schritt}");

        var vorher = await zaehler.StandAsync();
        var antworten = await FlutAsync(zustand, Flutdauer, _ => zustand.LiesAsync());
        var nachher = await zaehler.StandAsync();

        Assert.That(antworten.Count, Is.GreaterThan(50));
        Assert.That(nachher - vorher, Is.LessThanOrEqualTo(HoechstzahlPruefungenInDerFlut));
        Assert.That(antworten.Select(antwort => antwort.Zustand), Is.All.EqualTo((schritt, "ok", "offen")));
    }

    [Test]
    public async Task Wenn_andere_methoden_den_weg_rufen_dann_startet_keine_eine_pruefung_und_kein_zustand_steht_im_koerper()
    {
        await using var zustand = await Instanzzustand.GegebenEineEingerichteteInstanzAsync();
        await using var zaehler = await Abfragenzaehler.StarteAsync(zustand.Einrichtung.Verbindungszeichenfolge, Pruefabfrage);
        await WarteBisDasGedaechtnisAbgelaufenIstAsync(zustand, zaehler);

        var vorher = await zaehler.StandAsync();
        var anfragen = new List<Apiantwort>();
        foreach (var methode in new[] { "POST", "PUT", "PATCH", "DELETE", "OPTIONS", "TRACE" })
        {
            anfragen.Add((await zustand.LiesAsync(methode: new HttpMethod(methode))).Antwort);
        }
        anfragen.Add((await zustand.LiesAsync(methode: HttpMethod.Post, koepfe: [new("X-HTTP-Method-Override", "GET")])).Antwort);
        var nachher = await zaehler.StandAsync();
        await zustand.LiesAsync();
        var mitGet = await zaehler.StandAsync();

        Assert.That(nachher - vorher, Is.Zero);
        Assert.That(mitGet - nachher, Is.EqualTo(1), "Positivkontrolle: ein GET nach dem Ablauf des Gedächtnisses prüft.");
        Assert.That(anfragen.Select(antwort => antwort.Status), Is.All.Not.EqualTo(200));
        Assert.That(anfragen.Select(antwort => antwort.Inhalt), Has.None.Contain("datenbank"));
    }

    [Test]
    public async Task Wenn_pfadvarianten_den_weg_erreichen_dann_liefern_sie_denselben_koerper_mit_no_store_und_nur_fuenf_feldern()
    {
        await using var zustand = await Instanzzustand.GegebenEineEingerichteteInstanzAsync();
        var kontrolle = await zustand.WarteAufAsync(antwort => antwort.IstZustand("abgeschlossen", "ok", "ok"), "beide ok");
        var varianten = new[] { "/api/instanz/", "//api/instanz", "/API/INSTANZ", "/api/instanz%2F", "/api/instanz/..;/x", "/api/instanz.json", "/api/instanz?a=%00" };

        var antworten = new List<(string Pfad, Instanzzustand.Zustandsantwort Antwort)>();
        foreach (var pfad in varianten)
        {
            antworten.Add((pfad, await zustand.LiesAsync(pfad: pfad)));
        }

        var erreichen = antworten.Where(eintrag => eintrag.Antwort.Status == 200).ToArray();
        Assert.That(erreichen.Select(eintrag => eintrag.Pfad), Does.Contain("/API/INSTANZ").And.Contain("/api/instanz?a=%00"), "Kontrolle: mindestens diese Varianten erreichen den Weg.");
        foreach (var (pfad, antwort) in erreichen)
        {
            Assert.That(antwort.Antwort.Inhalt, Is.EqualTo(kontrolle.Antwort.Inhalt), pfad);
            Assert.That(antwort.VerbietetZwischenspeicher, Is.True, pfad);
            Assert.That(antwort.Schluessel, Is.EquivalentTo(Instanzzustand.Schluessel), pfad);
        }
    }

    [Test]
    public async Task Wenn_ein_koerper_angekuendigt_aber_nie_gesendet_wird_dann_antwortet_der_weg_sofort_ohne_ihn_zu_lesen()
    {
        await using var zustand = await Instanzzustand.GegebenEineEingerichteteInstanzAsync();
        var uhr = Stopwatch.StartNew();

        var statuszeile = await zustand.Instanz.SendeNurKopfAsync("/api/instanz", "marke-cookie-7=1", 1073741824, "GET");

        Assert.That(statuszeile, Does.StartWith("HTTP/1.1 200"));
        Assert.That(uhr.Elapsed, Is.LessThan(TimeSpan.FromSeconds(10)));
    }

    [Test]
    public async Task Wenn_der_kopf_noch_nicht_vollstaendig_ist_dann_startet_keine_pruefung_und_danach_genau_eine()
    {
        await using var zustand = await Instanzzustand.GegebenEineEingerichteteInstanzAsync();
        await using var zaehler = await Abfragenzaehler.StarteAsync(zustand.Einrichtung.Verbindungszeichenfolge, Pruefabfrage);
        await WarteBisDasGedaechtnisAbgelaufenIstAsync(zustand, zaehler);
        long beiOffenemKopf = -1;
        var vorher = await zaehler.StandAsync();

        var statuszeile = await zustand.Instanz.SendeKopfInZweiTeilenAsync("/api/instanz", async () =>
        {
            await Task.Delay(500);
            beiOffenemKopf = await zaehler.StandAsync();
        });
        var nachher = await zaehler.StandAsync();

        Assert.That(statuszeile, Does.StartWith("HTTP/1.1 200"));
        Assert.That(beiOffenemKopf - vorher, Is.Zero, "Vor dem vollständigen Kopf startet nichts.");
        Assert.That(nachher - vorher, Is.EqualTo(1), "Positivkontrolle: danach prüft genau ein Aufruf.");
    }

    [Test]
    public async Task Wenn_eine_fremde_seite_den_weg_lesen_will_dann_gibt_es_keine_freigabe_fuer_die_herkunft()
    {
        await using var zustand = await Instanzzustand.GegebenEineEingerichteteInstanzAsync();

        var lesen = await zustand.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/instanz", Herkunft: "https://fremd.example"));
        var vorabfrage = await zustand.Instanz.SendeAsync(new Apianfrage(HttpMethod.Options, "/api/instanz", Herkunft: "https://fremd.example",
            Zusatzkoepfe: [new("Access-Control-Request-Method", "GET")]));

        Assert.That(lesen.Status, Is.EqualTo(200), "Kontrolle: der Weg antwortet.");
        Assert.That(lesen.Kopfzeilen.Concat(vorabfrage.Kopfzeilen), Has.None.StartWith("access-control-"));
    }

    [Test]
    public async Task Wenn_aufrufer_waehrend_der_pruefung_abbrechen_dann_bleiben_die_regulaeren_antworten_ok()
    {
        await using var zustand = await Instanzzustand.GegebenEineEingerichteteInstanzAsync();
        var anfragen = new List<Task<Apiantwort>>();
        for (var nummer = 0; nummer < 20; nummer++)
        {
            anfragen.Add(zustand.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, $"/api/instanz?abbruch={nummer}", AbbruchNachMillisekunden: 50)));
            anfragen.Add(zustand.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, $"/api/instanz?regulaer={nummer}")));
        }

        var antworten = await Task.WhenAll(anfragen);

        var regulaer = antworten.Where((_, index) => index % 2 == 1).ToArray();
        Assert.That(regulaer.Select(antwort => antwort.Status), Is.All.EqualTo(200));
        Assert.That(regulaer.Select(antwort => new Instanzzustand.Zustandsantwort(antwort).Zustand), Is.All.EqualTo(("abgeschlossen", "ok", "ok")));
    }

    private static async Task<List<Instanzzustand.Zustandsantwort>> FlutAsync(Instanzzustand zustand, TimeSpan dauer, Func<int, Task<Instanzzustand.Zustandsantwort>> anfrage)
    {
        _ = zustand;
        var ergebnisse = new List<Instanzzustand.Zustandsantwort>();
        var gesperrt = new Lock();
        var nummer = -1;
        var ende = Stopwatch.StartNew();
        var arbeiter = Enumerable.Range(0, 6).Select(async _ =>
        {
            while (ende.Elapsed < dauer)
            {
                var antwort = await anfrage(Interlocked.Increment(ref nummer));
                lock (gesperrt)
                {
                    ergebnisse.Add(antwort);
                }
            }
        });
        await Task.WhenAll(arbeiter);
        return ergebnisse;
    }

    // Positivkontrolle (E3): „null“ ist erst glaubwürdig, wenn der Zähler eine Prüfung gezeigt hat; er muss sie binnen 10 s sehen.
    private static async Task BeweiseDassDerZaehlerMisstAsync(Instanzzustand zustand, Abfragenzaehler zaehler)
    {
        var vorher = await zaehler.StandAsync();
        var frist = Stopwatch.StartNew();
        while (await zaehler.StandAsync() == vorher)
        {
            await zustand.LiesAsync();
            Assert.That(frist.Elapsed, Is.LessThan(TimeSpan.FromSeconds(10)), "Der Zähler misst nicht: er sah keine Prüfung.");
            await Task.Delay(100);
        }
    }

    // Bedingtes Warten: erst wenn ein Aufruf nachweislich geprüft hat und danach mehr als 2 s vergangen sind, ist das Gedächtnis abgelaufen.
    private static async Task WarteBisDasGedaechtnisAbgelaufenIstAsync(Instanzzustand zustand, Abfragenzaehler zaehler)
    {
        await BeweiseDassDerZaehlerMisstAsync(zustand, zaehler);
        var seit = Stopwatch.StartNew();
        while (seit.Elapsed < TimeSpan.FromSeconds(2.5))
        {
            await Task.Delay(100);
        }
    }
}
