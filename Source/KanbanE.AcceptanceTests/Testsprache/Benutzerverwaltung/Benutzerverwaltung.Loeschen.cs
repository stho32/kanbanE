using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testsprache.Benutzerverwaltung;

// Testsprache „Benutzer löschen“ (R00037): tk entsteht über die Wege der Anwendung, nur Bestände über die Testumgebung.
internal sealed partial class Benutzerverwaltung
{
    public const string Tk = "tk";
    public const string NameVonTk = "Tom Klein";
    public const string AnmeldenameVonTk = "marke-login-21";
    public const string PasswortVonTk = "tk-neues-passwort-2026";
    private const string ErstpasswortVonTk = "tk-Startpasswort-2026";

    public async Task<Zugaenge> GegebenTkMitZweiSitzungenZweiKeysAltsystemUndEntwicklungAsync()
    {
        var angelegt = await SendeAsync(new Apianfrage(HttpMethod.Post, BenutzerverwaltungApi.Listenweg,
            BenutzerAnlegen.AngabenAlsJson(AnmeldenameVonTk, Tk, NameVonTk, ErstpasswortVonTk), "application/json", CookieDesSuperadmins));
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        var erste = await EingerichteteInstanz.MeldeAnAsync(_instanz, AnmeldenameVonTk, ErstpasswortVonTk);
        var wechsel = await SendeJsonAsync(HttpMethod.Put, "/api/wer/passwort",
            JsonSerializer.Serialize(new { bisheriges = ErstpasswortVonTk, neues = PasswortVonTk }), erste);
        Assert.That(wechsel.Status, Is.EqualTo(204), wechsel.Inhalt);
        var zweite = await EingerichteteInstanz.MeldeAnAsync(_instanz, AnmeldenameVonTk, PasswortVonTk);
        var api = new ApiKeyApi(_instanz);
        var factory = await LegeKeyAnAsync(api, "factory", erste);
        var skript = await LegeKeyAnAsync(api, "skript", erste);
        await LegeBoardAnAsync("Altsystem", erste);
        var info = await SendeJsonAsync(HttpMethod.Put, "/api/boards/altsystem/info", """{"text":"Altsystem von Tom"}""", erste);
        Assert.That(info.Status, Is.EqualTo(200), info.Inhalt);
        await LegeBoardAnAsync("Entwicklung", CookieVonMi);
        var recht = await SendeAsync(RechteApi.Setze("entwicklung", Tk, RechteApi.Stufe("bearbeiten"), CookieVonMi));
        Assert.That(recht.Status, Is.EqualTo(200), recht.Inhalt);
        return new Zugaenge(erste, zweite, $"Bearer {factory}", $"Bearer {skript}");
    }

    public Task<Apiantwort> WennDerSuperadminLoeschtAsync(string kuerzelImPfad) =>
        SendeAsync(BenutzerverwaltungApi.Loeschen(kuerzelImPfad, CookieDesSuperadmins));

    public Task<Apiantwort> WennMiLoeschtAsync(string kuerzelImPfad) => SendeAsync(BenutzerverwaltungApi.Loeschen(kuerzelImPfad, CookieVonMi));

    public Task<Apiantwort> FrageWerAsync(string? cookie, string? autorisierung = null) =>
        SendeAsync(new Apianfrage(HttpMethod.Get, "/api/wer", Cookie: cookie, Accept: "application/json", Autorisierung: autorisierung));

    public Task<Apiantwort> MeldeMitPasswortAnAsync(string anmeldename, string passwort) =>
        SendeJsonAsync(HttpMethod.Post, "/api/sitzung", JsonSerializer.Serialize(new { anmeldename, passwort }), null);

    // Der Strom endet spätestens am nächsten Herzschlag, weil die Sitzung weg ist; zwischendurch darf der Entzug gemeldet werden.
    public Task DannEndetDerOffeneStromVonTkNachDemLoeschenAsync(string cookieVonTk) =>
        _instanz.LiesStromrahmenAsync("/api/ereignisse?board=altsystem", cookieVonTk, async lies =>
        {
            var geloescht = await WennDerSuperadminLoeschtAsync(Tk);
            Assert.That(geloescht.Status, Is.EqualTo(200), geloescht.Inhalt);
            var rahmen = await lies();
            while (rahmen is not null)
            {
                rahmen = await lies();
            }
        }, 45);

    public IReadOnlyList<Testumgebung.Protokollzeile> Konsolenprotokoll() => _instanz.Konsolenprotokoll();

    public async Task<int> SetzeNamenDirektAsync(string sql, string name)
    {
        await using var verbindung = new SqlConnection(_datenbank.Verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = new SqlCommand(sql, verbindung);
        befehl.Parameters.AddWithValue("@Name", name);
        return await befehl.ExecuteNonQueryAsync();
    }

    public async Task<int> ZahlAsync(string sql)
    {
        await using var verbindung = new SqlConnection(_datenbank.Verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        return (int)(await befehl.ExecuteScalarAsync() ?? 0);
    }

    public Task<int> ZahlDerGueltigenKeysVonTkAsync() => ZahlAsync($"""
        SELECT COUNT(*)
          FROM dbo.ApiKey k
          JOIN dbo.Benutzer b ON b.Id = k.BenutzerId
         WHERE b.Anmeldename = N'{AnmeldenameVonTk}'
           AND k.WiderrufenAm IS NULL;
        """);

    public Task<int> ZahlDerKeyzeilenVonTkAsync() => ZahlAsync($"""
        SELECT COUNT(*)
          FROM dbo.ApiKey k
          JOIN dbo.Benutzer b ON b.Id = k.BenutzerId
         WHERE b.Anmeldename = N'{AnmeldenameVonTk}';
        """);

    public Task<int> ZahlDerEntzuegeAufAsync(string slug) => ZahlAsync($"""
        SELECT COUNT(*)
          FROM dbo.BoardEreignis e
          JOIN dbo.Board b ON b.Id = e.BoardId
         WHERE b.Slug = '{slug}'
           AND e.Art  = 'recht.entzogen';
        """);

    private Task<Apiantwort> SendeJsonAsync(HttpMethod methode, string pfad, string inhalt, string? cookie) =>
        SendeAsync(new Apianfrage(methode, pfad, inhalt, "application/json", cookie, Accept: "application/json"));

    private async Task LegeBoardAnAsync(string titel, string cookie)
    {
        var board = await SendeJsonAsync(HttpMethod.Post, "/api/boards", JsonSerializer.Serialize(new { titel }), cookie);
        Assert.That(board.Status, Is.EqualTo(201), board.Inhalt);
    }

    public sealed record Zugaenge(string ErsteSitzung, string ZweiteSitzung, string KeyFactory, string KeySkript);
}
