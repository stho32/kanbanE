using System.Text;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

// Die eingerichtete Instanz der Karte #195 (R00066): mi mit Sitzung und Key, Board „Entwicklung“ (mi Administrator),
// Board „Personal“ (ohne Recht für mi), Superadmin. Die Prüfungen sprechen die Antwort des Fangwegs wörtlich.
internal sealed partial class FalscheMethode : IAsyncDisposable
{
    public const string Json = "application/json";
    public const string Alle = "?q=e&proSeite=100";
    public const string Unbekannt = "{\"fehler\":\"weg.unbekannt\"}";
    public const string NichtErlaubt = "{\"fehler\":\"methode.nicht-erlaubt\"}";
    public const string Ausweis = "{\"fehler\":\"anmeldung.erforderlich\"}";
    public const string FremdeHerkunft = "https://boese.example";
    public const string Sitzungskopf = "anmeldung.sitzung-erforderlich";

    public static readonly IReadOnlyList<string> AlleMethoden = ["GET", "HEAD", "POST", "PUT", "PATCH", "DELETE", "OPTIONS"];

    private readonly AufgabeAnlegen _welt;
    private readonly string _schluessel;

    private FalscheMethode(AufgabeAnlegen welt, string schluessel)
    {
        _welt = welt;
        _schluessel = schluessel;
    }

    public Testinstanz Instanz => _welt.Instanz;

    public string Superadmin => _welt.Superadmin;

    public string Datenbankverbindung => _welt.Testdatenbank;

    public string Bearer => $"Bearer {_schluessel}";

    public static async Task<FalscheMethode> GegebenDieEingerichteteInstanzAsync(string logStufe = "Information")
    {
        var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync(logStufe);
        try
        {
            var personal = await new BoardApi(welt.Instanz).LegeAnAsync("Personal", welt.Superadmin);
            Assert.That(personal.Status, Is.EqualTo(201), personal.Inhalt);
            var key = await new ApiKeyApi(welt.Instanz).LegeAnAsync("factory", await welt.MiAsync());
            Assert.That(key.Status, Is.EqualTo(201), key.Inhalt);
            return new FalscheMethode(welt, BenutzerAnlegen.TextfeldAus(key, "schluessel"));
        }
        catch
        {
            await welt.DisposeAsync();
            throw;
        }
    }

    // Jede Anmeldung ist eine frische Sitzung: ein Weg, der abmeldet, nimmt den anderen Aufrufen nichts weg.
    public Task<string> MiAsync() => _welt.MiAsync();

    public Task<Apiantwort> RufeAsync(string methode, string pfad, string? cookie = null, string? autorisierung = null,
        string? inhalt = null, string? herkunft = null, IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null)
    {
        var typ = inhalt is null ? null : Json;
        return Instanz.SendeAsync(new Apianfrage(new HttpMethod(methode), pfad, inhalt, typ, cookie, herkunft,
            Autorisierung: autorisierung, KoerperbytesLesen: true, Zusatzkoepfe: zusatzkoepfe));
    }

    public Task<Rohantwort> RufeRohAsync(string methode, string ziel, string? cookie = null, string? autorisierung = null,
        string? rumpf = null, params string[] weitereKopfzeilen)
    {
        var kopfzeilen = new List<string>(weitereKopfzeilen);
        if (cookie is not null)
        {
            kopfzeilen.Add($"Cookie: {cookie}");
        }
        if (autorisierung is not null)
        {
            kopfzeilen.Add($"Authorization: {autorisierung}");
        }

        return Instanz.SendeRohMitMethodeAsync(methode, ziel, kopfzeilen, rumpf);
    }

    public static string Fehlercode(Apiantwort antwort) => BenutzerAnlegen.FehlercodeAus(antwort);

    public static string AllowVon(Apiantwort antwort)
    {
        var zeile = antwort.Kopfzeilen.SingleOrDefault(kopf => kopf.StartsWith("allow:", StringComparison.Ordinal));
        return zeile?["allow:".Length..].Trim() ?? "";
    }

    public static string AllowVon(Rohantwort antwort)
    {
        var zeile = antwort.Kopfzeilen.SingleOrDefault(kopf => kopf.StartsWith("allow:", StringComparison.Ordinal));
        return zeile?["allow:".Length..].Trim().ToUpperInvariant() ?? "";
    }

    public static string Allow(params string[] methoden) => string.Join(", ", methoden);

    public static void Pruefe405(Apiantwort antwort, string allow, string wofuer)
    {
        Assert.That(antwort.Status, Is.EqualTo(405), wofuer + " " + antwort.Inhalt);
        Assert.That(AllowVon(antwort), Is.EqualTo(allow), wofuer);
        Assert.That(antwort.Inhalt, Is.EqualTo(NichtErlaubt), wofuer);
        Assert.That(antwort.GesetzteCookies, Is.Empty, wofuer);
    }

    public static void Pruefe405OhneKoerper(Apiantwort antwort, string allow, string wofuer)
    {
        Assert.That(antwort.Status, Is.EqualTo(405), wofuer);
        Assert.That(AllowVon(antwort), Is.EqualTo(allow), wofuer);
        Assert.That(antwort.Inhalt, Is.Empty, wofuer);
    }

    public static void Pruefe404(Apiantwort antwort, string wofuer)
    {
        Assert.That(antwort.Status, Is.EqualTo(404), wofuer + " " + antwort.Inhalt);
        Assert.That(antwort.Inhalt, Is.EqualTo(Unbekannt), wofuer);
        Assert.That(AllowVon(antwort), Is.Empty, wofuer);
        Assert.That(antwort.GesetzteCookies, Is.Empty, wofuer);
    }

    public static void Pruefe405(Rohantwort antwort, string allow, string wofuer)
    {
        Assert.That(antwort.Status, Is.EqualTo(405), wofuer);
        Assert.That(AllowVon(antwort), Is.EqualTo(allow), wofuer);
        Assert.That(Encoding.UTF8.GetString(antwort.Koerper), Is.EqualTo(NichtErlaubt), wofuer);
        Assert.That(antwort.SetztCookie, Is.False, wofuer);
    }

    public static void Pruefe404(Rohantwort antwort, string wofuer)
    {
        Assert.That(antwort.Status, Is.EqualTo(404), wofuer);
        Assert.That(Encoding.UTF8.GetString(antwort.Koerper), Is.EqualTo(Unbekannt), wofuer);
        Assert.That(AllowVon(antwort), Is.Empty, wofuer);
        Assert.That(antwort.SetztCookie, Is.False, wofuer);
    }

    public static void PruefeAbgewiesen(Apiantwort antwort, int status, string fehler, string wofuer)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), wofuer + " " + antwort.Inhalt);
        Assert.That(antwort.Inhalt, Is.EqualTo($"{{\"fehler\":\"{fehler}\"}}"), wofuer);
        Assert.That(AllowVon(antwort), Is.Empty, wofuer);
        Assert.That(antwort.GesetzteCookies, Is.Empty, wofuer);
    }

    public static string Fehler(Rohantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Koerper);
        return dokument.RootElement.GetProperty("fehler").GetString() ?? "";
    }

    public IReadOnlyList<Protokollzeile> Wege() =>
        Instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "api.endpunkt").ToArray();

    // Zehn Ströme von mi sind offen, der elfte wird verweigert (503 strom.zu-viele).
    public Task<Apiantwort> VersucheDenElftenStromAsync(string cookie) => HalteStroemeAsync(cookie, 10);

    private async Task<Apiantwort> HalteStroemeAsync(string cookie, int offeneStroeme)
    {
        var keinStromMehrZuHalten = offeneStroeme == 0;
        if (keinStromMehrZuHalten)
        {
            return await _welt.WennStromVerweigertWirdAsync(cookie);
        }

        Apiantwort? antwort = null;
        await _welt.WennInfoereignisseGelesenWerdenAsync(cookie, async _ => antwort = await HalteStroemeAsync(cookie, offeneStroeme - 1));
        return antwort!;
    }

    public async ValueTask DisposeAsync()
    {
        await _welt.DisposeAsync();
    }
}
