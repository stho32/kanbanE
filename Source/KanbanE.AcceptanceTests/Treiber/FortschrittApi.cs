using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class FortschrittApi(Testinstanz instanz)
{
    public Task<Apiantwort> SetzeAsync(Guid aufgabe, string inhalt, string? cookie, string? key, bool gestueckelt, string inhaltstyp) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Put, Pfad(aufgabe), inhalt, inhaltstyp, cookie, Autorisierung: key,
            KoerperbytesLesen: true, Gestueckelt: gestueckelt));

    public Task<Apiantwort> PruefeKennungUndHerkunftAsync(string aufgabe, string cookie, string? herkunft, string? abrufstelle) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Put, $"/api/aufgaben/{aufgabe}/fortschritt", """{"prozent":75}""",
            "application/json", cookie, Herkunft: herkunft, AbrufStelle: abrufstelle, KoerperbytesLesen: true));

    public Task<Apiantwort> EntferneAsync(Guid aufgabe, string? cookie, string? key) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Delete, Pfad(aufgabe), Cookie: cookie, Autorisierung: key, KoerperbytesLesen: true));

    private static string Pfad(Guid aufgabe) => $"/api/aufgaben/{aufgabe:D}/fortschritt";
}
