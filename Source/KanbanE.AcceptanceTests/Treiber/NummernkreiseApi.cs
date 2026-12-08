using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

// Treiber der Wege der boardübergreifenden Nummernkreise (R00100): Pfade, Methoden und JSON-Felder stehen nur hier, nie in den Testfällen.
internal sealed class NummernkreiseApi(Testinstanz instanz)
{
    public const string Pfad = "/api/nummernkreise";
    private const string Json = "application/json";

    public Task<Apiantwort> LegeAnAsync(string? cookie, string praefix, string? autorisierung = null) =>
        SendeAsync(HttpMethod.Post, Pfad, JsonSerializer.Serialize(new { praefix }), cookie: cookie, autorisierung: autorisierung);

    public Task<Apiantwort> BestaetigeAsync(string? cookie, string praefixImPfad, string praefixImKoerper, string? autorisierung = null) =>
        SendeAsync(HttpMethod.Put, EinzelpfadVon(praefixImPfad), JsonSerializer.Serialize(new { praefix = praefixImKoerper }), cookie: cookie, autorisierung: autorisierung);

    public Task<Apiantwort> StelleUmAsync(string? cookie, string slug, string kreis, string? autorisierung = null) =>
        SendeAsync(HttpMethod.Put, ZuordnungspfadVon(slug), JsonSerializer.Serialize(new { kreis }), cookie: cookie, autorisierung: autorisierung);

    public Task<Apiantwort> LiesAsync(string? cookie, string? autorisierung = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, Pfad, Cookie: cookie, Autorisierung: autorisierung));

    // Für Körper, die der Treiber nicht selbst bildet: Größe, Typ, Übertragungsform, fehlende oder zusätzliche Felder.
    public Task<Apiantwort> SendeAsync(HttpMethod methode, string pfad, string? inhalt, string? typ = Json, string? cookie = null, bool gestueckelt = false,
        string? autorisierung = null) =>
        instanz.SendeAsync(new Apianfrage(methode, pfad, inhalt, typ, cookie, Gestueckelt: gestueckelt, Autorisierung: autorisierung));

    public static string EinzelpfadVon(string praefix) => $"{Pfad}/{Uri.EscapeDataString(praefix)}";

    public static string ZuordnungspfadVon(string slug) => $"/api/boards/{Uri.EscapeDataString(slug)}/nummernkreis";

    // Ein gültiger Körper, mit Leerraum am Ende auf genau diese Länge in Byte aufgefüllt.
    public static string Aufgefuellt(string koerper, int laengeInByte) => koerper + new string(' ', laengeInByte - System.Text.Encoding.UTF8.GetByteCount(koerper));

    public static Nummer LiesNummer(JsonElement nummer) =>
        new(nummer.GetProperty("art").GetString()!, nummer.GetProperty("kreis").GetString()!, nummer.GetProperty("nummer").GetInt64(), nummer.GetProperty("anzeige").GetString()!);
}

internal sealed record Nummer(string Art, string Kreis, long Zahl, string Anzeige);
