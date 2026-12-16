using System.Text;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testsprache.Superadmin;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

// Testwelt aus R00042: mi (Mira Imhof) bearbeitet „Entwicklung“, jb ist dort eingeladen, „Personal“ gehört dem Superadmin.
// #1 „Login reparieren“ liegt in „In Arbeit“ bei mi, #2 „Rechnung prüfen“ zusätzlich auf „Personal“, „Gehalt prüfen“ nur auf „Personal“.
internal sealed partial class AufgabeLesen : IAsyncDisposable
{
    public const string NichtGefunden = "{\"fehler\":\"aufgabe.nicht-gefunden\"}";
    public const string Ungueltig = "{\"fehler\":\"aufgabe.ungueltig\"}";

    private readonly AufgabeAnlegen _welt;
    private Abfragenzaehler? _abfragenzaehler;

    private AufgabeLesen(AufgabeAnlegen welt)
    {
        _welt = welt;
    }

    public Guid Login { get; private set; }

    public Guid Rechnung { get; private set; }

    public Guid Gehalt { get; private set; }

    public int SpalteInArbeitVonPersonal { get; private set; }

    private AufgabeApi Api => new(_welt.Instanz);

    public static async Task<AufgabeLesen> GegebenDieTestweltAsync(string gehaltTitel = "Gehalt prüfen", string? logStufe = null)
    {
        var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync(logStufe);
        var fall = new AufgabeLesen(welt);
        try
        {
            await Personenverzeichnisbestand.BenenneAsync(welt.Testdatenbank, AnmeldenUndAbmelden.Mi, "Mira Imhof");
            await welt.GegebenJbHatAufEntwicklungDieStufeAsync(1);
            var personal = await new BoardApi(welt.Instanz).LegeAnAsync("Personal", welt.Superadmin);
            Assert.That(personal.Status, Is.EqualTo(201), personal.Inhalt);
            fall.Login = await fall.LegeAnAsync(await welt.MiAsync(), "Login reparieren", AufgabeAnlegen.Board, "In Arbeit", AnmeldenUndAbmelden.Mi);
            fall.Rechnung = await fall.LegeAnAsync(await welt.MiAsync(), "Rechnung prüfen", AufgabeAnlegen.Board, "Zu erledigen");
            await Zweitplatz.PlatziereAuchAsync(welt.Testdatenbank, fall.Rechnung, "personal", "In Arbeit");
            fall.Gehalt = await fall.LegeAnAsync(welt.Superadmin, gehaltTitel, "personal", "Zu erledigen");
            fall.SpalteInArbeitVonPersonal = await welt.SpalteAsync("personal", "In Arbeit");
            return fall;
        }
        catch
        {
            await welt.DisposeAsync();
            throw;
        }
    }

    // „Gegeben <anleger> hat eine Aufgabe ohne Board angelegt“ (I0128 B1846, ADR-0123): angelegt über den Weg der Anwendung, danach nimmt die Welt die Platzzeile über die Datenbank weg
    // (kein Weg der API tut das, „Von Board nehmen“ ist I0129). Der Anleger ist der Benutzer des Cookies; `zustaendige` sind Kürzel von Personen (sehen darf sie keiner von ihnen).
    public async Task<Guid> GegebenHatEineAufgabeOhneBoardAngelegtAsync(string cookie, string titel, params string[] zustaendige)
    {
        var aufgabe = await LegeAnAsync(cookie, titel, AufgabeAnlegen.Board, "Zu erledigen", zustaendige);
        await Superadminzugang.FuehreAusAsync(_welt.Testdatenbank, $"DELETE FROM dbo.Platz WHERE AufgabeId = '{aufgabe}';");
        var plaetze = await Datenbankleser.LiesIntAsync(_welt.Testdatenbank, $"SELECT COUNT(*) FROM dbo.Platz WHERE AufgabeId = '{aufgabe}';");
        Assert.That(plaetze, Is.Zero, "Vorbedingung: die Aufgabe liegt auf gar keinem Board");
        return aufgabe;
    }

    public Task<string> MiAsync() => _welt.MiAsync();

    public Task<string> JbAsync() => _welt.JbAsync();

    public string Superadmin => _welt.Superadmin;

    public string Testdatenbank => _welt.Testdatenbank;

    public Task<Apiantwort> WennGelesenWirdAsync(string? cookie, string kennung, string? autorisierung = null, string? herkunft = null,
        string? accept = null, IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null) =>
        Api.LiesAsync(cookie, kennung, autorisierung, herkunft, accept, zusatzkoepfe);

    public Task<Apiantwort> WennDieListeGelesenWirdAsync(string? cookie, string abfrage = "", string? autorisierung = null) => Api.LiesListeAsync(cookie, abfrage, autorisierung);

    public Task<Apiantwort> WennMitMethodeGerufenWirdAsync(HttpMethod methode, string? cookie, string kennung, string? inhalt = null) =>
        Api.RufeKennungMitMethodeAsync(methode, cookie, kennung, inhalt);

    public Task<Rohantwort> WennRohGelesenWirdAsync(string pfad, params string[] kopfzeilen) => Api.LiesRohAsync(pfad, kopfzeilen);

    public async Task<string> GegebenMiHatEinenKeyAsync()
    {
        var angelegt = await new ApiKeyApi(_welt.Instanz).LegeAnAsync("factory", await MiAsync());
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        using var json = JsonDocument.Parse(angelegt.Inhalt);
        return "Bearer " + json.RootElement.GetProperty("schluessel").GetString();
    }

    public async Task<string> GegebenJbStehtUnterPasswortpflichtAsync()
    {
        var jb = await JbAsync();
        await Passwortpflichtsetzer.SetzeBeiBestehenderSitzungAsync(_welt.Testdatenbank, AufgabeAnlegen.Jb);
        return jb;
    }

    public Task<long[]> BestandAsync() => _welt.BestandAsync();

    public async Task<IReadOnlyList<Protokollzeile>> LesezeilenAsync(int erwartet)
    {
        await _welt.ProtokollEnthaeltAsync(_ => Lesezeilen().Count >= erwartet);
        return Lesezeilen();
    }

    public IReadOnlyList<Protokollzeile> Lesezeilen() =>
        _welt.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "aufgabe.gelesen").ToList();

    public IReadOnlyList<string> GanzesProtokoll()
    {
        var zeilen = new List<string>(_welt.Konsolenausgabe());
        zeilen.AddRange(_welt.Dateiprotokoll().Select(zeile => zeile.Roh));
        return zeilen;
    }

    public Task<int> BenutzerIdAsync(string anmeldename) => _welt.BenutzerIdAsync(anmeldename);

    public Task<int> PersonIdAsync(string anmeldename) => _welt.PersonIdAsync(anmeldename);

    public static JsonElement DannIstGelesen(Apiantwort antwort)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        DannIstNichtZwischengespeichert(antwort);
        Assert.That(antwort.Kopfzeilen, Has.Some.StartsWith("content-type: application/json"));
        using var json = JsonDocument.Parse(antwort.Inhalt);
        return json.RootElement.Clone();
    }

    public static void DannIstNichtZwischengespeichert(Apiantwort antwort)
    {
        Assert.That(antwort.Kopfzeilen, Has.Some.EqualTo("cache-control: no-store"), $"{antwort.Status} {antwort.Inhalt}");
        Assert.That(antwort.Kopfzeilen, Has.None.StartsWith("etag:").And.None.StartsWith("last-modified:"));
    }

    public static void DannWurdeAbgewiesen(Apiantwort antwort, int status, string fehler)
    {
        AufgabeAnlegen.DannWurdeAbgewiesen(antwort, status, fehler);
        Assert.That(antwort.Inhalt, Is.EqualTo($"{{\"fehler\":\"{fehler}\"}}"), "nur der Code, kein Echo");
        DannIstNichtZwischengespeichert(antwort);
    }

    public static string[] Felder(JsonElement element) =>
        element.EnumerateObject().Select(feld => feld.Name).Order(StringComparer.Ordinal).ToArray();

    public static string[] VergleichbareKopfzeilen(Apiantwort antwort) =>
        antwort.Kopfzeilen.Where(zeile => !zeile.StartsWith("date:", StringComparison.Ordinal)).ToArray();

    public static string Koerper(Apiantwort antwort) => Encoding.UTF8.GetString(antwort.Koerperbytes.Span);

    private async Task<Guid> LegeAnAsync(string cookie, string titel, string board, string spalte, params string[] zustaendige)
    {
        var spalteId = await _welt.SpalteAsync(board, spalte);
        var antwort = await Api.LegeAnAsync(cookie, titel, board, zustaendige, spalteId);
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        return json.RootElement.GetProperty("id").GetGuid();
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_abfragenzaehler is not null)
            {
                await _abfragenzaehler.DisposeAsync();
            }
        }
        finally
        {
            await _welt.DisposeAsync();
        }
    }
}
