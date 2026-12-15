using System.Text;
using System.Text.Json;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Agenten;

// R00156 (Angriffsmatrix I0038, L2): Hilfen für die Zeilen, die dieselbe Probe über mehrere Akteure, Boards und Übertragungsformen fahren.
internal sealed partial class AlsAgent
{
    public const string GueltigerKoerper = """{"von":"Zu erledigen"}""";

    // Ein Akteur der Matrix: Key von mi (mit Wer-Kopf) oder die Sitzung von mi (der Wer-Kopf wird ignoriert).
    public delegate Task<Apiantwort> Zugweg(string slug, string? koerper, string? typ, params string[] instanzen);

    public Zugweg ZugMitKey(string wer = "entw") => (slug, koerper, typ, instanzen) =>
        _keys.RufeAsync("POST", $"/api/boards/{slug}/ziehen", Factory, inhalt: koerper, typ: typ ?? "application/json", zusatzkoepfe: Koepfe(wer, instanzen));

    public async Task<Zugweg> ZugMitSitzungAsync()
    {
        var cookie = await SitzungVonMiAsync();
        return (slug, koerper, typ, instanzen) =>
            _keys.RufeAsync("POST", $"/api/boards/{slug}/ziehen", cookie: cookie, inhalt: koerper, typ: typ ?? "application/json", zusatzkoepfe: Koepfe(null, instanzen));
    }

    // Roh mit eigenen Kopfzeilen (UTF-8) und dem Pfad, wie ein Angreifer ihn sendet; der Key von mi und der Wer-Kopf `entw` gehen immer mit.
    public async Task<(int Status, string Inhalt)> RohZieheAsync(IEnumerable<string> kopfzeilen, string? rumpf, string? pfad = null, string wer = "entw")
    {
        var zeilen = new List<string> { $"Authorization: {Factory}", "Content-Type: application/json", $"X-KanbanE-Wer: {wer}" };
        zeilen.AddRange(kopfzeilen);
        var antwort = await _keys.Instanz.SendeRohMitMethodeAsync("POST", pfad ?? ZiehPfad, zeilen, rumpf, kopfAlsUtf8: true);
        return (antwort.Status, Encoding.UTF8.GetString(antwort.Koerper));
    }

    // Eine Antwort ohne die Köpfe, die je Aufruf verschieden sind (Datum, Anfragekennung).
    public static string Abdruck(Apiantwort antwort)
    {
        var koepfe = antwort.Kopfzeilen
            .Where(zeile => !zeile.StartsWith("date:", StringComparison.OrdinalIgnoreCase) && !zeile.Contains("request", StringComparison.OrdinalIgnoreCase))
            .OrderBy(zeile => zeile, StringComparer.Ordinal);
        return $"{antwort.Status}|{antwort.Inhalt}|{string.Join(';', koepfe)}";
    }

    public Task<string> BenutzerIdAsync(string anmeldename) => LiesTextAsync($"SELECT Id FROM dbo.Benutzer WHERE Anmeldename = N'{anmeldename}'");

    public static string KoerperMit(string von) => JsonSerializer.Serialize(new { von });
}
