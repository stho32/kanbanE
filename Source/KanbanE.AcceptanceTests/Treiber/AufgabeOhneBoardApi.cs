using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

// Treiber für `POST /api/aufgaben/ohne-board` (R00154): sendet den Körper unverändert, mit Sitzung oder mit Bearer-Key.
internal sealed class AufgabeOhneBoardApi(Testinstanz instanz)
{
    public const string Pfad = "/api/aufgaben/ohne-board";

    public Task<Apiantwort> SendeAsync(string inhalt, string? cookie, string inhaltstyp = "application/json", string? autorisierung = null,
        string? herkunft = null, bool gestueckelt = false) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Post, Pfad, inhalt, inhaltstyp, cookie, herkunft, Gestueckelt: gestueckelt, Autorisierung: autorisierung,
            KoerperbytesLesen: true));

    public Task<Apiantwort> SendeMitMethodeAsync(HttpMethod methode, string? cookie) =>
        instanz.SendeAsync(new Apianfrage(methode, Pfad, Cookie: cookie, KoerperbytesLesen: true));
}
