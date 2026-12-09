using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

// Die Wege, die ein Board nicht im Pfad unter /api/boards/{slug} nennen, es aber ansprechen (R00108): die Karte, der Strom, das Anlegen einer
// Karte, das Ausgliedern einer Teilaufgabe auf das Board und die eigenen Wege …/archivierung für alle, die sie nicht benutzen dürfen.
internal sealed partial class BoardarchivSichtprobe
{
    private const string Unbekannt = "gibt-es-nicht";

    // `NurImArchiv` liegt allein auf dem archivierten Board, `Gemeinsame` auch auf einem aktiven Board und trägt `Teilaufgabe` in `Version`.
    internal sealed record Archivkarten(Guid NurImArchiv, Guid Gemeinsame, Guid Teilaufgabe, int Version);

    // Wer die Wege nutzt: Cookie (Sitzung) oder Key.
    // `SiehtDieGemeinsameKarte`: die Person sieht die Quelle des Ausgliederns auch über das aktive zweite Board (jb nur über das archivierte), also entscheidet erst das Zielboard über die Abweisung.
    internal sealed record Archivnutzer(string Name, string? Cookie, string? Key, bool SiehtDieGemeinsameKarte);

    public async Task PruefeVerborgenUeberDieWegeAusserhalbDesBoardpfadsAsync(string slug, Archivkarten karten, Archivnutzer[] nutzer)
    {
        foreach (var wer in nutzer)
        {
            var fall = $"{wer.Name}: ";
            await PruefeKarteAsync(fall, karten.NurImArchiv, wer);
            await PruefeStromAsync(fall, slug, wer);
            await PruefeAnlegenAsync(fall, slug, wer);
            await PruefeAusgliedernAsync(fall, slug, karten, wer);
        }
    }

    // Die Karte auf dem archivierten und einem aktiven Board bleibt über das aktive Board lesbar, ohne dass das Archiv als Board erscheint (R00108).
    public async Task PruefeGemeinsameKarteNurUeberDasAktiveBoardAsync(Guid gemeinsame, string aktivesBoard, Archivnutzer wer)
    {
        var antwort = await Sende(HttpMethod.Get, $"/api/aufgaben/{gemeinsame:D}", null, wer);
        if (!wer.SiehtDieGemeinsameKarte)
        {
            await PruefeGleichAsync($"{wer.Name}: gemeinsame Karte", Task.FromResult(antwort),
                Sende(HttpMethod.Get, $"/api/aufgaben/{Guid.NewGuid():D}", null, wer), 404, "aufgabe.nicht-gefunden");
            return;
        }

        Assert.That(antwort.Status, Is.EqualTo(200), $"{wer.Name}: {antwort.Inhalt}");
        using var json = JsonDocument.Parse(antwort.Inhalt);
        var boards = json.RootElement.GetProperty("boards").EnumerateArray().Select(board => board.GetProperty("slug").GetString());
        Assert.That(boards, Is.EqualTo(new[] { aktivesBoard }), $"{wer.Name}: nur das aktive Board, nie das archivierte");
    }

    public async Task PruefeVerborgenUeberDieArchivierungswegeAsync(string slug, Archivnutzer[] ohneAdministrator)
    {
        foreach (var wer in ohneAdministrator)
        {
            foreach (var methode in new[] { HttpMethod.Put, HttpMethod.Delete })
            {
                var weg = $"{wer.Name}: {methode} /api/boards/{{slug}}/archivierung";
                await PruefeGleichAsync(weg, Sende(methode, $"/api/boards/{slug}/archivierung", null, wer),
                    Sende(methode, $"/api/boards/{Unbekannt}/archivierung", null, wer), 404);
            }
        }
    }

    private Task PruefeKarteAsync(string fall, Guid nurImArchiv, Archivnutzer wer) =>
        PruefeGleichAsync(fall + "GET /api/aufgaben/{guid}", Sende(HttpMethod.Get, $"/api/aufgaben/{nurImArchiv:D}", null, wer),
            Sende(HttpMethod.Get, $"/api/aufgaben/{Guid.NewGuid():D}", null, wer), 404, "aufgabe.nicht-gefunden");

    private Task PruefeStromAsync(string fall, string slug, Archivnutzer wer) =>
        PruefeGleichAsync(fall + "GET /api/ereignisse", Sende(HttpMethod.Get, $"/api/ereignisse?board={slug}", null, wer),
            Sende(HttpMethod.Get, $"/api/ereignisse?board={Unbekannt}", null, wer), 404, "board.nicht-gefunden");

    private Task PruefeAnlegenAsync(string fall, string slug, Archivnutzer wer) =>
        PruefeGleichAsync(fall + "POST /api/aufgaben", Sende(HttpMethod.Post, "/api/aufgaben", Anlegen(slug), wer),
            Sende(HttpMethod.Post, "/api/aufgaben", Anlegen(Unbekannt), wer), 404, "board.nicht-gefunden");

    private Task PruefeAusgliedernAsync(string fall, string slug, Archivkarten karten, Archivnutzer wer)
    {
        var pfad = $"/api/aufgaben/{karten.Gemeinsame:D}/teilaufgaben/{karten.Teilaufgabe:D}/ausgliedern";
        return PruefeGleichAsync(fall + "POST /api/aufgaben/{guid}/teilaufgaben/{id}/ausgliedern",
            Sende(HttpMethod.Post, pfad, Ausgliedern(slug, karten.Version), wer),
            Sende(HttpMethod.Post, pfad, Ausgliedern(Unbekannt, karten.Version), wer), 404, wer.SiehtDieGemeinsameKarte ? "board.nicht-gefunden" : "aufgabe.nicht-gefunden");
    }

    private static string Anlegen(string board) => JsonSerializer.Serialize(new { titel = "Probekarte", board });

    private static string Ausgliedern(string board, int version) => JsonSerializer.Serialize(new { board, version });

    private Task<Apiantwort> Sende(HttpMethod methode, string pfad, string? rumpf, Archivnutzer wer) =>
        instanz.SendeAsync(new Apianfrage(methode, pfad, rumpf, rumpf is null ? null : "application/json",
            Cookie: wer.Cookie, Autorisierung: wer.Key, KoerperbytesLesen: true));
}
