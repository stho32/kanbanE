using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testsprache.Keys;

internal sealed partial class EigeneKeys(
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
        Assert.That(eintrag.EnumerateObject().Select(feld => feld.Name),
            Is.EquivalentTo(new[] { "name", "id", "angelegtAm", "zuletztBenutztAm", "zuletztAls" }));
        Assert.That(eintrag.GetProperty("zuletztBenutztAm").ValueKind, Is.EqualTo(JsonValueKind.Null));
        Assert.That(eintrag.GetProperty("zuletztAls").ValueKind, Is.EqualTo(JsonValueKind.Null));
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

    public async Task DannSindWeitereKeysEindeutigUndBleibenPrivatAsync()
    {
        var erster = _schluessel;
        await MiLegtKeyAnAsync("Sensor");
        var zweiter = _schluessel;
        await MiLegtKeyAnAsync("Bericht");
        Assert.That(erster != zweiter && erster != _schluessel && zweiter != _schluessel, Is.True);
        Assert.That(await AnzahlKeysAsync(mi), Is.EqualTo(3));
        Assert.That(await AnzahlKeysAsync(jb), Is.Zero);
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
        var vorher = await ZaehleSitzungenAsync();
        for (var nummer = 0; nummer < 10; nummer++)
        {
            var antwort = await _api.FrageWerAsync(Bearer);
            PruefeMiMitKey(antwort);
        }
        PruefeMiMitKey(await _api.FrageWerAsync($"bearer {_schluessel}"));
        PruefeMiMitKey(await _api.FrageWerAsync($"BEARER {_schluessel}"));
        PruefeMiMitKey(await _api.FrageWerAsync(Bearer, jb));
        Assert.That(await ZaehleSitzungenAsync(), Is.EqualTo(vorher));
    }

    public async Task DannSindUngueltigeAusweiseGleichwertigAsync()
    {
        var ohneAusweis = await _api.FrageWerAsync();
        ApiKeyApi.PruefeAbgewiesen(ohneAusweis, 401, "anmeldung.erforderlich");
        foreach (var kopf in new[] { Erfunden(), $"Bearer {_schluessel[..^1]}", $"Basic {_schluessel}", "",
            $"Token {_schluessel}", "Bearer", "Bearer ", $"Bearer  {_schluessel}", $"Bearer\t{_schluessel}",
            $"Bearer {_schluessel} x", $"Bearer {mi[(mi.IndexOf('=') + 1)..]}", $"{Bearer}, {Bearer}" })
        {
            PruefeGleicheAbweisung(await _api.FrageWerAsync(kopf, mi), ohneAusweis);
        }
        var jbKey = await _api.LegeAnAsync("Jb-Probe", jb);
        Assert.That(jbKey.Status, Is.EqualTo(201));
        var jbBearer = $"Bearer {Textfeld(jbKey, "schluessel")}";
        var rohOhneAusweis = await _api.FrageWerRohOhneAusweisAsync();
        Assert.That(rohOhneAusweis.Status, Is.EqualTo(401));
        foreach (var werte in new[] { (Bearer, Erfunden()), (Erfunden(), Bearer), (jbBearer, Bearer), (Bearer, Bearer) })
        {
            foreach (var cookie in new[] { null, mi })
            {
                var roh = await _api.FrageWerMitZweiAuthorizationZeilenAsync(werte.Item1, werte.Item2, cookie);
                PruefeGleicheRohabweisung(roh, rohOhneAusweis);
            }
        }
        foreach (var aufruf in _api.FrageWerAndersAsync(_schluessel))
        {
            PruefeGleicheAbweisung(await aufruf, ohneAusweis);
        }
    }

    public async Task DannBleibenSitzungswegeGeschlossenAsync()
    {
        var adminKey = await _api.LegeAnAsync("admin", superadmin);
        Assert.That(adminKey.Status, Is.EqualTo(201));
        var adminBearer = $"Bearer {Textfeld(adminKey, "schluessel")}";
        var adminAuskunft = await _api.FrageWerAsync(adminBearer);
        using var wer = JsonDocument.Parse(adminAuskunft.Inhalt);
        Assert.That(adminAuskunft.Status, Is.EqualTo(200));
        Assert.That(wer.RootElement.GetProperty("darfSignalePflegen").GetBoolean(), Is.False);
        var vorher = (await LiesKeysAsync(mi)).Single();
        PruefeNieBenutzt(vorher);
        var zustand = await LiesSchutzbestandAsync();
        var ersteAbweisung = LaufendeMinute();
        foreach (var aufruf in _api.RufeSitzungswegeAsync(Bearer, adminBearer))
        {
            ApiKeyApi.PruefeAbgewiesen(await aufruf, 403, "anmeldung.sitzung-erforderlich");
        }
        var letzteAbweisung = LaufendeMinute();
        var nachher = (await LiesKeysAsync(mi)).Single();
        Assert.That(KeyfelderOhneNutzung(nachher), Is.EqualTo(KeyfelderOhneNutzung(vorher)));
        PruefeNutzung(nachher, null, ersteAbweisung, letzteAbweisung);
        Assert.That((await _api.FrageWerAsync(cookie: mi)).Status, Is.EqualTo(200));
        await _api.PruefeAbweisungVorRumpfAsync(Bearer, mi);
        ApiKeyApi.PruefeAbgewiesen(await _api.PasswortMitKeyAsync(Erfunden(), "{", "text/plain"), 401, "anmeldung.erforderlich");
        ApiKeyApi.PruefeAbgewiesen(await _api.PasswortMitKeyAsync(Bearer, new string('a', 20 * 1024), "text/plain"),
            403, "anmeldung.sitzung-erforderlich");
        Assert.That(await LiesSchutzbestandAsync() == zustand, Is.True, "Keys, Sitzungen, Passwort und Signale bleiben gleich.");
        await _api.PruefeSitzungswegeMitSitzungAsync(mi, superadmin);
    }

    public async Task DannSindGenauWerUndDieLesewegeFuerKeysGeoeffnetAsync()
    {
        var wege = instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "api.endpunkt").ToArray();
        Assert.That(wege, Has.Length.GreaterThanOrEqualTo(20));
        Assert.That(wege.All(weg => weg.Text("zugangsgrenze") is "anonym" or "sitzung" or "auch-key"), Is.True);
        var keyWege = wege.Where(weg => weg.Text("zugangsgrenze") == "auch-key")
            .Select(weg => $"{weg.Text("methode")} {weg.Text("pfad")}");
        Assert.That(keyWege, Is.EquivalentTo(new[]
        {
            "GET /api/wer", "GET /api/benutzer-suche", "GET /api/personen", "GET /api/personen-suche",
            "GET /api/anwendungen", "GET /api/anwendungen/{kuerzel}", "GET /api/git-remotes", "* /api/{**rest}",
            // R00098 K1, K4: die Vorgabe „Transkripte erfassen“ und der geltende Wert eines Boards lesen auch Agenten mit Key; das Setzen bleibt Sitzungsweg.
            "GET /api/transkripte/vorgabe", "GET /api/boards/{slug}/transkripte", "GET /api/boards/{slug}/berichtsbasis",
            // I0079 R00129 K2: die Termine eines Boards lesen auch Agenten mit Key; Setzen: seit I0046 auch der Key als eigene Person.
            "GET /api/boards/{slug}/termine",
            // I0043 R00157: die Spaltenwechsel eines Boards lesen auch Agenten mit Key.
            "GET /api/boards/{slug}/spaltenwechsel",
            // I0074 R00165: die Liste der Reservierungen eines Boards liest auch der Agent mit Key (`.AuchMitKey()`); Freigeben bleibt der Weg von I0037.
            "GET /api/boards/{slug}/reservierungen",
            // I0081 R00131: die Fever-Einstellung eines Boards lesen auch Agenten mit Key; Setzen (PATCH) bleibt Sitzungsweg.
            "GET /api/boards/{slug}/fever",
            // R00132 (I0078) fügt keinen Key-Weg hinzu: Binden und Lösen sind Sitzungswege, die Anwendungen des Boards liest der Key mit dem Board selbst (GET /api/boards/{slug}).
            // I0031 F0046: die sechs Lesewege der Boards und Aufgaben (R00103 K3).
            "GET /api/boards", "GET /api/boards/{slug}", "GET /api/boards/{slug}/spalten/{id}/karten", "GET /api/boards/{slug}/info",
            "GET /api/aufgaben/{guid}", "GET /api/aufgaben/{guid}/kommentare", "GET /api/aufgaben/{guid}/verlauf",
            // I0031 F0047: die 19 Schreibwege (R00103 K13).
            "POST /api/boards", "POST /api/boards/{slug}/bewegen", "PUT /api/boards/{slug}/info", "POST /api/aufgaben", "PATCH /api/aufgaben/{guid}",
            "PUT /api/aufgaben/{guid}/herkunft/{element}", "DELETE /api/aufgaben/{guid}/herkunft/{element}", "PUT /api/aufgaben/{guid}/signale/{schluessel}",
            "DELETE /api/aufgaben/{guid}/signale/{schluessel}", "PUT /api/aufgaben/{guid}/zustaendige/{kuerzel}",
            "DELETE /api/aufgaben/{guid}/zustaendige/{kuerzel}", "POST /api/aufgaben/{guid}/kommentare", "POST /api/aufgaben/{guid}/teilaufgaben",
            "PATCH /api/aufgaben/{guid}/teilaufgaben/{id}", "DELETE /api/aufgaben/{guid}/teilaufgaben/{id}",
            "POST /api/aufgaben/{guid}/teilaufgaben/entfernen", "POST /api/aufgaben/{guid}/teilaufgaben/wiederherstellen",
            "POST /api/aufgaben/{guid}/teilaufgaben/{id}/ausgliedern", "POST /api/personen",
            "PUT /api/aufgaben/{guid}/fortschritt", "DELETE /api/aufgaben/{guid}/fortschritt",
            // I0109 R00166: die vier Wege der Abhängigkeiten laufen mit Sitzung und mit Key.
            "PUT /api/aufgaben/{guid}/braucht/{vorgaenger}", "DELETE /api/aufgaben/{guid}/braucht/{vorgaenger}",
            "PUT /api/aufgaben/{guid}/verwandt/{andere}", "DELETE /api/aufgaben/{guid}/verwandt/{andere}",
            // I0098 R00154 (ADR-0108): die Aufgabe ohne Board anlegen läuft mit Sitzung und mit Key.
            "POST /api/aufgaben/ohne-board",
            // I0122: Commit-Verweise hinterlegen (R00138) liest und schreibt mit Sitzung und mit Key.
            "POST /api/aufgaben/{guid}/commits",
            // I0238 F0056: der Ereignisstrom liest auch mit Key (R00107 K2, ADR-0068).
            "GET /api/ereignisse",
            // I0035 R00143: die Aufgabenliste und die Adresse über Kreis und Nummer lesen auch mit Key (ADR-0097); Schreiben gibt es hier nicht.
            "GET /api/aufgaben", "GET /api/aufgaben/{kreis}/{nummer}",
            // I0037 R00145 (ADR-0099): Reservieren und Freigeben einer Aufgabe laufen absichtlich auch mit Key (`.AuchMitKey()`); der Agent reserviert mit seiner Instanzkennung.
            "POST /api/aufgaben/{guid}/reservierung", "DELETE /api/aufgaben/{guid}/reservierung",
            // I0038 R00156 (ADR-0110): die nächste freie Karte ziehen läuft absichtlich auch mit Key; der Agent zieht mit seiner Instanzkennung.
            "POST /api/boards/{slug}/ziehen",
            // I0046 R00147 (ADR-0101): die 14 Einstellungswege, die der Key als eigene Person bedient (nie ein Agent: 403 agent.einstellung-gesperrt).
            "POST /api/boards/{slug}/spalten", "PUT /api/boards/{slug}/spalten/{id}/name", "PUT /api/boards/{slug}/spalten/{id}/stelle", "PATCH /api/boards/{slug}/spalten/{id}/einstellungen", "DELETE /api/boards/{slug}/spalten/{id}",
            "POST /api/boards/{slug}/klassen", "PUT /api/boards/{slug}/klassen/{schluessel}", "DELETE /api/boards/{slug}/klassen/{schluessel}", "PUT /api/boards/{slug}/klassenquelle",
            "POST /api/boards/{slug}/termine", "PUT /api/boards/{slug}/termine/{id}", "DELETE /api/boards/{slug}/termine/{id}",
            "PUT /api/boards/{slug}/rechte/{kuerzel}", "DELETE /api/boards/{slug}/rechte/{kuerzel}",
            // I0036 R00144 (ADR-0098): viele Aufgaben in einer Transaktion ändern, mit Sitzung und mit Key; die Rechte prüft der Interactor je Eintrag.
            "PATCH /api/aufgaben",
            // I0096 R00171: viele Aufgaben aus einer Liste anlegen, mit Sitzung und mit Key.
            "POST /api/aufgaben/mehrere"
        }));
        await MiLegtKeyAnAsync("factory");
        var adminKey = await _api.LegeAnAsync("Routenprobe", superadmin);
        Assert.That(adminKey.Status, Is.EqualTo(201));
        var adminBearer = $"Bearer {Textfeld(adminKey, "schluessel")}";
        var geschuetzt = wege.Where(weg => weg.Text("zugangsgrenze") == "sitzung" || weg.Text("anonym") == "einrichtung");
        var vorher = await LiesSchutzbestandAsync();
        foreach (var weg in geschuetzt)
        {
            var pfad = FalscheMethode.Beispielpfad(weg.Text("pfad")!);
            foreach (var kopf in new[] { Bearer, adminBearer })
            {
                var antwort = await _api.RufeWegAsync(weg.Text("methode")!, pfad, kopf);
                ApiKeyApi.PruefeAbgewiesen(antwort, 403, "anmeldung.sitzung-erforderlich");
            }
        }
        Assert.That(await LiesSchutzbestandAsync() == vorher, Is.True);
    }

    public async Task DannBleibtDerKeyAusDemProtokollAsync()
    {
        const string marke = "Marke-Name-28";
        const string suchkontrolle = "Key-Protokoll-Suchkontrolle";
        PruefeMiMitKey(await _api.FrageWerAsync(Bearer));
        ApiKeyApi.PruefeAbgewiesen(await _api.FrageWerAsync(Erfunden()), 401, "anmeldung.erforderlich");
        ApiKeyApi.PruefeAbgewiesen(await _api.FrageWerAsync($"Bearer {_schluessel[..^1]}"), 401, "anmeldung.erforderlich");
        ApiKeyApi.PruefeAbgewiesen(await _api.PasswortMitKeyAsync(Bearer, "{", "application/json"), 403, "anmeldung.sitzung-erforderlich");
        ApiKeyApi.PruefeAbgewiesen(await _api.FrageWerAsync(zusatz: "?key=" + _schluessel), 401, "anmeldung.erforderlich");
        ApiKeyApi.PruefeAbgewiesen(await _api.FrageWerAsync(zusatz: "/" + _schluessel), 401, "anmeldung.erforderlich");
        await PruefeUnveraenderteListeAsync(marke, 409, "key.name-vergeben");
        ApiKeyApi.PruefeAbgewiesen(await _api.FrageWerAsync(zusatz: "/" + suchkontrolle), 401, "anmeldung.erforderlich");
        await instanz.BeendeGeordnetAsync();

        var senken = new[] { instanz.Konsolenausgabe().ToArray(), instanz.RoheDateizeilen().ToArray() };
        foreach (var zeilen in senken)
        {
            Assert.That(zeilen.Count(EnthaeltSchluesselteil), Is.Zero);
            Assert.That(zeilen.Count(zeile => zeile.Contains(marke, StringComparison.Ordinal)), Is.Zero);
            Assert.That(zeilen.Count(zeile => zeile.Contains(suchkontrolle, StringComparison.Ordinal)), Is.GreaterThan(0));
            Assert.That(zeilen.Count(zeile => zeile.Contains("Bearer ", StringComparison.OrdinalIgnoreCase)), Is.Zero);
            var eintraege = zeilen.Select(Protokollzeile.Lies).OfType<Protokollzeile>().ToArray();
            Assert.That(eintraege.Any(zeile => zeile.Ereignis == "key.angelegt" && zeile.Text("keyid") == _id), Is.True);
            var gruende = eintraege.Where(zeile => zeile.Ereignis == "key.abgewiesen").Select(zeile => zeile.Text("grund"));
            Assert.That(gruende, Is.EquivalentTo(new[] { "key.unbekannt", "key.form" }));
            foreach (var status in new[] { 200, 403 })
            {
                Assert.That(eintraege.Any(zeile => zeile.Ereignis == "anfrage.beantwortet" && zeile.Zahl("status") == status
                    && zeile.Text("zugang") == "key" && zeile.Text("keyid") == _id), Is.True);
            }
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

    private static void PruefeGleicheRohabweisung(Rohantwort roh, Rohantwort ohneAusweis)
    {
        Assert.That(roh.Status, Is.EqualTo(401));
        Assert.That(Encoding.UTF8.GetString(roh.Koerper), Is.EqualTo("{\"fehler\":\"anmeldung.erforderlich\"}"));
        Assert.That(roh.Koerper, Is.EqualTo(ohneAusweis.Koerper));
        Assert.That(roh.SetztCookie, Is.False);
        Assert.That(roh.VergleichbareKopfzeilen, Is.EqualTo(ohneAusweis.VergleichbareKopfzeilen));
    }

    private static string Textfeld(Apiantwort antwort, string feld) => BenutzerAnlegen.TextfeldAus(antwort, feld);
}
