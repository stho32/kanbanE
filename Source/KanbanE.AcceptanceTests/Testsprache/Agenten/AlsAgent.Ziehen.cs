using System.Text.Json;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Agenten;

// R00156 (I0038): die Sprache des Ziehens über die API. Spalten heißen auf dem Board „Zu erledigen“, „In Arbeit“, „Erledigt“.
internal sealed partial class AlsAgent
{
    public const string ErsteSpalte = "Zu erledigen";

    public string ZiehPfad => $"/api/boards/{_keys.Entwicklung.Slug}/ziehen";

    public Task<Apiantwort> ZieheAsync(string? bearer, string? wer, string? koerper, params string[] instanzen) =>
        _keys.RufeAsync("POST", ZiehPfad, bearer, inhalt: koerper, zusatzkoepfe: Koepfe(wer, instanzen));

    public Task<Apiantwort> ZieheVonAsync(string? bearer, string? wer, string von, params string[] instanzen) =>
        ZieheAsync(bearer, wer, System.Text.Json.JsonSerializer.Serialize(new { von }), instanzen);

    public Task<Apiantwort> ZieheAufPfadAsync(string pfad, string? bearer, string? wer, string? koerper, params string[] instanzen) =>
        _keys.RufeAsync("POST", pfad, bearer, inhalt: koerper, zusatzkoepfe: Koepfe(wer, instanzen));

    // Der Zustand, den ein abgewiesener Zug nicht ändern darf: Plätze, Spaltenwechsel, Reservierungen, Zuständige, Historie.
    public async Task<string> ZugzustandAsync() => await LiesTextAsync("""
        SELECT CONCAT((SELECT COUNT(*) FROM dbo.Platz), '|', (SELECT COUNT(*) FROM dbo.Spaltenwechsel), '|', (SELECT COUNT(*) FROM dbo.AufgabeReservierung), '|',
                      (SELECT COUNT(*) FROM dbo.AufgabeZustaendige), '|', (SELECT COUNT(*) FROM dbo.AufgabeEreignis), '|', (SELECT SUM(Version) FROM dbo.Aufgabe))
        """);

    public async Task<string> SpalteDerAufgabeAsync(Guid aufgabe) => await LiesTextAsync($"""
        SELECT s.Name
          FROM dbo.Platz p
          JOIN dbo.Spalte s ON s.Id = p.SpalteId
         WHERE p.AufgabeId = '{aufgabe}' AND p.BoardId = (SELECT Id FROM dbo.Board WHERE Slug = '{_keys.Entwicklung.Slug}')
        """);

    public static Guid AufgabeAus(Apiantwort antwort) => JsonDocument.Parse(antwort.Inhalt).RootElement.GetProperty("aufgabe").GetGuid();
}
