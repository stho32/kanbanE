using System.Text.Json;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testsprache.Benutzerverwaltung;

// Testsprache für R00036 „Passwort eines Benutzers neu setzen“ (I0020) über die REST-API.
// jb entsteht über die Anwendung: der Superadmin legt ihn an, jb ersetzt das vergebene Passwort (R00039) und öffnet eine zweite Sitzung.
internal sealed partial class Benutzerverwaltung
{
    public const string Jb = "jb";
    public const string EigenesVonJb = "jb-eigenes-passwort-4711";
    public const string NeuesVonJb = "Neues-Passwort-2026";
    public const string Marke = "Marke-7f3a-Passwort";

    public IReadOnlyList<string> SitzungenVonJb { get; private set; } = [];

    public string KeyVonJb { get; private set; } = "";

    public async Task GegebenJbMitEigenemPasswortZweiSitzungenUndKeyAsync()
    {
        var angelegt = await WennDerSuperadminJbAnlegtAsync();
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        var pflicht = new PasswortpflichtApi(_instanz);
        var erste = await pflicht.MeldeAnUndErsetzeDasVergebenePasswortAsync(Jb, PasswortVonJb, EigenesVonJb);
        var zweite = await pflicht.MeldeAnAsync(Jb, EigenesVonJb);
        SitzungenVonJb = [erste, zweite];
        var key = await new ApiKeyApi(_instanz).LegeAnAsync("skript", zweite);
        Assert.That(key.Status, Is.EqualTo(201), key.Inhalt);
        KeyVonJb = "Bearer " + Testsprache.Benutzer.BenutzerAnlegen.TextfeldAus(key, "schluessel");
    }

    public async Task GegebenJbIstNachFuenfFalschenAnmeldungenGesperrtAsync()
    {
        for (var versuch = 1; versuch <= 5; versuch++)
        {
            await AnmeldestatusAsync(Jb, $"Falsch-{versuch}-0000000");
        }

        Assert.That(await AnmeldestatusAsync(Jb, EigenesVonJb), Is.EqualTo(429), "Positivkontrolle: jb ist gesperrt");
    }

    public Task<Apiantwort> WennDerSuperadminEinPasswortSetztAsync(string kuerzelImPfad, string neues) =>
        SendeAsync(BenutzerverwaltungApi.SetzePasswort(kuerzelImPfad, JsonSerializer.Serialize(new { neues }), CookieDesSuperadmins));

    public Task<Apiantwort> WennMitCookieEinPasswortGesetztWirdAsync(string? cookie, string kuerzelImPfad, string koerper,
        string inhaltstyp = "application/json", bool gestueckelt = false, string? herkunft = null, string? autorisierung = null) =>
        SendeAsync(BenutzerverwaltungApi.SetzePasswort(kuerzelImPfad, koerper, cookie, inhaltstyp, gestueckelt, herkunft, autorisierung));

    public Task<Apiantwort> WennDerSuperadminDenVerlaufLiestAsync(string kuerzelImPfad, string abfrage = "") =>
        SendeAsync(BenutzerverwaltungApi.Verlauf(kuerzelImPfad, abfrage, CookieDesSuperadmins));

    public Task<Apiantwort> WennMitCookieDerVerlaufGelesenWirdAsync(string? cookie, string kuerzelImPfad, string? autorisierung = null) =>
        SendeAsync(BenutzerverwaltungApi.Verlauf(kuerzelImPfad, "", cookie, autorisierung));

    public async Task DannGeltenDieSitzungenVonJbNichtMehrAsync()
    {
        var pflicht = new PasswortpflichtApi(_instanz);
        foreach (var sitzung in SitzungenVonJb)
        {
            var antwort = await pflicht.WerAsync(sitzung);
            Assert.That(antwort.Status, Is.EqualTo(401), "eine alte Sitzung von jb gilt nicht mehr");
        }
    }

    public async Task DannGiltDieSitzungVonMiNochAsync()
    {
        var antwort = await new PasswortpflichtApi(_instanz).WerAsync(CookieVonMi);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
    }

    public async Task<(int Status, bool? Pflicht)> JbMeldetSichAnAsync(string passwort)
    {
        var pflicht = new PasswortpflichtApi(_instanz);
        var anmeldung = await pflicht.AnmeldungAsync(Jb, passwort);
        if (anmeldung.Status != 200)
        {
            return (anmeldung.Status, null);
        }

        var cookie = Testsprache.Benutzer.SuperadminFestlegen.SitzungscookieAus(anmeldung);
        var wer = await pflicht.WerAsync(cookie);
        return (anmeldung.Status, PasswortpflichtApi.MussPasswortAendern(wer));
    }

    public async Task DannPausiertDerKeyVonJbAberLebtAsync()
    {
        var pflicht = new PasswortpflichtApi(_instanz);
        var wer = await pflicht.WerAsync(null, KeyVonJb);
        Assert.That(wer.Status, Is.EqualTo(200), "der Key ist nicht widerrufen");
        var liste = await SendeAsync(new Apianfrage(HttpMethod.Get, BenutzerverwaltungApi.Suchweg + "?q=j", Accept: "application/json",
            Autorisierung: KeyVonJb));
        Assert.That(PasswortpflichtApi.IstPflichtsperre(liste), Is.True, $"der Key pausiert: {liste.Status} {liste.Inhalt}");
    }

    public async Task DannIstDerKeyVonJbVorherGueltigAsync()
    {
        var liste = await SendeAsync(new Apianfrage(HttpMethod.Get, BenutzerverwaltungApi.Suchweg + "?q=j", Accept: "application/json",
            Autorisierung: KeyVonJb));
        Assert.That(liste.Status, Is.EqualTo(200), "Positivkontrolle: der Key gilt vor dem Neusetzen");
    }

    // Hash, Pflicht und Rolle aller Benutzer, alle Sitzungen und Verlaufszeilen: unverändert heißt, dieser Text bleibt gleich.
    public async Task<string> SchutzbestandAsync()
    {
        await using var verbindung = new SqlConnection(_datenbank.Verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            SELECT CONCAT(
                (SELECT Id, PasswortHash, MussPasswortAendern, IstSuperadmin FROM dbo.Benutzer ORDER BY Id FOR JSON PATH),
                (SELECT IdHash, BenutzerId FROM dbo.Sitzung ORDER BY IdHash FOR JSON PATH),
                (SELECT Nr, Art FROM dbo.BenutzerEreignis ORDER BY Nr FOR JSON PATH));
            """;
        return (string)(await befehl.ExecuteScalarAsync())!;
    }

    public async Task<int> ZaehleAsync(string sql)
    {
        await using var verbindung = new SqlConnection(_datenbank.Verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        return (int)(await befehl.ExecuteScalarAsync())!;
    }

    public Task<int> PflichtVonAsync(string anmeldename) =>
        ZaehleAsync($"SELECT CAST(MussPasswortAendern AS INT) FROM dbo.Benutzer WHERE Anmeldename = N'{anmeldename}'");

    public Task<int> GesetztzeilenVonJbAsync() =>
        ZaehleAsync("""
            SELECT COUNT(*)
              FROM dbo.BenutzerEreignis e
              JOIN dbo.Benutzer b ON b.Id = e.BetroffenerBenutzerId
              JOIN dbo.Benutzer h ON h.Id = e.BenutzerId
             WHERE b.Anmeldename = N'jb'
               AND h.IstSuperadmin = 1
               AND e.Art = 'benutzer.passwort-gesetzt'
               AND e.NeuerWert = N'{"beendeteSitzungen":2}'
            """);

    public Testinstanz Instanz => _instanz;

    // Spur, die der Notweg am Server schreibt (R00027): Handelnder leer, Zahl der beendeten Sitzungen und der OS-Benutzer als Text.
    public Task GegebenEinNotwegFuerDenSuperadminAsync() =>
        ZaehleAsync("""
            INSERT INTO dbo.BenutzerEreignis (BetroffenerBenutzerId, Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, Art, NeuerWert)
                 SELECT Id, SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), 0, NULL, 'benutzer.passwort-notweg', N'{"beendeteSitzungen":1,"osBenutzer":"root"}'
                   FROM dbo.Benutzer
                  WHERE IstSuperadmin = 1;
            SELECT @@ROWCOUNT;
            """);

    public IReadOnlyList<string> RohesProtokoll() => _instanz.Konsolenausgabe().Concat(_instanz.RoheDateizeilen()).ToArray();

    public IReadOnlyList<Testumgebung.Protokollzeile> Protokoll() => _instanz.Konsolenprotokoll();
}
