using System.Security.Cryptography;
using System.Text.Json;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testsprache.Keys;

internal sealed partial class EigeneKeys
{
    public async Task DannBleibenHerkunftUndKoerpergrenzenWirksamAsync()
    {
        const string herkunft = "https://fremde-probe.example";
        const string name = """{"name":"Grenzprobe"}""";
        var vorher = await _api.ListeAsync(mi);
        Assert.That(vorher.Status, Is.EqualTo(200));
        var nieBenutzt = (await LiesKeysAsync(mi)).Single();
        PruefeNieBenutzt(nieBenutzt);
        var fremd = await _api.SendeAnlageAsync(name, mi, autorisierung: Bearer, herkunft: herkunft);
        ApiKeyApi.PruefeAbgewiesen(fremd, 403, "herkunft.unzulaessig");
        var crossSite = await _api.SendeAnlageAsync(name, mi, autorisierung: Bearer, abrufStelle: "cross-site");
        ApiKeyApi.PruefeAbgewiesen(crossSite, 403, "herkunft.unzulaessig");
        var vorabanfrage = await _api.VorabanfrageAsync(herkunft);
        Assert.That(vorabanfrage.Kopfzeilen, Has.None.StartWith("access-control-allow-"));
        ApiKeyApi.PruefeAbgewiesen(await _api.SendeAnlageAsync(name, mi, "text/plain"), 415, "anfrage.kein-json");
        await _api.PruefeAnlagegroesseVorRumpfAsync(mi, 16 * 1024 + 1);
        foreach (var gestueckelt in new[] { false, true })
        {
            var zuGross = await _api.SendeAnlageAsync(name.PadRight(16 * 1024 + 1), mi, gestueckelt: gestueckelt);
            ApiKeyApi.PruefeAbgewiesen(zuGross, 413, "anfrage.zu-gross");
        }
        foreach (var inhalt in new[] { """{"name":1}""", """{"name":[]}""", """{"name":null}""", "{}", """{"name":"\ud83d"}""",
            """{"name":"a","name":"b"}""", """{"name":"a","weiteresFeld":42}""" })
        {
            ApiKeyApi.PruefeAbgewiesen(await _api.SendeAnlageAsync(inhalt, mi), 400, "anfrage.ungueltig");
        }
        Assert.That((await _api.ListeAsync(mi)).Inhalt, Is.EqualTo(vorher.Inhalt), "Die abgewiesenen Anlagen ändern auch die Nutzung nicht.");

        var fruehestens = LaufendeMinute();
        var werVonFremd = await _api.FrageWerVonFremderHerkunftAsync(Bearer, herkunft);
        var spaetestens = LaufendeMinute();
        PruefeMiMitKey(werVonFremd);
        Assert.That(werVonFremd.Kopfzeilen, Has.None.StartWith("access-control-allow-"));
        var benutzt = (await LiesKeysAsync(mi)).Single();
        Assert.That(KeyfelderOhneNutzung(benutzt), Is.EqualTo(KeyfelderOhneNutzung(nieBenutzt)));
        PruefeNutzung(benutzt, "mi", fruehestens, spaetestens);
        await MiLegtKeyAnAsync("<b>Beschriftung</b>");
        var liste = await _api.ListeAsync(mi);
        using var dokument = JsonDocument.Parse(liste.Inhalt);
        Assert.That(dokument.RootElement.GetProperty("keys").EnumerateArray().Select(key => key.GetProperty("name").GetString()),
            Does.Contain("<b>Beschriftung</b>"));
    }

    public async Task DannBestimmtDerServerDieAnlagefelderAsync()
    {
        var testwert = "kbe_" + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(22))[..43];
        var fremdeId = Guid.NewGuid();
        var json = JsonSerializer.Serialize(new
        {
            name = "factory", schluessel = testwert, id = fremdeId, benutzerId = 3, angelegtAm = "2000-01-01"
        });

        var angelegt = await _api.SendeAnlageAsync(json, mi);

        Assert.That(angelegt.Status, Is.EqualTo(201));
        _id = Textfeld(angelegt, "id");
        _schluessel = Textfeld(angelegt, "schluessel");
        Assert.That(_schluessel != testwert, Is.True);
        Assert.That(Guid.Parse(_id), Is.Not.EqualTo(fremdeId));
        Assert.That(DateTimeOffset.Parse(Textfeld(angelegt, "angelegtAm")).Year, Is.GreaterThan(2000));
        ApiKeyApi.PruefeAbgewiesen(await _api.FrageWerAsync($"Bearer {testwert}"), 401, "anmeldung.erforderlich");
        await DannSiehtNurMiDenKeyeintragAsync("factory");
    }

    public async Task DannSindDiePflegewegeBeschriebenAsync()
    {
        var antwort = await _api.EndpunktlisteAsync();
        Assert.That(antwort.Status, Is.EqualTo(200));
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var wege = dokument.RootElement.GetProperty("endpunkte").EnumerateArray();
        var keyWege = wege.Where(weg => weg.GetProperty("pfad").GetString() == "/api/wer/keys");
        Assert.That(keyWege.Select(weg => weg.GetProperty("methode").GetString()), Is.EquivalentTo(new[] { "GET", "POST" }));
    }

    public async Task DannBleibenPfadUndMethodenvariantenGeschlossenAsync()
    {
        var vorher = await LiesSchutzbestandAsync();
        foreach (var aufruf in _api.RufePfadUndMethodenvariantenAsync(Bearer))
        {
            var antwort = await aufruf;
            Assert.That(antwort.Status, Is.AnyOf(400, 403, 404, 405));
            if (antwort.Status == 400)
            {
                Assert.That(antwort.Inhalt, Is.EqualTo("{\"fehler\":\"pfad.ungueltig\"}"), "400 gibt es hier nur für das Punktsegment");
            }

            Assert.That(antwort.GesetzteCookies, Is.Empty);
        }
        Assert.That(await LiesSchutzbestandAsync() == vorher, Is.True);
    }

    private async Task<string> LiesSchutzbestandAsync()
    {
        await using var verbindung = new SqlConnection(datenbank.Verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            SELECT CONCAT(
                (SELECT KeyId, SchluesselHash, Name FROM dbo.ApiKey ORDER BY Id FOR JSON PATH),
                (SELECT IdHash, BenutzerId FROM dbo.Sitzung ORDER BY IdHash FOR JSON PATH),
                (SELECT Id, PasswortHash FROM dbo.Benutzer ORDER BY Id FOR JSON PATH),
                (SELECT s.Schluessel, e.Farbe FROM dbo.Signal s LEFT JOIN dbo.Signaleinrichtung e ON e.SignalId = s.Id ORDER BY s.Schluessel FOR JSON PATH));
            """;
        return (string)(await befehl.ExecuteScalarAsync())!;
    }

    private async Task<int> ZaehleSitzungenAsync()
    {
        await using var verbindung = new SqlConnection(datenbank.Verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = "SELECT COUNT(*) FROM dbo.Sitzung;";
        return (int)(await befehl.ExecuteScalarAsync())!;
    }
}
