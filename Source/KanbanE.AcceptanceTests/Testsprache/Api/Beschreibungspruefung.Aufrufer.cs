using System.Collections.Immutable;
using System.Diagnostics;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

// R00134 B1385: dieselbe Abfrage ergibt für jeden Aufrufer dieselben Bytes (T6, D1, D2, C4, G1, G2, G4); der Bau läuft einmal (T7, F3, F4, T8);
// die Arbeit je Aufruf ist konstant und wächst nicht mit dem Wert (F1, F7).
internal sealed partial class Beschreibungspruefung
{
    private static readonly ImmutableArray<string> Abfragen =
    [
        "", Endpunktgrenzen.Kurz, Endpunktgrenzen.Voll, "?weg=/api/boards", "?weg=/api/boards/%7Bslug%7D", "?weg=/api/gibt-es-nicht-1", "?weg=a&weg=b",
        "?format=xml"
    ];

    private static readonly ImmutableArray<string> VerbotenerKopf =
    [
        "access-control-allow-origin:", "vary:", "etag:", "last-modified:", "expires:", "set-cookie:", "location:", "link:", "content-disposition:", "refresh:"
    ];

    public async Task PruefeGleicheBytesJeAufruferAsync()
    {
        var vorEinrichtung = await SammleFingerabdruckeAsync(null);
        await RichteEinAsync();
        var nachEinrichtung = await SammleFingerabdruckeAsync(null);
        Assert.That(nachEinrichtung, Is.EqualTo(vorEinrichtung), "kein Wechsel der Form je Zustand der Einrichtung");

        var ungueltigerKey = "Bearer kbe_" + new string('A', 43);
        var mitSitzung = await SammleFingerabdruckeAsync(_sitzung);
        var mitKaputtemCookie = await SammleFingerabdruckeAsync("__Host-kanbanE-sitzung=gibt-es-nicht");
        var mitKaputtemKey = await SammleFingerabdruckeAsync(null, autorisierung: ungueltigerKey);
        var mitKaputtemSchema = await SammleFingerabdruckeAsync(null, autorisierung: "Basic eDp5");
        var mitLeeremBearer = await SammleFingerabdruckeAsync(null, autorisierung: "Bearer");
        var mitFremdemHost = await SammleFingerabdruckeAsync(null, host: BeschreibungApi.FremderHost);
        var mitKoepfen = await SammleFingerabdruckeAsync(null, koepfe: FremdeKoepfe());
        Assert.That(nachEinrichtung.Count, Is.EqualTo(Abfragen.Length));
        var alle = new Dictionary<string, List<string>>
        {
            ["Sitzung"] = mitSitzung, ["kaputter Cookie"] = mitKaputtemCookie, ["ungültiger Key"] = mitKaputtemKey, ["Basic"] = mitKaputtemSchema,
            ["leerer Bearer"] = mitLeeremBearer, ["fremder Host"] = mitFremdemHost, ["fremde Köpfe"] = mitKoepfen
        };
        foreach (var (aufrufer, fingerabdruecke) in alle)
        {
            Assert.That(fingerabdruecke, Is.EqualTo(nachEinrichtung), $"{aufrufer}: gleiche Bytes wie ohne Anmeldung");
        }

        Assert.That(nachEinrichtung.Select(abdruck => abdruck.Split('|')[0]), Is.EqualTo(new[] { "200", "200", "200", "200", "200", "404", "400", "400" }),
            "Positivkontrolle: die Antworten sind die erwarteten Formen");
    }

    public async Task PruefeKopfzeilenAllerFormenAsync()
    {
        foreach (var abfrage in Abfragen)
        {
            var antwort = await _api.ListeAsync(abfrage, host: BeschreibungApi.FremderHost, koepfe: FremdeKoepfe());
            Assert.That(antwort.Kopfzeilen, Does.Contain("cache-control: no-store"), abfrage);
            Assert.That(antwort.Kopfzeilen, Does.Contain("x-content-type-options: nosniff"), abfrage);
            Assert.That(antwort.Kopfzeilen, Has.Some.StartWith("content-type: application/json"), abfrage);
            foreach (var kopf in VerbotenerKopf)
            {
                Assert.That(antwort.Kopfzeilen, Has.None.StartWith(kopf), $"{abfrage}: {kopf}");
            }

            Assert.That(antwort.Inhalt, Does.Not.Contain(BeschreibungApi.FremderHost), abfrage);
            Assert.That(antwort.Status, Is.Not.EqualTo(206), abfrage);
        }
    }

    public async Task PruefeBauNurEinmalUeberAlleFormenAsync()
    {
        var wegzeilenVorher = Wegzeilen();
        foreach (var abfrage in new[] { "?weg=a&weg=b", "?format=xml", "?weg=", "?weg=" + new string('a', 257) })
        {
            Assert.That((await _api.ListeAsync(abfrage)).Status, Is.EqualTo(400), abfrage);
        }

        Assert.That(Bauzeilen(), Is.Empty, "eine ungültige Abfrage startet den Bau nicht");

        var aufrufe = Enumerable.Range(0, 200).Select(index => Abfragen[index % Abfragen.Length]).ToArray();
        foreach (var gruppe in aufrufe.Chunk(50))
        {
            var antworten = await Task.WhenAll(gruppe.Select(abfrage => _api.ListeAsync(abfrage)));
            Assert.That(antworten.Select(antwort => antwort.Status), Has.None.GreaterThanOrEqualTo(500));
        }

        var gebaut = Bauzeilen();
        Assert.That(gebaut, Has.Length.EqualTo(1), "200 gemischte Aufrufe, 50 gleichzeitig auf kalter Instanz: ein Bau");
        Assert.That(gebaut.Single().Zahl("anzahl"), Is.EqualTo(ProtokollierteWege().Count));
        Assert.That(Wegzeilen(), Is.EqualTo(wegzeilenVorher), "kein neuer Weg: die Zeilen api.endpunkt bleiben");
        var listenwege = instanz.Konsolenprotokoll().Count(zeile => zeile.Ereignis == "api.endpunkt" && zeile.Text("methode") == "GET" && zeile.Text("pfad") == Endpunktgrenzen.Pfad);
        Assert.That(listenwege, Is.EqualTo(1), "Positivkontrolle: GET /api/endpunkte steht genau einmal darin");
    }

    public async Task PruefeParallelLesendeEinzelheitenAsync()
    {
        var pfade = ProtokollierteWege().Keys.Select(weg => weg.Pfad).Distinct().Order(StringComparer.Ordinal).ToArray();
        var einzeln = new Dictionary<string, string>();
        foreach (var pfad in pfade)
        {
            einzeln[pfad] = BeschreibungApi.Fingerabdruck(await _api.ListeAsync(Endpunktgrenzen.Einzelheitenabfrage(Uri.EscapeDataString(pfad))));
        }

        var voll = BeschreibungApi.Fingerabdruck(await _api.ListeAsync(Endpunktgrenzen.Voll));
        var aufgaben = Enumerable.Range(0, 200).Select(index => Task.Run(async () =>
        {
            var istVollform = index % 10 == 0;
            if (istVollform)
            {
                return BeschreibungApi.Fingerabdruck(await _api.ListeAsync(Endpunktgrenzen.Voll)) == voll;
            }

            var pfad = pfade[index % pfade.Length];
            var abdruck = BeschreibungApi.Fingerabdruck(await _api.ListeAsync(Endpunktgrenzen.Einzelheitenabfrage(Uri.EscapeDataString(pfad))));
            return abdruck == einzeln[pfad];
        })).ToArray();
        var ergebnisse = await Task.WhenAll(aufgaben);
        Assert.That(ergebnisse, Has.All.True, "200 parallele Aufrufe ergeben je Pfad die Bytes des Einzelaufrufs");
    }

    // F1: unbekannte Werte wachsen nirgends. Der Speicher des Dienstprozesses wächst über 20 000 verschiedene lange Werte nicht über das Rauschen.
    public async Task PruefeKeinWachstumJeWertAsync()
    {
        await _api.ListeAsync();
        await SendeVieleWerteAsync("weg", 2_000, 0);
        var vorher = Arbeitsspeicher();
        await SendeVieleWerteAsync("weg", 10_000, 100_000);
        await SendeVieleWerteAsync("format", 10_000, 200_000);
        var nachher = Arbeitsspeicher();
        var zuwachs = nachher - vorher;
        TestContext.Out.WriteLine($"Messung Arbeitsspeicher: {vorher / 1024} KiB -> {nachher / 1024} KiB.");
        Assert.That(zuwachs, Is.LessThan(Zuwachsgrenze), $"Zuwachs {zuwachs / 1024} KiB über 20 000 unbekannte Werte");
        Assert.That(Bauzeilen(), Has.Length.EqualTo(1));
        Assert.That(instanz.Konsolenprotokoll().Count(zeile => zeile.Ereignis == "anfrage.abgewiesen"), Is.GreaterThan(0), "Positivkontrolle: die Abweisungen laufen");
    }

    private const long Zuwachsgrenze = 4L * 1024 * 1024;

    private long Arbeitsspeicher()
    {
        using var prozess = Process.GetProcessById(instanz.ProzessId);
        return prozess.WorkingSet64;
    }

    private async Task SendeVieleWerteAsync(string name, int anzahl, int anfang)
    {
        using var begrenzer = new SemaphoreSlim(8);
        var aufgaben = Enumerable.Range(anfang, anzahl).Select(async nummer =>
        {
            await begrenzer.WaitAsync();
            try
            {
                var wert = nummer.ToString("D8", System.Globalization.CultureInfo.InvariantCulture).PadRight(250, 'x');
                var antwort = await _api.ListeAsync($"?{name}={wert}");
                Assert.That(antwort.Status, Is.AnyOf(400, 404));
            }
            finally
            {
                begrenzer.Release();
            }
        });
        await Task.WhenAll(aufgaben);
    }

    private async Task<List<string>> SammleFingerabdruckeAsync(string? cookie, string? autorisierung = null, string? host = null,
        IReadOnlyList<KeyValuePair<string, string>>? koepfe = null)
    {
        var abdruecke = new List<string>();
        foreach (var abfrage in Abfragen)
        {
            abdruecke.Add(BeschreibungApi.Fingerabdruck(await _api.ListeAsync(abfrage, cookie, host, autorisierung, koepfe)));
        }

        return abdruecke;
    }

    private static List<KeyValuePair<string, string>> FremdeKoepfe() =>
    [
        new("X-Forwarded-Host", BeschreibungApi.FremderHost), new("X-Forwarded-Proto", "http"), new("X-Forwarded-For", "203.0.113.9"),
        new("Forwarded", "host=evil.example"), new("X-Original-URL", "/api/boards"), new("X-Rewrite-URL", "/api/boards"),
        new("X-HTTP-Method-Override", "POST"), new("Accept", "text/html"), new("Accept-Language", "tr"), new("Range", "bytes=0-10"),
        new("If-None-Match", "*"), new("If-Modified-Since", "Mon, 01 Jan 2024 00:00:00 GMT"), new("Origin", "https://evil.example"),
        new("Referer", "https://evil.example/"), new("User-Agent", "evil")
    ];

    private Testumgebung.Protokollzeile[] Bauzeilen() => instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "api.beschreibung-gebaut").ToArray();

    private List<string> Wegzeilen() => instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "api.endpunkt").Select(zeile => zeile.Roh).ToList();
}
