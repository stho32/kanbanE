using KanbanE.AcceptanceTests.Testsprache.Keys;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testsprache.Agenten;

// R00111 K15: der Nutzungsvermerk des Keys, gesetzt und gelesen über die Datenbank des Programms. Das Programm liest die Uhr des Rechners; die Fälle beginnen
// darum früh in einer Minute, damit kein Aufruf über die Minutengrenze läuft.
internal sealed partial class AlsAgent
{
    public async Task WarteAufFruehenMinutenbeginnAsync()
    {
        var sekunde = DateTimeOffset.UtcNow.Second;
        var istSpaet = sekunde >= 40;
        if (istSpaet)
        {
            await Task.Delay(TimeSpan.FromSeconds(62 - sekunde));
        }
    }

    // Der Key war seit fünf Minuten nicht benutzt und hatte zuletzt als die Person gehandelt (null: nie).
    public Task SetzeNutzungVorFuenfMinutenAsync(string keyname, string? personKuerzel)
    {
        var person = "NULL";
        var zeit = "NULL";
        if (personKuerzel is not null)
        {
            person = $"(SELECT Id FROM dbo.Person WHERE Kuerzel = '{personKuerzel}')";
        }

        zeit = "DATEADD(MINUTE, -5, SYSDATETIMEOFFSET())";
        return FuehreAusAsync($"UPDATE dbo.ApiKey SET ZuletztBenutztAm = {zeit}, ZuletztAlsPersonId = {person} WHERE Name = '{keyname}'");
    }

    public Task SetzeNutzungZurueckAufUnbenutztAsync(string keyname) =>
        FuehreAusAsync($"UPDATE dbo.ApiKey SET ZuletztBenutztAm = NULL, ZuletztAlsPersonId = NULL WHERE Name = '{keyname}'");

    // Wie viele Minuten der Zeitpunkt vor der aktuellen Minute des Rechners liegt (0 = diese Minute, null = nie benutzt), und als wer zuletzt gehandelt wurde.
    public async Task<(int? MinutenZurueck, string Person)> LiesNutzungAsync(string keyname)
    {
        var minuten = await LiesTextAsync($"SELECT ISNULL(CAST(DATEDIFF(MINUTE, ZuletztBenutztAm, SYSDATETIMEOFFSET()) AS VARCHAR(10)), '') FROM dbo.ApiKey WHERE Name = '{keyname}'");
        var person = await LiesTextAsync($"SELECT ISNULL(p.Kuerzel, '-') FROM dbo.ApiKey k LEFT JOIN dbo.Person p ON p.Id = k.ZuletztAlsPersonId WHERE k.Name = '{keyname}'");
        int? zurueck = null;
        if (minuten.Length > 0)
        {
            zurueck = int.Parse(minuten, System.Globalization.CultureInfo.InvariantCulture);
        }

        return (zurueck, person);
    }

    // „Handelte zuletzt als“ des Keys „factory“ in der Key-Liste von mi: Kürzel und Art.
    public async Task<(string Kuerzel, string Art)> LiesKeyListeAsync()
    {
        var antwort = await _keys.RufeAsync("GET", "/api/wer/keys", cookie: await _keys.MiAsync());
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = System.Text.Json.JsonDocument.Parse(antwort.Inhalt);
        var eintrag = dokument.RootElement.GetProperty("keys").EnumerateArray().Single(key => key.GetProperty("name").GetString() == "factory");
        var person = eintrag.GetProperty("zuletztAls");
        return (person.GetProperty("kuerzel").GetString()!, person.GetProperty("art").GetString()!);
    }

    private async Task FuehreAusAsync(string sql)
    {
        await using var verbindung = new SqlConnection(_keys.Testdatenbank);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        await befehl.ExecuteNonQueryAsync();
    }
}
