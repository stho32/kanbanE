using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

// Die Wege der Termine eines Boards (R00129, ADR-0084): nur Methoden und Adressen, kein Urteil. Die Id steht als Text, damit die Formproben jede Schreibweise senden können.
internal sealed class TermineApi(Testinstanz instanz)
{
    public const string Json = "application/json";

    public Task<Apiantwort> LiesAsync(string slug, string? cookie, string? autorisierung = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, Sammlung(slug), Cookie: cookie, Autorisierung: autorisierung));

    public Task<Apiantwort> SetzeAsync(string slug, string? cookie, string rumpf, string inhaltstyp = Json, bool gestueckelt = false, string? autorisierung = null, string? herkunft = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Post, Sammlung(slug), rumpf, inhaltstyp, cookie, herkunft, Gestueckelt: gestueckelt, Autorisierung: autorisierung));

    public Task<Apiantwort> AendereAsync(string slug, string id, string? cookie, string rumpf, string inhaltstyp = Json, bool gestueckelt = false, string? autorisierung = null,
        string? herkunft = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Put, Einzeln(slug, id), rumpf, inhaltstyp, cookie, herkunft, Gestueckelt: gestueckelt, Autorisierung: autorisierung));

    // Das Entfernen trägt den gesehenen Stand in der Adresse; die Voreinstellung `version=1` ist der Stand eines frisch gesetzten Termins, `null` lässt die Abfrage weg.
    public Task<Apiantwort> EntferneAsync(string slug, string id, string? cookie, string? autorisierung = null, string? herkunft = null, string? rumpf = null, string? abfrage = "version=1") =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Delete, Einzeln(slug, id) + (abfrage is null ? "" : "?" + abfrage), rumpf, rumpf is null ? null : Json, cookie, herkunft,
            Autorisierung: autorisierung));

    public Task<Apiantwort> SendeAsync(HttpMethod methode, string pfad, string? cookie, string? rumpf = null) =>
        instanz.SendeAsync(new Apianfrage(methode, pfad, rumpf, rumpf is null ? null : Json, cookie));

    public static string Rumpf(string name = "Release", string datum = "2026-12-15", string farbe = "red", string linie = "gestrichelt", string staerke = "dick") =>
        JsonSerializer.Serialize(new { name, datum, farbe, linie, staerke });

    public static string Aenderung(string name, string datum, string farbe, string linie, string staerke, int version) =>
        JsonSerializer.Serialize(new { name, datum, farbe, linie, staerke, version });

    public static int LiesId(Apiantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty("id").GetInt32();
    }

    // Die Termine der Antwort des Lesens als Text je Zeile (Name nur über die Antwort, nie über die Datenbank).
    public static string[] LiesNamen(Apiantwort antwort)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return [.. dokument.RootElement.GetProperty("termine").EnumerateArray().Select(termin => termin.GetProperty("name").GetString()!)];
    }

    public static void PruefeFehler(Apiantwort antwort, int status, string fehler, string fall = "")
    {
        Assert.That(antwort.Status, Is.EqualTo(status), $"{fall}: {antwort.Inhalt}");
        Assert.That(antwort.Kopfzeilen, Has.Some.StartWith("content-type: application/json"), fall);
        Assert.That(antwort.Inhalt, Is.EqualTo(JsonSerializer.Serialize(new { fehler })), fall);
    }

    public static string Sammlung(string slug) => $"/api/boards/{Uri.EscapeDataString(slug)}/termine";

    public static string Einzeln(string slug, string id) => $"{Sammlung(slug)}/{id}";
}
