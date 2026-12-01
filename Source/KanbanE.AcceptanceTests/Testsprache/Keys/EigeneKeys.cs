using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testsprache.Keys;

internal sealed class EigeneKeys(
    Testdatenbank datenbank, Testkonfiguration konfiguration, Testinstanz instanz,
    string superadmin, string mi, string jb) : IAsyncDisposable
{
    private readonly ApiKeyApi _api = new(instanz);
    private string _schluessel = "";
    private string _id = "";
    private string Bearer => $"Bearer {_schluessel}";

    public static async Task<EigeneKeys> GegebenEingerichtetMitMiUndJbAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(datenbank.Verbindungszeichenfolge, "127.0.0.1",
            out var port, logStufe: "Debug");
        Testinstanz? instanz = null;
        try
        {
            instanz = await Testinstanz.StarteAsync(konfiguration, port, null, null);
            TestContext.Out.WriteLine($"Key-Testinstanz PID={instanz.ProzessId} Port={instanz.Port} DB={datenbank.Name}");
            var (admin, _) = await EingerichteteInstanz.RichteEinAsync(instanz);
            var personen = new PersonenApi(instanz, admin);
            var mi = await personen.RichteBenutzerEinAsync("mi");
            var jb = await personen.RichteBenutzerEinAsync("jb");
            return new EigeneKeys(datenbank, konfiguration, instanz, admin, mi, jb);
        }
        catch
        {
            if (instanz is not null)
            {
                await instanz.DisposeAsync();
            }
            await konfiguration.DisposeAsync();
            await datenbank.DisposeAsync();
            throw;
        }
    }

    public async Task DannHatNiemandKeysAsync()
    {
        Assert.That(await AnzahlKeysAsync(mi), Is.Zero);
        Assert.That(await AnzahlKeysAsync(jb), Is.Zero);
    }

    public async Task MiLegtKeyAnAsync(string name)
    {
        var angelegt = await _api.LegeAnAsync(name, mi);
        Assert.That(angelegt.Status, Is.EqualTo(201));
        Assert.That(angelegt.Kopfzeilen, Has.Some.StartWith("cache-control: no-store"));
        Assert.That(angelegt.Kopfzeilen, Has.None.StartWith("location:"));
        _id = Textfeld(angelegt, "id");
        _schluessel = Textfeld(angelegt, "schluessel");
        Assert.That(_schluessel, Does.Match(@"\Akbe_[A-Za-z0-9_-]{43}\z"));
        Assert.That(Textfeld(angelegt, "name"), Is.EqualTo(name));
        Assert.That(DateTimeOffset.TryParse(Textfeld(angelegt, "angelegtAm"), out _), Is.True);
    }

    public async Task DannSiehtNurMiDenKeyeintragAsync(string name)
    {
        var liste = await _api.ListeAsync(mi);
        Assert.That(liste.Status, Is.EqualTo(200));
        using var dokument = JsonDocument.Parse(liste.Inhalt);
        var eintrag = dokument.RootElement.GetProperty("keys").EnumerateArray().Single();
        Assert.That(eintrag.GetProperty("name").GetString(), Is.EqualTo(name));
        Assert.That(eintrag.GetProperty("id").GetString(), Is.EqualTo(_id));
        Assert.That(eintrag.GetProperty("angelegtAm").TryGetDateTimeOffset(out _), Is.True);
        Assert.That(eintrag.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(new[] { "name", "id", "angelegtAm" }));
        Assert.That(EnthaeltSchluesselteil(liste.Inhalt), Is.False);
        Assert.That(await AnzahlKeysAsync(jb), Is.Zero);
    }

    public async Task DannIstNurDerHashGespeichertAsync()
    {
        await using var verbindung = new SqlConnection(datenbank.Verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            SELECT k.Id, k.KeyId, k.BenutzerId, k.Name, k.SchluesselHash, k.AngelegtAm, k.WiderrufenAm, b.Anmeldename
              FROM dbo.ApiKey k
              JOIN dbo.Benutzer b ON b.Id = k.BenutzerId;
            """;
        await using var leser = await befehl.ExecuteReaderAsync();
        Assert.That(await leser.ReadAsync(), Is.True);
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(_schluessel)));
        Assert.That(leser.GetString(4) == hash, Is.True, "Der gespeicherte Wert muss SHA-256 des ganzen Schlüssels sein.");
        Assert.That(leser.GetString(7), Is.EqualTo("mi"));
        Assert.That(leser.GetGuid(1), Is.EqualTo(Guid.Parse(_id)));
        Assert.That(Enumerable.Range(0, leser.FieldCount).Any(i => EnthaeltSchluesselteil(leser.GetValue(i).ToString()!)), Is.False);
        Assert.That(await leser.ReadAsync(), Is.False);
    }

    public async Task DannWerdenVergebeneUndUngueltigeNamenAbgewiesenAsync()
    {
        await PruefeUnveraenderteListeAsync("  factory  ", 409, "key.name-vergeben");
        foreach (var name in new[] { "", "   ", new string('a', 65), "a\tb", "a\nb", "a\rb", "a\0b", "\u001b", "\u007f", "\u0085" })
        {
            await PruefeUnveraenderteListeAsync(name, 400, "name.ungueltig");
        }
        await MiLegtKeyAnAsync(new string('a', 64));
    }

    public async Task DannHaeltDieObergrenzeAuchGleichzeitigAsync()
    {
        for (var nummer = 2; nummer < 19; nummer++)
        {
            await MiLegtKeyAnAsync($"Vorhanden {nummer}");
        }
        Assert.That(await AnzahlKeysAsync(mi), Is.EqualTo(19));
        var anlagen = Enumerable.Range(1, 20).Select(nummer => _api.LegeAnAsync($"Gleichzeitig {nummer}", mi));
        var antworten = await Task.WhenAll(anlagen);
        Assert.That(antworten.Count(antwort => antwort.Status == 201), Is.EqualTo(1));
        foreach (var antwort in antworten.Where(antwort => antwort.Status != 201))
        {
            ApiKeyApi.PruefeAbgewiesen(antwort, 409, "key.zu-viele");
        }
        Assert.That(await AnzahlKeysAsync(mi), Is.EqualTo(20));
        await PruefeUnveraenderteListeAsync("Ein weiterer", 409, "key.zu-viele");
    }

    public async Task DannHandeltDieFactoryAlsMiOhneSitzungAsync()
    {
        var sitzung = await _api.FrageWerAsync(cookie: mi);
        Assert.That(Textfeld(sitzung, "zugang"), Is.EqualTo("sitzung"));
        for (var nummer = 0; nummer < 10; nummer++)
        {
            var antwort = await _api.FrageWerAsync(Bearer);
            PruefeMiMitKey(antwort);
        }
        PruefeMiMitKey(await _api.FrageWerAsync($"bearer {_schluessel}"));
        PruefeMiMitKey(await _api.FrageWerAsync($"BEARER {_schluessel}"));
        PruefeMiMitKey(await _api.FrageWerAsync(Bearer, jb));
    }

    public async Task DannSindUngueltigeAusweiseGleichwertigAsync()
    {
        var ohneAusweis = await _api.FrageWerAsync();
        ApiKeyApi.PruefeAbgewiesen(ohneAusweis, 401, "anmeldung.erforderlich");
        foreach (var kopf in new[] { Erfunden(), $"Bearer {_schluessel[..^1]}", $"Basic {_schluessel}", "" })
        {
            PruefeGleicheAbweisung(await _api.FrageWerAsync(kopf, mi), ohneAusweis);
        }
        PruefeGleicheAbweisung(await _api.FrageWerAsync(zusatz: "?key=" + _schluessel), ohneAusweis);
    }

    public async Task DannBleibenSitzungswegeGeschlossenAsync()
    {
        var adminKey = await _api.LegeAnAsync("admin", superadmin);
        Assert.That(adminKey.Status, Is.EqualTo(201));
        var adminBearer = $"Bearer {Textfeld(adminKey, "schluessel")}";
        var vorher = (await _api.ListeAsync(mi)).Inhalt;
        foreach (var aufruf in _api.RufeSitzungswegeAsync(Bearer, adminBearer))
        {
            ApiKeyApi.PruefeAbgewiesen(await aufruf, 403, "anmeldung.sitzung-erforderlich");
        }
        Assert.That((await _api.ListeAsync(mi)).Inhalt, Is.EqualTo(vorher));
        Assert.That((await _api.FrageWerAsync(cookie: mi)).Status, Is.EqualTo(200));
    }

    public async Task DannBleibtDerKeyAusDemProtokollAsync()
    {
        const string marke = "Marke-Name-28";
        PruefeMiMitKey(await _api.FrageWerAsync(Bearer));
        ApiKeyApi.PruefeAbgewiesen(await _api.FrageWerAsync(Erfunden()), 401, "anmeldung.erforderlich");
        ApiKeyApi.PruefeAbgewiesen(await _api.FrageWerAsync($"Bearer {_schluessel[..^1]}"), 401, "anmeldung.erforderlich");
        ApiKeyApi.PruefeAbgewiesen(await _api.SendeAnlageAsync("{", null, autorisierung: Bearer), 403, "anmeldung.sitzung-erforderlich");
        await PruefeUnveraenderteListeAsync(marke, 409, "key.name-vergeben");
        await instanz.BeendeGeordnetAsync();

        var senken = new[] { instanz.Konsolenausgabe().ToArray(), instanz.RoheDateizeilen().ToArray() };
        foreach (var zeilen in senken)
        {
            Assert.That(zeilen.Count(EnthaeltSchluesselteil), Is.Zero);
            Assert.That(zeilen.Count(zeile => zeile.Contains(marke, StringComparison.Ordinal)), Is.Zero);
            Assert.That(zeilen.Append(marke).Count(zeile => zeile.Contains(marke, StringComparison.Ordinal)), Is.EqualTo(1));
            Assert.That(zeilen.Any(zeile => zeile.Contains("key.angelegt") && zeile.Contains(_id, StringComparison.OrdinalIgnoreCase)), Is.True);
            Assert.That(zeilen.Any(zeile => zeile.Contains("key.abgewiesen") && zeile.Contains("key.unbekannt")), Is.True);
            Assert.That(zeilen.Any(zeile => zeile.Contains("anfrage.beantwortet") && zeile.Contains(_id, StringComparison.OrdinalIgnoreCase)
                && zeile.Contains("zugang") && zeile.Contains("status")), Is.True);
        }
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await instanz.DisposeAsync();
        }
        finally
        {
            await konfiguration.DisposeAsync();
            await datenbank.DisposeAsync();
        }
    }

    private async Task<int> AnzahlKeysAsync(string cookie)
    {
        var antwort = await _api.ListeAsync(cookie);
        Assert.That(antwort.Status, Is.EqualTo(200));
        using var json = JsonDocument.Parse(antwort.Inhalt);
        return json.RootElement.GetProperty("keys").GetArrayLength();
    }

    private async Task PruefeUnveraenderteListeAsync(string name, int status, string fehler)
    {
        var vorher = (await _api.ListeAsync(mi)).Inhalt;
        var abgewiesen = await _api.LegeAnAsync(name, mi);
        ApiKeyApi.PruefeAbgewiesen(abgewiesen, status, fehler);
        Assert.That(EnthaeltSchluesselteil(abgewiesen.Inhalt), Is.False);
        Assert.That((await _api.ListeAsync(mi)).Inhalt, Is.EqualTo(vorher));
    }

    private bool EnthaeltSchluesselteil(string text) => Enumerable.Range(0, _schluessel.Length - 7)
        .Any(i => text.Contains(_schluessel.AsSpan(i, 8).ToString(), StringComparison.Ordinal));

    private string Erfunden()
    {
        var anderesZeichen = _schluessel[4] == 'A' ? 'B' : 'A';
        return $"Bearer {_schluessel[..4]}{anderesZeichen}{_schluessel[5..]}";
    }

    private static void PruefeMiMitKey(Apiantwort antwort)
    {
        Assert.That(antwort.Status, Is.EqualTo(200));
        Assert.That(Textfeld(antwort, "anmeldename"), Is.EqualTo("mi"));
        Assert.That(Textfeld(antwort, "zugang"), Is.EqualTo("key"));
        Assert.That(antwort.GesetzteCookies, Is.Empty);
    }

    private static void PruefeGleicheAbweisung(Apiantwort antwort, Apiantwort ohneAusweis)
    {
        ApiKeyApi.PruefeAbgewiesen(antwort, 401, "anmeldung.erforderlich");
        Assert.That(antwort.Koerperbytes.ToArray(), Is.EqualTo(ohneAusweis.Koerperbytes.ToArray()));
        static bool IstNichtDate(string kopf) => !kopf.StartsWith("date:", StringComparison.OrdinalIgnoreCase);
        Assert.That(antwort.Kopfzeilen.Where(IstNichtDate), Is.EqualTo(ohneAusweis.Kopfzeilen.Where(IstNichtDate)));
    }

    private static string Textfeld(Apiantwort antwort, string feld) => BenutzerAnlegen.TextfeldAus(antwort, feld);
}
