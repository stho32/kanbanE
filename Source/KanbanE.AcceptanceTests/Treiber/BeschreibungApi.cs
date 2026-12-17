using System.Collections.Immutable;
using System.Text.Json;
using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Testsprache;
using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class BeschreibungApi(Testinstanz instanz)
{
    public const string FremderHost = "evil.example";
    public const string Json = "application/json";
    public const string Html = "text/html; charset=utf-8";
    public const string SuperadminPasswort = "korrekt-pferd-42";
    public const string Einrichtungsweg = "/api/einrichtung/superadmin";
    public const string Ablageweg = "/api/einrichtung/ablage";
    public const string Boardanlageweg = "/api/boards";
    public const string Boardkopierweg = "/api/boards/{slug}/kopien";
    public const string Archivierungsweg = "/api/boards/{slug}/archivierung";
    public const string Archivliste = "/api/archivierte-boards";
    public const string Boarduebersicht = "/api/board-uebersicht";
    public const string Spaltenweg = "/api/boards/{slug}/spalten";
    public const string Spaltennameweg = Spaltenweg + "/{id}/name";
    public const string Spaltenstelleweg = Spaltenweg + "/{id}/stelle";
    public const string Spalteneinstellungenweg = Spaltenweg + "/{id}/einstellungen";
    public const string Spaltenentfernenweg = Spaltenweg + "/{id}";
    public const string Klassenquelleweg = "/api/boards/{slug}/klassenquelle";
    public const string Klassenweg = "/api/boards/{slug}/klassen";
    public const string Klasseneinzelweg = Klassenweg + "/{schluessel}";
    public const string Berichtsbasisweg = "/api/boards/{slug}/berichtsbasis";
    public const string Transkriptweg = "/api/boards/{slug}/transkripte";
    public const string Feverweg = "/api/boards/{slug}/fever";
    public const string Spaltenwechselweg = "/api/boards/{slug}/spaltenwechsel";
    public const string Reservierungenweg = "/api/boards/{slug}/reservierungen";
    public const string Rechnenabweg = "/api/boards/{slug}/rechnen-ab";
    public const string Erledigtheisstweg = "/api/boards/{slug}/erledigt-heisst";
    public const string Termineweg = "/api/boards/{slug}/termine";
    public const string Termineinzelweg = Termineweg + "/{id}";
    public const string Anwendungsbindungsweg = "/api/boards/{slug}/anwendungen/{kuerzel}";
    public const string Boardloeschweg = "/api/boards/{slug}";
    public const string Loeschfolgenweg = Boardloeschweg + "/loeschfolgen";
    public const string Sitzungsweg = "/api/sitzung";
    public const string Benutzerweg = "/api/benutzer";
    public const string Personenweg = "/api/personen";
    public const string Aufgabenweg = "/api/aufgaben";
    public const string Passwortweg = "/api/wer/passwort";
    public const string Bewegungsroute = "/api/boards/{slug}/bewegen";
    public const string Kommentarweg = "/api/aufgaben/{guid}/kommentare";

    // Die eine Ausnahmeliste (ADR-0080 „Durchsetzung“, Angriffsmatrix I0241 F2): genau diese drei Wege lesen das Feld `zeitpunkt`; jeder andere Weg
    // mit Körper weist es ab. Abtastung, Beschreibungstest und Positivproben lesen diese Liste, nie eine eigene Zahl.
    public static readonly ImmutableArray<(string Methode, string Pfad)> WegeMitNachtrag =
    [
        ("POST", Aufgabenweg), ("POST", Bewegungsroute), ("POST", Kommentarweg)
    ];
    public const string Infoweg = "/api/boards/{slug}/info";
    public const string Boardtitelweg = "/api/boards/{slug}/titel";
    public const string Stromweg = "/api/ereignisse";
    public const string Seitenweg = "/api/boards/{slug}/spalten/{id}/karten";
    private static readonly ImmutableArray<string> Sichten = ["/api/openapi.json", "/api/endpunkte", "/api"];

    public async Task<Apiantwort> SichtAsync(int index, string? host = null)
    {
        var pfad = Sichten[index];
        var antwort = await instanz.SendeAsync(new Apianfrage(HttpMethod.Get, pfad, Host: host, Accept: Json, KoerperbytesLesen: true));
        Assert.That(antwort.Status, Is.EqualTo(200), $"GET {pfad}: {antwort.Inhalt}");
        Assert.That(antwort.Kopfzeilen, Does.Contain("cache-control: no-store"), pfad);
        Assert.That(antwort.Kopfzeilen, Does.Contain("x-content-type-options: nosniff"), pfad);
        return antwort;
    }

    public async Task<JsonElement> DokumentAsync() => LiesJson(await SichtAsync(0));

    public async Task<JsonElement> WeglisteWurzelAsync() => LiesJson(await SichtAsync(1));

    public Task<Apiantwort> ListeAsync(string abfrage = "", string? cookie = null, string? host = null, string? autorisierung = null,
        IReadOnlyList<KeyValuePair<string, string>>? koepfe = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, Endpunktgrenzen.Pfad + abfrage, Cookie: cookie, Host: host, Autorisierung: autorisierung,
            KoerperbytesLesen: true, Zusatzkoepfe: koepfe));

    public Task<Rohantwort> ListeRohAsync(string abfrage) =>
        instanz.SendeRohMitMethodeAsync("GET", Endpunktgrenzen.Pfad + abfrage, [], null);

    public async Task<JsonElement> VollformWurzelAsync()
    {
        var antwort = await ListeAsync(Endpunktgrenzen.Voll);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        return LiesJson(antwort);
    }

    public async Task<JsonElement> WeglisteAsync() => (await WeglisteWurzelAsync()).GetProperty("endpunkte");

    public async Task<string> RichteEinAsync()
    {
        var (cookie, _) = await EingerichteteInstanz.RichteEinAsync(instanz);
        return cookie;
    }

    public string NeuerAblageordner() => instanz.NeuerAblageordner();

    public async Task PruefeAnmeldegrenzeAsync(bool einrichtungOffen)
    {
        var antwort = await instanz.RufeAsync(Boardanlageweg);
        if (einrichtungOffen)
        {
            Assert.That(antwort.Status, Is.EqualTo(409));
            Assert.That(LiesJson(antwort).GetProperty("fehler").GetString(), Is.EqualTo("einrichtung.offen"));
            return;
        }

        Assert.That(antwort.Status, Is.EqualTo(401));
        Assert.That(LiesJson(antwort).GetProperty("fehler").GetString(), Is.EqualTo("anmeldung.erforderlich"));
    }

    public Task<Apiantwort> SendeJsonAsync(string methode, string pfad, string koerper, string? cookie = null) =>
        instanz.SendeAsync(new Apianfrage(new HttpMethod(methode), pfad, koerper, Json, Cookie: cookie));

    public Task<Apiantwort> SendeBytesAsync(string methode, string pfad, byte[] koerper, string? cookie = null) =>
        instanz.SendeAsync(new Apianfrage(new HttpMethod(methode), pfad, Inhaltstyp: Json, Cookie: cookie, Inhaltsbytes: koerper));

    public Task<Apiantwort> LiesMitSitzungAsync(string pfad, string? cookie) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, pfad, Cookie: cookie));

    public static void PruefeUngueltig(Apiantwort antwort, string weg) =>
        Assert.That(antwort.Status, Is.EqualTo(400), $"{weg}: {antwort.Inhalt}");

    public static void PruefeVollstaendigenKoerper(Apiantwort antwort, string weg) =>
        Assert.That(antwort.Status, Is.InRange(200, 299), $"{weg}: {antwort.Inhalt}");

    // Status, die drei Kopfzeilen, die für jeden Aufrufer gleich sein müssen, und die Körperbytes.
    public static string Fingerabdruck(Apiantwort antwort) =>
        Fingerabdruck(antwort.Status, antwort.Kopfzeilen, antwort.Koerperbytes.ToArray());

    public static string Fingerabdruck(Rohantwort antwort) => Fingerabdruck(antwort.Status, antwort.Kopfzeilen, antwort.Koerper);

    private static string Fingerabdruck(int status, IEnumerable<string> kopfzeilen, byte[] koerper)
    {
        string[] massgeblich = ["content-type:", "cache-control:", "x-content-type-options:"];
        var koepfe = kopfzeilen.Where(zeile => massgeblich.Any(kopf => zeile.StartsWith(kopf, StringComparison.Ordinal)));
        return $"{status}|{string.Join('|', koepfe)}|{Convert.ToBase64String(koerper)}";
    }

    public static JsonElement LiesJson(Apiantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.Clone();
    }

    public static string OhneRoutenbedingung(string pfad) => Regex.Replace(pfad, @":[^{}]+(?=\})", "");

    public static string Bewegungsweg(string slug) => Bewegungsroute.Replace("{slug}", slug, StringComparison.Ordinal);

    public static bool BeiOffenerEinrichtungFrei(string methode, string pfad) =>
        (methode == "GET" && (pfad == "/api/instanz" || pfad == StammzertifikatTreiber.Abrufpfad || Sichten.Contains(pfad, StringComparer.Ordinal)))
        || (methode == "POST" && pfad == Einrichtungsweg);

    public static void PruefeInhaltstyp(Apiantwort antwort, string typ) =>
        Assert.That(antwort.Kopfzeilen, Does.Contain($"content-type: {typ}"));

    public static IEnumerable<(string Methode, string Pfad)> Seitenwege(Apiantwort seite)
    {
        foreach (Match tabelle in Regex.Matches(seite.Inhalt, @"<h2[^>]*>(?<pfad>[^<]+)</h2>\s*<table>.*?</table>", RegexOptions.Singleline))
        {
            var pfad = System.Net.WebUtility.HtmlDecode(tabelle.Groups["pfad"].Value);
            foreach (Match zeile in Regex.Matches(tabelle.Value, """<tr><th scope="row">(?<methode>[A-Z]+)</th>"""))
            {
                yield return (zeile.Groups["methode"].Value, pfad);
            }
        }
    }

    public static void PruefeLokaleSeite(Apiantwort seite)
    {
        const string csp = "default-src 'none'; style-src 'self'; font-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";
        PruefeInhaltstyp(seite, Html);
        Assert.That(seite.Kopfzeilen, Does.Contain($"content-security-policy: {csp}"));
        Assert.That(seite.Inhalt, Does.Not.Match(@"(?i)<script\b|https?://"));
        foreach (Match attribut in Regex.Matches(seite.Inhalt, """(?i)\b(?:src|href)\s*=\s*["'](?<ziel>[^"']+)["']"""))
        {
            var ziel = attribut.Groups["ziel"].Value;
            var istLokal = ziel.StartsWith('#') || (ziel.StartsWith('/') && !ziel.StartsWith("//", StringComparison.Ordinal));
            Assert.That(istLokal, Is.True, ziel);
        }

        Assert.That(seite.Inhalt, Does.Contain("<th scope=\"col\">Antworten</th>"));
    }
}
