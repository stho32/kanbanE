using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class SignalApi(Testinstanz instanz)
{
    private const string Pfad = "/api/signale";

    public Task<Apiantwort> ListeAsync(string? cookie) => instanz.SendeAsync(new(HttpMethod.Get, Pfad, Cookie: cookie));

    public Task<Apiantwort> AnlegenAsync(string cookie, string schluessel, string bezeichnung, string farbe) =>
        SendeAsync(false, cookie, schluessel, JsonSerializer.Serialize(new { schluessel, bezeichnung, farbe }));

    public Task<Apiantwort> AendernAsync(string cookie, string schluessel, string bezeichnung, string farbe) =>
        SendeAsync(true, cookie, schluessel, JsonSerializer.Serialize(new { bezeichnung, farbe }));

    public Task<Apiantwort> EntfernenAsync(string cookie, string schluessel) =>
        instanz.SendeAsync(new(HttpMethod.Delete, $"{Pfad}/{schluessel}", Cookie: cookie));

    public Task<Apiantwort> SendeAsync(bool aendern, string cookie, string schluessel, string inhalt,
        string typ = "application/json", bool gestueckelt = false)
    {
        if (aendern)
        {
            return instanz.SendeAsync(new(HttpMethod.Put, $"{Pfad}/{schluessel}", inhalt, typ, cookie, Gestueckelt: gestueckelt));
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
}

internal sealed record Signalzeile(string Schluessel, string Bezeichnung, string Farbe, bool Eingebaut = false);
