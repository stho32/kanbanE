using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

// Die Wege der Anwendungen eines Boards (R00132, ADR-0083): nur Methoden und Adressen, kein Urteil. Das Kürzel steht als Text, damit die Formproben jede Schreibweise senden können.
internal sealed class AnwendungsbindungApi(Testinstanz instanz)
{
    // stand: der Stand der Anwendung, wie das Register ihn nennt (Kopf If-Match); ohne Angabe bindet der Aufrufer nicht an eine bestimmte Anwendung.
    public Task<Apiantwort> BindeAsync(string slug, string kuerzel, string? cookie, string? autorisierung = null, string? herkunft = null, string? rumpf = null, string? stand = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Put, Einzeln(slug, kuerzel), rumpf, rumpf is null ? null : "application/json", cookie, herkunft, Autorisierung: autorisierung,
            Zusatzkoepfe: MitStand(stand)));

    public Task<Apiantwort> LoeseAsync(string slug, string kuerzel, string? cookie, string? autorisierung = null, string? herkunft = null, string? rumpf = null, string? stand = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Delete, Einzeln(slug, kuerzel), rumpf, rumpf is null ? null : "application/json", cookie, herkunft, Autorisierung: autorisierung,
            Zusatzkoepfe: MitStand(stand)));

    public Task<Apiantwort> LiesRegisterAsync(string? cookie, string? autorisierung = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/anwendungen", Cookie: cookie, Autorisierung: autorisierung));

    // Der Stand je Kürzel aus der Antwort des Registers; null, wenn der Eintrag keinen nennt (ein Key bekommt keinen).
    public static string? StandVon(Apiantwort antwort, string kuerzel)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var eintrag = dokument.RootElement.GetProperty("anwendungen").EnumerateArray().Single(zeile => zeile.GetProperty("kuerzel").GetString() == kuerzel);
        return eintrag.TryGetProperty("stand", out var stand) ? stand.GetString() : null;
    }

    private static IReadOnlyList<KeyValuePair<string, string>>? MitStand(string? stand) => stand is null ? null : [new("If-Match", stand)];

    public Task<Apiantwort> LiesBoardAsync(string slug, string? cookie, string? autorisierung = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, $"/api/boards/{Uri.EscapeDataString(slug)}", Cookie: cookie, Autorisierung: autorisierung));

    public Task<Apiantwort> RegistriereAsync(string kuerzel, string name, string cookie) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/anwendungen", JsonSerializer.Serialize(new { kuerzel, name }), "application/json", cookie));

    public Task<Apiantwort> EntferneAnwendungAsync(string kuerzel, string cookie) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Delete, $"/api/anwendungen/{Uri.EscapeDataString(kuerzel)}", Cookie: cookie));

    // Die Anwendungen des Boards als „kuerzel=Name“ je Eintrag, in der Reihenfolge der Antwort.
    public static string[] LiesAnwendungen(Apiantwort antwort, string feld = "anwendungen")
    {
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return [.. dokument.RootElement.GetProperty(feld).EnumerateArray().Select(eintrag => eintrag.GetProperty("kuerzel").GetString() + "=" + eintrag.GetProperty("name").GetString())];
    }

    public static void PruefeFehler(Apiantwort antwort, int status, string fehler, string fall = "")
    {
        Assert.That(antwort.Status, Is.EqualTo(status), $"{fall}: {antwort.Inhalt}");
        Assert.That(antwort.Kopfzeilen, Has.Some.StartWith("content-type: application/json"), fall);
        Assert.That(antwort.Inhalt, Is.EqualTo(JsonSerializer.Serialize(new { fehler })), fall);
    }

    public static string Einzeln(string slug, string kuerzel) => $"/api/boards/{Uri.EscapeDataString(slug)}/anwendungen/{kuerzel}";
}
