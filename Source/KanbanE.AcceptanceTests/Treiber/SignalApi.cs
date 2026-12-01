using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class SignalApi(Testinstanz instanz)
{
    public const string Pfad = "/api/signale";
    public const string Einzelpfad = Pfad + "/{schluessel}";

    public static string Einzelweg(string schluessel) => $"{Pfad}/{schluessel}";

    public Task<Apiantwort> ListeAsync(string? cookie) => instanz.SendeAsync(new(HttpMethod.Get, Pfad, Cookie: cookie));

    public Task<Apiantwort> AnlegenAsync(string cookie, string schluessel, string bezeichnung, string farbe) =>
        SendeAsync(false, cookie, schluessel, JsonSerializer.Serialize(new { schluessel, bezeichnung, farbe }));

    public Task<Apiantwort> AendernAsync(string cookie, string schluessel, string bezeichnung, string farbe) =>
        SendeAsync(true, cookie, schluessel, JsonSerializer.Serialize(new { bezeichnung, farbe }));

    public Task<Apiantwort> EntfernenAsync(string cookie, string schluessel) =>
        instanz.SendeAsync(new(HttpMethod.Delete, Einzelweg(schluessel), Cookie: cookie));

    public Task<Apiantwort> SendeAsync(bool aendern, string cookie, string schluessel, string inhalt,
        string typ = "application/json", bool gestueckelt = false)
    {
        if (aendern)
        {
            return instanz.SendeAsync(new(HttpMethod.Put, Einzelweg(schluessel), inhalt, typ, cookie, Gestueckelt: gestueckelt));
        }

        return instanz.SendeAsync(new(HttpMethod.Post, Pfad, inhalt, typ, cookie, Gestueckelt: gestueckelt));
    }

    public static Signalzeile[] LiesZeilen(Apiantwort antwort)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty("signale").EnumerateArray().Select(zeile => new Signalzeile(
            zeile.GetProperty("schluessel").GetString()!, zeile.GetProperty("bezeichnung").GetString()!,
            zeile.GetProperty("farbe").GetString()!, zeile.GetProperty("eingebaut").GetBoolean())).ToArray();
    }

    public async Task PruefeVertragAsync(string cookie)
    {
        var lesen = await ListeAsync(cookie);
        Assert.That(lesen.Status, Is.EqualTo(200), lesen.Inhalt);
        Assert.That(lesen.Kopfzeilen, Has.Some.EqualTo("cache-control: no-cache").IgnoreCase);
        var wege = await instanz.RufeAsync("/api/endpunkte");
        Assert.That(wege.Status, Is.EqualTo(200), wege.Inhalt);
        using var dokument = JsonDocument.Parse(wege.Inhalt);
        var signalwege = dokument.RootElement.GetProperty("endpunkte").EnumerateArray()
            .Select(weg => (Methode: weg.GetProperty("methode").GetString(), Pfad: weg.GetProperty("pfad").GetString()))
            .Where(weg => weg.Pfad!.StartsWith(Pfad, StringComparison.Ordinal));
        Assert.That(signalwege, Is.EquivalentTo(new[]
        {
            ("GET", Pfad), ("POST", Pfad), ("PUT", Einzelpfad), ("DELETE", Einzelpfad)
        }));
    }
}

internal sealed record Signalzeile(string Schluessel, string Bezeichnung, string Farbe, bool Eingebaut = false);
