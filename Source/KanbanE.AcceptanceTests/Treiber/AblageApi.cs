using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class AblageApi(Testinstanz instanz)
{
    public const string Pfad = "/api/ablage";
    private const string Json = "application/json";

    public Task<Apiantwort> LiesAsync(string? cookie, string? herkunft = null, string? abrufStelle = null, string? autorisierung = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, Pfad, Cookie: cookie, Herkunft: herkunft, AbrufStelle: abrufStelle,
            Autorisierung: autorisierung));

    public Task<Apiantwort> AendereAsync(int bisher, string pfad, string? cookie, string? herkunft = null, string? autorisierung = null) =>
        SendeAenderungAsync(JsonSerializer.Serialize(new { bisher, pfad }), cookie, herkunft: herkunft, autorisierung: autorisierung);

    public Task<Apiantwort> SendeAenderungAsync(string inhalt, string? cookie, string? typ = Json, bool gestueckelt = false,
        string? herkunft = null, string? autorisierung = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Put, Pfad, inhalt, typ, cookie, herkunft, Gestueckelt: gestueckelt,
            Autorisierung: autorisierung));

    public Task<Apiantwort> RufeAsync(string methode, string pfad, string? cookie) =>
        instanz.SendeAsync(new Apianfrage(new HttpMethod(methode), pfad, Cookie: cookie));

    public Task<Apiantwort> LiesWegAsync(string pfad, string? cookie, string? autorisierung) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, pfad, Cookie: cookie, Autorisierung: autorisierung));

    public static string Fehlercode(Apiantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty("fehler").GetString() ?? "";
    }

    public static bool VerbietetZwischenspeicher(Apiantwort antwort) =>
        antwort.Kopfzeilen.Any(zeile => zeile.Equals("cache-control: no-store", StringComparison.OrdinalIgnoreCase));
}
