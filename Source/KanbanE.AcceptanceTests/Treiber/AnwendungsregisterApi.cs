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
        var wege = await instanz.RufeAsync("/api/endpunkte");
        Assert.That(wege.Status, Is.EqualTo(200));
        using var dokument = JsonDocument.Parse(wege.Inhalt);
        var registerwege = dokument.RootElement.GetProperty("endpunkte").EnumerateArray()
            .Select(weg => (Methode: weg.GetProperty("methode").GetString(), Pfad: weg.GetProperty("pfad").GetString()))
            .Where(weg => weg.Pfad?.StartsWith(Pfad, StringComparison.Ordinal) == true);
        Assert.That(registerwege, Is.EquivalentTo(new[]
        {
            ("GET", Pfad), ("POST", Pfad), ("PUT", Pfad + "/{kuerzel}"), ("DELETE", Pfad + "/{kuerzel}")
        }));
    }

    private static Anwendungszeile LiesZeile(JsonElement zeile) => new(
        zeile.GetProperty("kuerzel").GetString()!,
        zeile.GetProperty("name").GetString()!,
        zeile.GetProperty("repository").GetString());

    private static string Einzelpfad(string kuerzel) => $"{Pfad}/{Uri.EscapeDataString(kuerzel)}";
}

internal sealed record Anwendungszeile(string Kuerzel, string Name, string? Repository);
