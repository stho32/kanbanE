using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;

namespace KanbanE.AcceptanceTests.Treiber;

// Treiber der Passwortpflicht über die REST-API (R00039): kennt als einziger Pfade, Statuscodes und Felder.
internal sealed class PasswortpflichtApi(Testinstanz instanz)
{
    public const string Fehlercode = "passwort.wechsel-erforderlich";
    public const string Wer = "/api/wer";
    public const string Passwortweg = "/api/wer/passwort";
    private const string Json = "application/json";

    public async Task<string> MeldeAnAsync(string anmeldename, string passwort)
    {
        var antwort = await AnmeldungAsync(anmeldename, passwort);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        return SuperadminFestlegen.SitzungscookieAus(antwort) ?? throw new InvalidOperationException("Die Anmeldung setzte kein Cookie.");
    }

    public Task<Apiantwort> AnmeldungAsync(string anmeldename, string passwort) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/sitzung", JsonSerializer.Serialize(new { anmeldename, passwort }), Json));

    public async Task PruefeAnmeldungMitWechselpflichtAsync(string anmeldename, string passwort)
    {
        var cookie = await MeldeAnAsync(anmeldename, passwort);
        var antwort = await WerAsync(cookie);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        Assert.That(MussPasswortAendern(antwort), Is.True);
    }

    // Baustein „meldet sich an und ersetzt das vergebene Passwort“ (B0439): die Sitzung bleibt nach dem Wechsel gültig.
    public async Task<string> MeldeAnUndErsetzeDasVergebenePasswortAsync(string anmeldename, string vergebenes, string eigenes)
    {
        var cookie = await MeldeAnAsync(anmeldename, vergebenes);
        var gewechselt = await WechselAsync(cookie, vergebenes, eigenes);
        Assert.That(gewechselt.Status, Is.EqualTo(204), gewechselt.Inhalt);
        return cookie;
    }

    public Task<Apiantwort> WerAsync(string? cookie, string? autorisierung = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, Wer, Cookie: cookie, Autorisierung: autorisierung));

    public Task<Apiantwort> WerAsyncUeber(string pfad, string? cookie) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, pfad, Cookie: cookie));

    public Task<Apiantwort> WechselAsync(string? cookie, string bisheriges, string neues, string? autorisierung = null) =>
        SendeKoerperAsync("PUT", Passwortweg, JsonSerializer.Serialize(new { bisheriges, neues }), cookie, autorisierung);

    public Task<Apiantwort> SendeKoerperAsync(string methode, string pfad, string inhalt, string? cookie, string? autorisierung = null,
        string typ = Json, bool gestueckelt = false) =>
        instanz.SendeAsync(new Apianfrage(new HttpMethod(methode), pfad, inhalt, typ, cookie, Gestueckelt: gestueckelt,
            Autorisierung: autorisierung));

    public Task<Apiantwort> RufeAsync(string methode, string pfad, string? cookie, string? autorisierung = null,
        IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null)
    {
        var httpMethode = methode == "*" ? HttpMethod.Get : new HttpMethod(methode);
        var mitKoerper = httpMethode != HttpMethod.Get && httpMethode != HttpMethod.Head && httpMethode != HttpMethod.Delete
            && httpMethode != HttpMethod.Options;
        return instanz.SendeAsync(new Apianfrage(httpMethode, pfad, mitKoerper ? "{}" : null, mitKoerper ? Json : null, cookie,
            Autorisierung: autorisierung, AbbruchNachMillisekunden: 10_000, Zusatzkoepfe: zusatzkoepfe));
    }

    public static bool IstPflichtsperre(Apiantwort antwort) =>
        antwort.Status == 403 && antwort.Inhalt.Length > 0 && antwort.Inhalt.TrimStart().StartsWith('{')
        && Fehler(antwort) == Fehlercode;

    public static string? Fehler(Apiantwort antwort)
    {
        if (antwort.Inhalt.Length == 0 || !antwort.Inhalt.TrimStart().StartsWith('{'))
        {
            return null;
        }

        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.TryGetProperty("fehler", out var fehler) ? fehler.GetString() : null;
    }

    public static void PruefeGesperrt(Apiantwort antwort, string wofuer)
    {
        Assert.That(antwort.Status, Is.EqualTo(403), $"{wofuer}: {antwort.Inhalt}");
        Assert.That(Fehler(antwort), Is.EqualTo(Fehlercode), wofuer);
        Assert.That(antwort.Kopfzeilen, Has.Some.StartWith("cache-control: no-store"), wofuer);
        Assert.That(antwort.Kopfzeilen, Has.None.StartWith("content-type: text/event-stream"), wofuer);
        Assert.That(antwort.GesetzteCookies, Is.Empty, wofuer);
    }

    public static bool? MussPasswortAendern(Apiantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var hatFeld = dokument.RootElement.TryGetProperty("mussPasswortAendern", out var feld);
        if (!hatFeld)
        {
            return null;
        }

        return feld.ValueKind switch
        {
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => throw new AssertionException($"mussPasswortAendern ist kein Wahrheitswert: {feld.GetRawText()}")
        };
    }
}
