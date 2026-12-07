using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

// Treiber der Wege zu Anwendungen mit Zuordnungen und Klon-Adresse (R00057): Lesen der Liste und der einzelnen Anwendung, Zuordnungen setzen.
internal sealed class ZuordnungenApi(Testinstanz instanz)
{
    public const string Pfad = "/api/anwendungen";
    private const string Json = "application/json";

    public Task<Apiantwort> ListeAsync(string? cookie, string? autorisierung = null) =>
        instanz.SendeAsync(new(HttpMethod.Get, Pfad, Cookie: cookie, Autorisierung: autorisierung));

    public Task<Apiantwort> LiesAsync(string kuerzel, string? cookie, string? autorisierung = null) =>
        instanz.SendeAsync(new(HttpMethod.Get, Einzelpfad(kuerzel), Cookie: cookie, Autorisierung: autorisierung));

    public Task<Apiantwort> SetzeAsync(string? cookie, string kuerzel, IEnumerable<Zuordnungszeile> liste, string? autorisierung = null) =>
        SendeAsync(cookie, kuerzel, Koerper(liste), autorisierung: autorisierung);

    public Task<Apiantwort> SendeAsync(string? cookie, string kuerzel, string inhalt, string typ = Json, bool gestueckelt = false,
        string? autorisierung = null) =>
        instanz.SendeAsync(new(HttpMethod.Put, Einzelpfad(kuerzel) + "/remotes", inhalt, typ, cookie, Gestueckelt: gestueckelt, Autorisierung: autorisierung));

    public static string Koerper(IEnumerable<Zuordnungszeile> liste) =>
        JsonSerializer.Serialize(new { remotes = liste.Select(Eintrag) });

    // Mit „Gesehen“ nennt der Eintrag zusätzlich Name und Basis des Remotes, wie der Dialog sie beim Laden gelesen hat (M2).
    private static Dictionary<string, object> Eintrag(Zuordnungszeile zeile)
    {
        var eintrag = new Dictionary<string, object> { ["remote"] = zeile.Remote, ["pfad"] = zeile.Pfad, ["klonenVon"] = zeile.KlonenVon };
        if (zeile.Gesehen is { } gesehen)
        {
            eintrag["name"] = gesehen.Name;
            eintrag["basis"] = gesehen.Basis;
        }

        return eintrag;
    }

    public static string Einzelpfad(string kuerzel) => $"{Pfad}/{Uri.EscapeDataString(kuerzel)}";
}

internal sealed record Zuordnungszeile(string Remote, string Pfad, bool KlonenVon, Remotezeile? Gesehen = null);
