using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class KlassenApi(Testinstanz instanz)
{
    public const string Pfad = "/api/klassen";
    public const string Einzelroute = Pfad + "/{schluessel}";

    public Task<Apiantwort> ListeAsync(string? cookie) =>
        instanz.SendeAsync(new(HttpMethod.Get, Pfad, Cookie: cookie));

    public Task<Apiantwort> LegeAnAsync(string cookie, Klassenzeile klasse) =>
        SendeAsync(cookie, null, JsonSerializer.Serialize(new
        {
            schluessel = klasse.Schluessel, bezeichnung = klasse.Bezeichnung, farbe = klasse.Farbe
        }));

    public Task<Apiantwort> AendereAsync(string cookie, Klassenzeile klasse) =>
        SendeAsync(cookie, klasse.Schluessel, JsonSerializer.Serialize(new
        {
            bezeichnung = klasse.Bezeichnung, farbe = klasse.Farbe
        }));

    public Task<Apiantwort> EntferneAsync(string cookie, string schluessel) =>
        instanz.SendeAsync(new(HttpMethod.Delete, Einzelpfad(schluessel), Cookie: cookie));

    public Task<Apiantwort> SendeAsync(string cookie, string? schluessel, string inhalt,
        string typ = "application/json", bool gestueckelt = false)
    {
        if (schluessel is not null)
        {
            return instanz.SendeAsync(new(HttpMethod.Put, Einzelpfad(schluessel), inhalt, typ, cookie, Gestueckelt: gestueckelt));
        }

        return instanz.SendeAsync(new(HttpMethod.Post, Pfad, inhalt, typ, cookie, Gestueckelt: gestueckelt));
    }

    public async Task LegeBoardsAnAsync(string cookie)
    {
        var boards = new BoardApi(instanz);
        Assert.That((await boards.LegeAnAsync("Entwicklung", cookie)).Status, Is.EqualTo(201));
        Assert.That((await boards.LegeAnAsync("Betrieb", cookie)).Status, Is.EqualTo(201));
    }

    public async Task PruefeBoardsAsync(string cookie, Klassenzeile[] erwartet)
    {
        var boards = new BoardApi(instanz);
        foreach (var slug in new[] { "entwicklung", "betrieb" })
        {
            Assert.That(LiesZeilen(await boards.LiesAsync(slug, cookie)), Is.EqualTo(erwartet), slug);
        }
    }

    public static Klassenzeile[] LiesZeilen(Apiantwort antwort)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var hatKlassen = dokument.RootElement.TryGetProperty("klassen", out var klassen);
        Assert.That(hatKlassen, Is.True, "Die Antwort enthält eine Klassenliste.");
        return klassen.EnumerateArray().Select(zeile => new Klassenzeile(
            zeile.GetProperty("schluessel").GetString()!,
            zeile.GetProperty("bezeichnung").GetString()!,
            zeile.GetProperty("farbe").GetString()!)).ToArray();
    }

    public async Task PruefeVertragAsync(string cookie)
    {
        var antwort = await ListeAsync(cookie);
        Assert.That(antwort.Status, Is.EqualTo(200));
        Assert.That(antwort.Kopfzeilen, Has.Some.EqualTo("cache-control: no-cache").IgnoreCase);
        var wege = await instanz.RufeAsync("/api/endpunkte");
        Assert.That(wege.Status, Is.EqualTo(200));
        using var dokument = JsonDocument.Parse(wege.Inhalt);
        var klassenwege = dokument.RootElement.GetProperty("endpunkte").EnumerateArray()
            .Select(weg => (Methode: weg.GetProperty("methode").GetString(), Pfad: weg.GetProperty("pfad").GetString()))
            .Where(weg => weg.Pfad!.StartsWith(Pfad, StringComparison.Ordinal));
        Assert.That(klassenwege, Is.EquivalentTo(new[]
        {
            ("GET", Pfad), ("POST", Pfad), ("PUT", Pfad + "/{schluessel}"), ("DELETE", Pfad + "/{schluessel}")
        }));
    }

    private static string Einzelpfad(string schluessel) => $"{Pfad}/{Uri.EscapeDataString(schluessel)}";
}

internal sealed record Klassenzeile(string Schluessel, string Bezeichnung, string Farbe);
