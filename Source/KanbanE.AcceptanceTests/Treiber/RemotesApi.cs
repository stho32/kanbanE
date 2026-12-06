using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

// Treiber der Wege unter /api/git-remotes (R00056): Pfade, Methoden und JSON-Felder stehen nur hier, nie in den Testfällen.
internal sealed class RemotesApi(Testinstanz instanz)
{
    public const string Pfad = "/api/git-remotes";
    private const string Json = "application/json";

    public Task<Apiantwort> ListeAsync(string? cookie, string? autorisierung = null) =>
        instanz.SendeAsync(new(HttpMethod.Get, Pfad, Cookie: cookie, Autorisierung: autorisierung));

    public Task<Apiantwort> LegeAnAsync(string? cookie, Remotezeile remote, string? autorisierung = null) =>
        instanz.SendeAsync(new(HttpMethod.Post, Pfad, Koerper(remote), Json, cookie, Autorisierung: autorisierung));

    public Task<Apiantwort> AendereAsync(string? cookie, string bisher, Remotezeile remote, string? autorisierung = null) =>
        instanz.SendeAsync(new(HttpMethod.Put, Einzelpfad(bisher), Koerper(remote), Json, cookie, Autorisierung: autorisierung));

    public Task<Apiantwort> EntferneAsync(string? cookie, string kuerzel, string? autorisierung = null) =>
        instanz.SendeAsync(new(HttpMethod.Delete, Einzelpfad(kuerzel), Cookie: cookie, Autorisierung: autorisierung));

    // Für Körper, die der Treiber nicht selbst bildet: Größe, Typ, doppelte oder falsche Felder.
    public Task<Apiantwort> SendeAsync(string? cookie, string? kuerzel, string inhalt, string typ = Json, bool gestueckelt = false)
    {
        if (kuerzel is not null)
        {
            return instanz.SendeAsync(new(HttpMethod.Put, Einzelpfad(kuerzel), inhalt, typ, cookie, Gestueckelt: gestueckelt));
        }

        return instanz.SendeAsync(new(HttpMethod.Post, Pfad, inhalt, typ, cookie, Gestueckelt: gestueckelt));
    }

    public async Task<Remotezeile[]> LiesAsync(string cookie)
    {
        var antwort = await ListeAsync(cookie);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        return LiesZeilen(antwort);
    }

    public static Remotezeile[] LiesZeilen(Apiantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty("remotes").EnumerateArray().Select(LiesZeile).ToArray();
    }

    public static Remotezeile LiesZeile(JsonElement zeile) => new(
        zeile.GetProperty("kuerzel").GetString()!,
        zeile.GetProperty("name").GetString()!,
        zeile.GetProperty("basis").GetString()!);

    public static string Einzelpfad(string kuerzel) => $"{Pfad}/{Uri.EscapeDataString(kuerzel)}";

    private static string Koerper(Remotezeile remote) =>
        JsonSerializer.Serialize(new { kuerzel = remote.Kuerzel, name = remote.Name, basis = remote.Basis });
}

internal sealed record Remotezeile(string Kuerzel, string Name, string Basis);
