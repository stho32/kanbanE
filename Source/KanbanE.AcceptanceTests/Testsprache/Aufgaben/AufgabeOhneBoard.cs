using System.Text.Json;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

// Testsprache für R00154 (I0098): eine Aufgabe ohne Board anlegen, ihren Zustand in der Datenbank prüfen, mit Sitzung oder Key. Der Ausgangszustand (Benutzer, Board
// „Entwicklung“) kommt von AufgabeAnlegen; hier liegt nur, was der neue Weg zusätzlich braucht.
internal sealed class AufgabeOhneBoard : IAsyncDisposable
{
    private readonly AufgabeAnlegen _fall;

    private AufgabeOhneBoard(AufgabeAnlegen fall) => _fall = fall;

    private AufgabeOhneBoardApi Api => new(_fall.Instanz);

    public AufgabeAnlegen Fall => _fall;

    public static async Task<AufgabeOhneBoard> GegebenMiAsync(string? logStufe = null) =>
        new(await AufgabeAnlegen.GegebenMiAufEntwicklungAsync(logStufe));

    public async Task<Apiantwort> WennMiOhneBoardAnlegtAsync(string rumpf) => await Api.SendeAsync(rumpf, await _fall.MiAsync());

    public Task<Apiantwort> WennEinClientSendetAsync(string? cookie, string rumpf, string inhaltstyp = "application/json", string? autorisierung = null,
        string? herkunft = null, bool gestueckelt = false) =>
        Api.SendeAsync(rumpf, cookie, inhaltstyp, autorisierung, herkunft, gestueckelt);

    public Task<Apiantwort> WennEinClientMitMethodeRuftAsync(HttpMethod methode, string? cookie) => Api.SendeMitMethodeAsync(methode, cookie);

    public async Task<string> GegebenMiHatEinenKeyAsync(string name)
    {
        var angelegt = await new ApiKeyApi(_fall.Instanz).LegeAnAsync(name, await _fall.MiAsync());
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        using var json = JsonDocument.Parse(angelegt.Inhalt);
        return "Bearer " + json.RootElement.GetProperty("schluessel").GetString();
    }

    public Task<long[]> BestandAsync() => _fall.BestandAsync();

    // `<Titel>|<Nummer oder ohne>|<Platzanzahl>|<Zuständige>` einer Aufgabe aus der Datenbank.
    public async Task<string> ZustandAsync(Guid aufgabe)
    {
        await using var verbindung = new SqlConnection(_fall.Testdatenbank);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            SELECT CONCAT(a.Titel, '|', ISNULL(CAST(a.Nummer AS VARCHAR(20)), 'ohne'), '|',
                          (SELECT COUNT(*) FROM dbo.Platz p WHERE p.AufgabeId = a.Id), '|',
                          ISNULL((SELECT STRING_AGG(pe.Kuerzel, ',') WITHIN GROUP (ORDER BY pe.Kuerzel)
                                    FROM dbo.AufgabeZustaendige z
                                    JOIN dbo.Person pe ON pe.Id = z.PersonId
                                   WHERE z.AufgabeId = a.Id), ''))
              FROM dbo.Aufgabe a
             WHERE a.Id = @Id;
            """;
        befehl.Parameters.AddWithValue("@Id", aufgabe);
        return (string)(await befehl.ExecuteScalarAsync())!;
    }

    public static Guid IdAus(Apiantwort antwort)
    {
        using var json = JsonDocument.Parse(antwort.Inhalt);
        return json.RootElement.GetProperty("id").GetGuid();
    }

    public IReadOnlyList<Protokollzeile> Protokoll() => _fall.Konsolenprotokoll();

    public ValueTask DisposeAsync() => _fall.DisposeAsync();
}
