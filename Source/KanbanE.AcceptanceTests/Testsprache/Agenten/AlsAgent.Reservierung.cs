using System.Text.Json;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Agenten;

// R00145 (I0037): die Sprache der Reservierung über die API. Besitzer ist das Paar aus Benutzer des Keys und Kennung der Instanz; der Agent
// (X-KanbanE-Wer) ist nur die handelnde Person. Der Key „factory“ gehört mi, der Key „admin“ dem Superadmin — zwei verschiedene Benutzer.
internal sealed partial class AlsAgent
{
    public const string Instanzkopf = "X-KanbanE-Instanz";

    public static IReadOnlyList<KeyValuePair<string, string>> Koepfe(string? wer, params string[] instanzen)
    {
        var koepfe = new List<KeyValuePair<string, string>>();
        if (wer is not null)
        {
            koepfe.Add(new KeyValuePair<string, string>(Kopf, wer));
        }

        koepfe.AddRange(instanzen.Select(wert => new KeyValuePair<string, string>(Instanzkopf, wert)));
        return koepfe;
    }

    public string ReservierungsPfad(Guid aufgabe) => $"/api/aufgaben/{aufgabe}/reservierung";

    public Task<Apiantwort> ReserviereAsync(Guid aufgabe, string? bearer, string? wer, params string[] instanzen) =>
        _keys.RufeAsync("POST", ReservierungsPfad(aufgabe), bearer, zusatzkoepfe: Koepfe(wer, instanzen));

    public Task<Apiantwort> GibFreiAsync(Guid aufgabe, string? bearer, string? wer, params string[] instanzen) =>
        _keys.RufeAsync("DELETE", ReservierungsPfad(aufgabe), bearer, zusatzkoepfe: Koepfe(wer, instanzen));

    public Task<Apiantwort> GibFreiAlsMenschAsync(Guid aufgabe, string cookie) =>
        _keys.RufeAsync("DELETE", ReservierungsPfad(aufgabe), cookie: cookie);

    public async Task<JsonElement> LiesAufgabeAsync(Guid aufgabe, string bearer)
    {
        var antwort = await _keys.RufeAsync("GET", $"/api/aufgaben/{aufgabe}", bearer);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        return JsonDocument.Parse(antwort.Inhalt).RootElement.Clone();
    }

    public Task<int> ZeilenAsync(Guid aufgabe) =>
        Datenbankleser.LiesIntAsync(_keys.Testdatenbank, $"SELECT COUNT(*) FROM dbo.AufgabeReservierung WHERE AufgabeId = '{aufgabe}'");

    public Task<int> HistorieAsync(Guid aufgabe, string art) =>
        Datenbankleser.LiesIntAsync(_keys.Testdatenbank, $"SELECT COUNT(*) FROM dbo.AufgabeEreignis WHERE AufgabeId = '{aufgabe}' AND Art = N'{art}'");

    // Zieht den Beginn zurück: so alt, wie der Test die Reservierung haben will; die Anwendung liest die Uhr des Prozesses.
    public Task SetzeBeginnVorStundenAsync(Guid aufgabe, double stunden) => LiesTextAsync(
        $"UPDATE dbo.AufgabeReservierung SET Beginn = DATEADD(SECOND, {(int)(-stunden * 3600)}, SYSDATETIMEOFFSET()) WHERE AufgabeId = '{aufgabe}'; SELECT 0");

    // Eine frische, freie Aufgabe auf „Entwicklung“ (jede Matrixzeile braucht ihren eigenen Ausgangszustand).
    public async Task<Guid> NeueAufgabeAsync()
    {
        var antwort = await LegeAufgabeAnAsync("Matrixkarte " + Guid.NewGuid().ToString("N")[..8]);
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        return JsonDocument.Parse(antwort.Inhalt).RootElement.GetProperty("id").GetGuid();
    }

    // Roh mit eigenen Kopfzeilen, die Kopfwerte als UTF-8 (die Bytes, die ein Angreifer sendet); Antwort samt Körper als Text.
    public async Task<(int Status, string Inhalt)> RohAsync(string methode, Guid aufgabe, string? bearer, string? cookie, string? rumpf, params string[] kopfzeilen)
    {
        var alle = new List<string>(kopfzeilen);
        if (bearer is not null)
        {
            alle.Add($"Authorization: {bearer}");
        }

        if (cookie is not null)
        {
            alle.Add($"Cookie: {cookie}");
        }

        var antwort = await _keys.Instanz.SendeRohMitMethodeAsync(methode, ReservierungsPfad(aufgabe), alle, rumpf, kopfAlsUtf8: true);
        return (antwort.Status, System.Text.Encoding.UTF8.GetString(antwort.Koerper));
    }

    // Wie RohAsync, aber mit dem Pfad genau so, wie ein Angreifer ihn sendet (keine Normalisierung durch einen Client).
    public async Task<(int Status, string Inhalt)> RohPfadAsync(string methode, string pfad, string? bearer, params string[] kopfzeilen)
    {
        var alle = new List<string>(kopfzeilen);
        if (bearer is not null)
        {
            alle.Add($"Authorization: {bearer}");
        }

        var antwort = await _keys.Instanz.SendeRohMitMethodeAsync(methode, pfad, alle, null, kopfAlsUtf8: true);
        return (antwort.Status, System.Text.Encoding.UTF8.GetString(antwort.Koerper));
    }

    public Task<string> LiesStandAsync(Guid aufgabe) => LiesTextAsync($"""
        SELECT CONCAT((SELECT COUNT(*) FROM dbo.AufgabeReservierung WHERE AufgabeId = '{aufgabe}'), '|',
                      (SELECT ISNULL(CONCAT(BenutzerId, ':', PersonId, ':', Instanz, ':', Beginn), 'keine') FROM (SELECT 1 AS x) d
                         LEFT JOIN dbo.AufgabeReservierung r ON r.AufgabeId = '{aufgabe}'), '|',
                      (SELECT COUNT(*) FROM dbo.AufgabeEreignis WHERE AufgabeId = '{aufgabe}'), '|',
                      (SELECT CONCAT(Version, ':', GeaendertAm) FROM dbo.Aufgabe WHERE Id = '{aufgabe}'))
        """);
}
