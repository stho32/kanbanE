using System.Text;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

// Testwelt der Angriffsmatrix I0201 (Abschnitt „Testwelt“): Anwendungen gw (Id 1), 5 (Id 2), kd (Id 3, mit Repository-Text), kdabcdef (Id 4),
// Personen kx und kd (Agenten, gleich lautend), die Aufgaben aus R00078 K2 auf „Entwicklung“ und „Geheim kd:I0099“ mit Herkunft kd:I0050 auf
// „Personal“. Für den Superadmin ergibt das 3/3/1 Folgen. Der Ausgangszustand entsteht nur über die Wege der Anwendung.
internal sealed partial class AufgabeLesen
{
    public const string Geheim = "Geheim kd:I0099";

    private const string Json = "application/json";

    public Guid Suche { get; private set; }

    public AnwendungsregisterApi Anwendungen => new(_welt.Instanz);

    public string Verbindung => _welt.Testdatenbank;

    public static async Task<AufgabeLesen> GegebenDieMatrixweltAsync()
    {
        var fall = await GegebenDieTestweltAsync(Geheim);
        try
        {
            await fall.GegebenDieAnwendungenDerMatrixAsync();
            await fall.GegebenDieAgentenKxUndKdAsync();
            await fall.GegebenDieAufgabenDerMatrixAsync();
            return fall;
        }
        catch
        {
            await fall.DisposeAsync();
            throw;
        }
    }

    public Task<Apiantwort> FolgenAsync(string? cookie, string kuerzelImPfad, string neu, string? autorisierung = null) =>
        Anwendungen.LiesKuerzelfolgenAsync(cookie, kuerzelImPfad, neu, autorisierung);

    public Task<Apiantwort> WechselAsync(string? cookie, string kuerzelImPfad, string neu, string? bestaetigung = "true",
        string? autorisierung = null) =>
        Anwendungen.WechsleKuerzelAsync(cookie, kuerzelImPfad, neu, bestaetigung, autorisierung);

    // Das Request-Target geht Byte für Byte hinaus (Matrix „L2 roh“): HttpClient und Uri würden Dekodierung und Punktsegmente verändern.
    public Task<Rohantwort> RohAnwendungenAsync(string methode, string ziel, string? cookie, string? rumpf = null, params string[] kopfzeilen)
    {
        var zeilen = new List<string>(kopfzeilen) { "Accept: application/json" };
        if (cookie is not null)
        {
            zeilen.Add($"Cookie: {cookie}");
        }

        if (rumpf is not null)
        {
            zeilen.Add("Content-Type: application/json");
        }

        return _welt.Instanz.SendeRohMitMethodeAsync(methode, ziel, zeilen, rumpf);
    }

    public Task<Rohantwort> SendeRohAsync(string methode, string ziel, IReadOnlyList<string> kopfzeilen, string? rumpf) =>
        _welt.Instanz.SendeRohMitMethodeAsync(methode, ziel, kopfzeilen, rumpf);

    public Task<Rohantwort> RohOhneKoerperAsync(string methode, string ziel, string cookie, params string[] kopfzeilen) =>
        RohAnwendungenAsync(methode, ziel, cookie, null, kopfzeilen);

    public async Task<string> KeyDesSuperadminAsync()
    {
        var antwort = await new ApiKeyApi(_welt.Instanz).LegeAnAsync("matrixprobe", Superadmin);
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        return "Bearer " + json.RootElement.GetProperty("schluessel").GetString();
    }

    public async Task<string> GegebenDerSuperadminStehtUnterPasswortpflichtAsync()
    {
        var cookie = Superadmin;
        await Passwortpflichtsetzer.SetzeBeiBestehenderSitzungAsync(Verbindung, "superadmin");
        return cookie;
    }

    public Task<string?> NurKopfOhneRumpfAsync(string cookie, string ziel, int laenge) =>
        _welt.Instanz.SendeNurKopfAsync(ziel, cookie, laenge, "PUT");

    public async Task<IReadOnlyList<Registerzeile>> RegisterzeilenAsync() => await Anwendungsbestand.RegisterAsync(Verbindung);

    public async Task<int> AnwendungIdVonAsync(string kuerzel) => await Anwendungsbestand.AnwendungIdAsync(Verbindung, kuerzel);

    public Task<IReadOnlyDictionary<string, string>> StandAsync() => Anwendungsbestand.StandAsync(Verbindung);

    public async Task<Apiantwort> PersonWechselAsync(string kuerzel, string neu) =>
        await _welt.Instanz.SendeAsync(KuerzelApi.Wechsel(kuerzel, KuerzelApi.Bestaetigt(neu), Superadmin));

    public async Task<Apiantwort> LegePersonAnAsync(string kuerzel, string name)
    {
        var antwort = await new PersonenApi(_welt.Instanz, Superadmin)
            .SendeAsync(JsonSerializer.Serialize(new { kuerzel, name, art = "agent" }), Superadmin);
        return antwort;
    }

    public async Task<IReadOnlyList<string>> HerkunftDerAufgabeAsync(Guid aufgabe)
    {
        var antwort = await WennGelesenWirdAsync(Superadmin, aufgabe.ToString("D"));
        var stand = DannIstGelesen(antwort);
        return Herkunft(stand);
    }

    public async Task<IReadOnlyList<Anwendungszeile>> AnwendungenAsync() => await Anwendungen.LiesAsync(Superadmin);

    public async Task SetzeGeheimeAufgabeOhneKdAsync()
    {
        await Anwendungsbestand.SetzeDirektAsync(Verbindung,
            $"UPDATE dbo.Aufgabe SET Titel = N'Geheim ohne Bezug' WHERE Id = '{Gehalt}'; DELETE FROM dbo.AufgabeHerkunft WHERE AufgabeId = '{Gehalt}';");
    }

    public static string Abdruck(Apiantwort antwort) =>
        $"{antwort.Status}|{string.Join(';', antwort.Kopfzeilen.Where(zeile => !zeile.StartsWith("date:", StringComparison.Ordinal)).Order(StringComparer.Ordinal))}|{antwort.Inhalt.Length}|{antwort.Inhalt}";

    public static string Abdruck(Rohantwort antwort) =>
        $"{antwort.Status}|{string.Join(';', antwort.VergleichbareKopfzeilen)}|{antwort.Koerper.Length}|{Encoding.UTF8.GetString(antwort.Koerper)}";

    private async Task GegebenDieAnwendungenDerMatrixAsync()
    {
        foreach (var anwendung in new Anwendungszeile[]
                 {
                     new("gw", "gitreviewA", null), new("5", "Fünf", null),
                     new("kd", "kanbanD", "ssh://host/kanbanD"), new("kdabcdef", "Acht", null)
                 })
        {
            var angelegt = await Anwendungen.LegeAnAsync(Superadmin, anwendung);
            Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        }
    }

    private async Task GegebenDieAgentenKxUndKdAsync()
    {
        foreach (var kuerzel in new[] { "kx", "kd" })
        {
            var antwort = await LegePersonAnAsync(kuerzel, $"Agent {kuerzel}");
            PersonenApi.PruefeAngelegt(antwort, kuerzel, $"Agent {kuerzel}", "agent");
        }
    }

    private async Task GegebenDieAufgabenDerMatrixAsync()
    {
        var mi = await MiAsync();
        await GegebenDieHerkunftAsync(Login, "kd%3AI0007");
        await GegebenDieHerkunftAsync(Login, "kd%3AI0008");
        Suche = await LegeAnAsync(mi, "Suche verbessern", AufgabeAnlegen.Board, "Zu erledigen");
        var beschreibung = await WennBeschreibungGespeichertWirdAsync(mi, Suche, "Siehe KD:I0012, danach kd:I0013.", 1);
        Assert.That(beschreibung.Status, Is.EqualTo(200), beschreibung.Inhalt);
        await GegebenDieHerkunftAsync(Suche, "kd%3AI0009");
        foreach (var titel in new[] { "kd:I0010 Export prüfen", "ckd:I0001 prüfen", "kd I0007 nachziehen" })
        {
            await LegeAnAsync(mi, titel, AufgabeAnlegen.Board, "Zu erledigen");
        }

        var info = await _welt.Instanz.SendeAsync(new Apianfrage(HttpMethod.Put, $"/api/boards/{AufgabeAnlegen.Board}/info",
            JsonSerializer.Serialize(new { text = "Release-Notizen: kd:2.1" }), Json, Superadmin));
        Assert.That(info.Status, Is.EqualTo(200), info.Inhalt);
        await GegebenDieHerkunftAsync(Gehalt, "kd%3AI0050");
    }
}
