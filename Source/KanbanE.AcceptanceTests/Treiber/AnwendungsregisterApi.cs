using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class AnwendungsregisterApi(Testinstanz instanz)
{
    private const string Pfad = "/api/anwendungen";

    public Task<Apiantwort> ListeAsync(string? cookie) =>
        instanz.SendeAsync(new(HttpMethod.Get, Pfad, Cookie: cookie));

    public Task<Apiantwort> LegeAnAsync(string cookie, Anwendungszeile anwendung) =>
        SendeAsync(cookie, null, JsonSerializer.Serialize(new
        {
            kuerzel = anwendung.Kuerzel, name = anwendung.Name, repository = anwendung.Repository
        }));

    public Task<Apiantwort> AendereAsync(string cookie, Anwendungszeile anwendung) =>
        SendeAsync(cookie, anwendung.Kuerzel, JsonSerializer.Serialize(new
        {
            name = anwendung.Name, repository = anwendung.Repository
        }));

    public Task<Apiantwort> EntferneAsync(string cookie, string kuerzel) =>
        instanz.SendeAsync(new(HttpMethod.Delete, Einzelpfad(kuerzel), Cookie: cookie));

    public Task<Apiantwort> LiesKuerzelfolgenAsync(string? cookie, string bisher, string neu, string? autorisierung = null) =>
        instanz.SendeAsync(new(HttpMethod.Get, $"{Einzelpfad(bisher)}/kuerzel-folgen?neu={Uri.EscapeDataString(neu)}",
            Cookie: cookie, Autorisierung: autorisierung));

    public Task<Apiantwort> WechsleKuerzelAsync(string? cookie, string bisher, string neu, string? bestaetigung,
        string? autorisierung = null, bool bestaetigungNurInAbfrage = false)
    {
        var feldNeu = JsonSerializer.Serialize(neu);
        var inhalt = $"{{\"neu\":{feldNeu}}}";
        if (bestaetigung is not null)
        {
            inhalt = $"{{\"neu\":{feldNeu},\"bestaetigt\":{bestaetigung}}}";
        }

        return SendeKuerzelwechselAsync(cookie, bisher, inhalt, autorisierung: autorisierung, bestaetigungNurInAbfrage: bestaetigungNurInAbfrage);
    }

    // Der Stand der Warnung (ETag der Folgenantwort) gehört zur Identität der Anwendung; „If-Match“ bindet die Bestätigung daran.
    public Task<Apiantwort> WechsleKuerzelMitStandAsync(string cookie, string bisher, string neu, string? stand)
    {
        IReadOnlyList<KeyValuePair<string, string>>? koepfe = null;
        if (stand is not null)
        {
            koepfe = [new("If-Match", stand)];
        }

        return instanz.SendeAsync(new(HttpMethod.Put, $"{Einzelpfad(bisher)}/kuerzel", $$"""{"neu":{{JsonSerializer.Serialize(neu)}},"bestaetigt":true}""",
            "application/json", cookie, Zusatzkoepfe: koepfe));
    }

    public static string? LiesStand(Apiantwort antwort) =>
        antwort.Kopfzeilen.Where(zeile => zeile.StartsWith("etag: ", StringComparison.Ordinal)).Select(zeile => zeile["etag: ".Length..]).SingleOrDefault();

    public Task<Apiantwort> SendeKuerzelwechselAsync(string? cookie, string bisher, string inhalt, string typ = "application/json",
        string? autorisierung = null, bool bestaetigungNurInAbfrage = false)
    {
        var ziel = $"{Einzelpfad(bisher)}/kuerzel";
        if (bestaetigungNurInAbfrage)
        {
            ziel += "?bestaetigt=true";
        }

        return instanz.SendeAsync(new(HttpMethod.Put, ziel, inhalt, typ, cookie, Autorisierung: autorisierung));
    }

    public static void ErwartePrivateJsonantwort(Apiantwort antwort)
    {
        Assert.That(antwort.Kopfzeilen, Has.Some.EqualTo("cache-control: no-store").IgnoreCase);
        Assert.That(antwort.Kopfzeilen, Has.Some.StartsWith("content-type: application/json").IgnoreCase);
        Assert.That(antwort.Kopfzeilen, Has.Some.EqualTo("x-content-type-options: nosniff").IgnoreCase);
        Assert.That(antwort.Kopfzeilen, Has.None.StartsWith("access-control-allow-").IgnoreCase);
    }

    public async Task<string> HoleKeyAsync(string cookie)
    {
        var antwort = await new ApiKeyApi(instanz).LegeAnAsync("anwendungsprobe", cookie);
        Assert.That(antwort.Status, Is.EqualTo(201));
        using var koerper = JsonDocument.Parse(antwort.Inhalt);
        return $"Bearer {koerper.RootElement.GetProperty("schluessel").GetString()}";
    }

    public static void PruefeLeereFolgen(Apiantwort antwort)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var folge = JsonDocument.Parse(antwort.Inhalt);
        var zahlen = folge.RootElement.EnumerateObject().ToDictionary(feld => feld.Name, feld => feld.Value.GetInt32());
        Assert.That(zahlen.Keys, Is.EquivalentTo(new[] { "aufgabenMitHerkunft", "aufgabenMitErwaehnung", "infobereicheMitErwaehnung" }));
        Assert.That(zahlen.Values, Is.All.Zero);
    }

    public Task<Apiantwort> SendeAsync(string cookie, string? kuerzel, string inhalt,
        string typ = "application/json", bool gestueckelt = false)
    {
        if (kuerzel is not null)
        {
            return instanz.SendeAsync(new(HttpMethod.Put, Einzelpfad(kuerzel), inhalt, typ, cookie, Gestueckelt: gestueckelt));
        }

        return instanz.SendeAsync(new(HttpMethod.Post, Pfad, inhalt, typ, cookie, Gestueckelt: gestueckelt));
    }

    public async Task<Anwendungszeile[]> LiesAsync(string cookie)
    {
        var antwort = await ListeAsync(cookie);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty("anwendungen").EnumerateArray().Select(LiesZeile).ToArray();
    }

    public static void ErwarteGespeichert(Apiantwort antwort, int status, Anwendungszeile erwartet)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(LiesZeile(dokument.RootElement), Is.EqualTo(erwartet));
    }

    public async Task PruefeVertragAsync(string cookie)
    {
        var antwort = await ListeAsync(cookie);
        Assert.That(antwort.Kopfzeilen, Has.Some.EqualTo("cache-control: no-cache").IgnoreCase);
        var registerwege = await LiesRegisterwegeAsync();
        Assert.That(registerwege, Is.EquivalentTo(new[]
        {
            ("GET", Pfad), ("POST", Pfad), ("GET", Pfad + "/{kuerzel}"), ("PUT", Pfad + "/{kuerzel}"), ("DELETE", Pfad + "/{kuerzel}"),
            ("PUT", Pfad + "/{kuerzel}/remotes"), ("GET", Pfad + "/{kuerzel}/kuerzel-folgen"), ("PUT", Pfad + "/{kuerzel}/kuerzel")
        }));
    }

    public async Task ErwarteAbgeloestesKuerzelAnAllenEinzelwegenAsync(string cookie, string alt, string aktuell)
    {
        const string einzelweg = Pfad + "/{kuerzel}";
        (string Methode, string? Pfad, Func<string, Task<Apiantwort>> Rufe, int Erfolg, string Aktuell)[] wege =
        [
            ("GET", einzelweg + "/kuerzel-folgen", kuerzel => LiesKuerzelfolgenAsync(cookie, kuerzel, "ky"), 200, aktuell),
            ("PUT", einzelweg, kuerzel => AendereAsync(cookie, new(kuerzel, "Aktueller Name", null)), 200, aktuell),
            ("PUT", einzelweg + "/kuerzel", kuerzel => WechsleKuerzelAsync(cookie, kuerzel, "ky", "true"), 200, aktuell),
            ("GET", einzelweg, kuerzel => instanz.SendeAsync(new(HttpMethod.Get, Einzelpfad(kuerzel), Cookie: cookie)), 200, "ky"),
            ("PUT", einzelweg + "/remotes", kuerzel => instanz.SendeAsync(new(HttpMethod.Put, Einzelpfad(kuerzel) + "/remotes",
                """{"remotes":[]}""", "application/json", cookie)), 200, "ky"),
            ("DELETE", einzelweg, kuerzel => EntferneAsync(cookie, kuerzel), 204, "ky")
        ];
        var registerwege = await LiesRegisterwegeAsync();
        var einzelwege = registerwege.Where(weg => weg.Pfad?.StartsWith(einzelweg, StringComparison.Ordinal) == true);
        Assert.That(einzelwege, Is.EquivalentTo(wege.Select(weg => (weg.Methode, weg.Pfad))));

        foreach (var weg in wege)
        {
            var abgeloest = await weg.Rufe(alt);
            var unbekannt = await weg.Rufe("zz");
            var kontrolle = await weg.Rufe(weg.Aktuell);
            Assert.That((abgeloest.Status, abgeloest.Inhalt), Is.EqualTo((404, """{"fehler":"anwendung.unbekannt"}""")), weg.Pfad);
            Assert.That((abgeloest.Status, abgeloest.Inhalt), Is.EqualTo((unbekannt.Status, unbekannt.Inhalt)), weg.Pfad);
            Assert.That(kontrolle.Status, Is.EqualTo(weg.Erfolg), weg.Pfad);
        }
    }

    private async Task<(string? Methode, string? Pfad)[]> LiesRegisterwegeAsync()
    {
        var wege = await instanz.RufeAsync("/api/endpunkte");
        Assert.That(wege.Status, Is.EqualTo(200));
        using var dokument = JsonDocument.Parse(wege.Inhalt);
        var alle = dokument.RootElement.GetProperty("endpunkte").EnumerateArray()
            .Select(weg => (Methode: weg.GetProperty("methode").GetString(), Pfad: weg.GetProperty("pfad").GetString()));
        return alle.Where(weg => weg.Pfad?.StartsWith(Pfad, StringComparison.Ordinal) == true).ToArray();
    }

    private static Anwendungszeile LiesZeile(JsonElement zeile) => new(
        zeile.GetProperty("kuerzel").GetString()!,
        zeile.GetProperty("name").GetString()!,
        zeile.GetProperty("repository").GetString());

    private static string Einzelpfad(string kuerzel) => $"{Pfad}/{Uri.EscapeDataString(kuerzel)}";
}

internal sealed record Anwendungszeile(string Kuerzel, string Name, string? Repository);
