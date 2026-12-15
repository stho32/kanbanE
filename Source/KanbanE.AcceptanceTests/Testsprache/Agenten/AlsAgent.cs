using KanbanE.AcceptanceTests.Testsprache.Keys;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testsprache.Agenten;

// R00111 (I0032): der Key „factory“ von mi (Eigentümer, in den Stories „st“) handelt mit dem Kopf X-KanbanE-Wer als Agent.
// Fixture wie die Angriffsmatrix I0032: Agenten entw („Entwickler“), alt, pk und zz (stillgelegt), jb als weiterer Mensch mit Benutzer,
// lb als abgebildeter Mensch ohne Benutzer, sa als Superadmin. Alles entsteht über die Wege der Anwendung, nur lb über die Datenbank.
internal sealed partial class AlsAgent : IAsyncDisposable
{
    public const string Kopf = "X-KanbanE-Wer";
    public const string Ungueltig = "{\"fehler\":\"wer.ungueltig\"}";
    private readonly KeyAufrufe _keys;

    private AlsAgent(KeyAufrufe keys)
    {
        _keys = keys;
    }

    public KeyAufrufe Keys => _keys;

    public string Factory => _keys.Factory;

    public static async Task<AlsAgent> GegebenAsync()
    {
        var keys = await KeyAufrufe.GegebenDieEingerichteteInstanzAsync();
        var fall = new AlsAgent(keys);
        try
        {
            await fall.LegeAgentenUndMenschenAnAsync();
            return fall;
        }
        catch
        {
            await keys.DisposeAsync();
            throw;
        }
    }

    public static IReadOnlyList<KeyValuePair<string, string>> Mit(params string[] kopfwerte) =>
        kopfwerte.Select(wert => new KeyValuePair<string, string>(Kopf, wert)).ToArray();

    public Task<Apiantwort> RufeAsync(string methode, string pfad, string? inhalt, params string[] kopfwerte) =>
        _keys.RufeAsync(methode, pfad, Factory, inhalt: inhalt, zusatzkoepfe: Mit(kopfwerte));

    public Task<Apiantwort> RufeUeberHttp2Async(string methode, string pfad, string? inhalt, params string[] kopfwerte) =>
        _keys.RufeAsync(methode, pfad, Factory, inhalt: inhalt, zusatzkoepfe: Mit(kopfwerte), http2: true);

    public Task<Apiantwort> WerAsync(params string[] kopfwerte) => RufeAsync("GET", "/api/wer", null, kopfwerte);

    public Task<Apiantwort> LegeAufgabeAnAsync(string titel, params string[] kopfwerte) =>
        RufeAsync("POST", "/api/aufgaben", KeyAufrufe.Koerper(new { titel, board = _keys.Entwicklung.Slug, spalte = _keys.Entwicklung.Spalte }), kopfwerte);

    public async Task<JsonElement> WerJsonAsync(params string[] kopfwerte)
    {
        var antwort = await WerAsync(kopfwerte);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        return JsonDocument.Parse(antwort.Inhalt).RootElement.Clone();
    }

    // Die Rechte-Felder der Antwort: alles außer person und ueberKey.
    public static string OhnePerson(JsonElement antwort) =>
        string.Join(',', antwort.EnumerateObject().Where(feld => feld.Name is not ("person" or "ueberKey")).Select(feld => $"{feld.Name}={feld.Value.GetRawText()}"));

    public async Task<string> SitzungVonMiAsync() => await _keys.MiAsync();

    public static void PruefeAbgewiesen(Apiantwort antwort, int status, string code, string beschreibung)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), $"{beschreibung}: {antwort.Inhalt}");
        Assert.That(antwort.Inhalt, Is.EqualTo($"{{\"fehler\":\"{code}\"}}"), beschreibung);
    }

    public async Task<string> LiesTextAsync(string sql)
    {
        await using var verbindung = new SqlConnection(_keys.Testdatenbank);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        var wert = await befehl.ExecuteScalarAsync();
        return Convert.ToString(wert, System.Globalization.CultureInfo.InvariantCulture) ?? "";
    }

    public Task<int> PersonIdAsync(string kuerzel) => Datenbankleser.LiesIntAsync(_keys.Testdatenbank,
        $"SELECT Id FROM dbo.Person WHERE Kuerzel = '{kuerzel}'");

    public async ValueTask DisposeAsync() => await _keys.DisposeAsync();

    private async Task LegeAgentenUndMenschenAnAsync()
    {
        var sa = _keys.Superadmin;
        var personen = new PersonenApi(_keys.Instanz, sa);
        foreach (var (kuerzel, name) in new[] { ("entw", "Entwickler"), ("alt", "Alt"), ("pk", "Probe"), ("zz", "Zett") })
        {
            var angelegt = await personen.SendeAsync(JsonSerializer.Serialize(new { kuerzel, name, art = "agent" }), sa);
            PersonenApi.PruefeAngelegt(angelegt, kuerzel, name, "agent");
        }

        var anwendung = await _keys.Instanz.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/anwendungen", "{\"kuerzel\":\"kd\",\"name\":\"Probewerkzeug\"}",
            "application/json", sa));
        Assert.That(anwendung.Status, Is.EqualTo(201), anwendung.Inhalt);
        var stillgelegt = await _keys.Instanz.SendeAsync(ZustandApi.Setze("zz", ZustandApi.Stillgelegt, sa));
        Assert.That(stillgelegt.Status, Is.EqualTo(200), stillgelegt.Inhalt);
        await using var verbindung = new SqlConnection(_keys.Testdatenbank);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 VALUES ('lb', 'Lena B', 1, SYSDATETIMEOFFSET());
            """;
        await befehl.ExecuteNonQueryAsync();
    }
}
