using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;

// Testsprache „Rechte vergeben und entziehen“ (R00040): Gegeben über die Wege der Anwendung, Bestände und Nachweise über die Testumgebung.
internal sealed class Rechtevergabe : IAsyncDisposable
{
    public const string Board = "entwicklung";
    public const string MarkeAnmeldename = "marke-login-87";
    public const string Passwort = "rechte-passwort-87";

    private static readonly (string Kuerzel, string Name, string Anmeldename)[] Leute =
    [
        ("mi", "Mira Imhof", "mira"),
        ("ab", "Anna Berg", "anna"),
        ("tk", "Tom Kraus", "tom"),
        ("jb", "Jonas Bauer", MarkeAnmeldename),
        ("jk", "Julia Kern", "julia"),
        ("fr", "Frank Rau", "frank"),
        ("xa", "Xaver Alt", "xaver")
    ];

    private readonly Testdatenbank _datenbank;
    private readonly Testkonfiguration _konfiguration;
    private readonly Dictionary<string, string> _cookieNachKuerzel = [];
    private readonly Dictionary<string, string> _anmeldenameNachKuerzel = [];

    private Rechtevergabe(Testdatenbank datenbank, Testkonfiguration konfiguration, Testinstanz instanz)
    {
        _datenbank = datenbank;
        _konfiguration = konfiguration;
        Instanz = instanz;
    }

    public Testinstanz Instanz { get; }

    public string Verbindung => _datenbank.Verbindungszeichenfolge;

    public static async Task<Rechtevergabe> GegebenEntwicklungVonMiAsync(string? logStufe = null,
        IReadOnlyDictionary<string, string>? umgebung = null)
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(datenbank.Verbindungszeichenfolge, "127.0.0.1", out var port, logStufe: logStufe);
        Rechtevergabe? vergabe = null;
        try
        {
            var instanz = await Testinstanz.StarteAsync(konfiguration, port, umgebung, null);
            vergabe = new Rechtevergabe(datenbank, konfiguration, instanz);
            var (superadmin, _) = await EingerichteteInstanz.RichteEinAsync(instanz);
            vergabe._cookieNachKuerzel.Add("sa", superadmin);
            foreach (var (kuerzel, name, anmeldename) in Leute)
            {
                await Rechtebestand.LegeBenutzerAnAsync(datenbank.Verbindungszeichenfolge, kuerzel, name, anmeldename, Passwort);
                vergabe._cookieNachKuerzel.Add(kuerzel, await EingerichteteInstanz.MeldeAnAsync(instanz, anmeldename, Passwort));
            }

            await vergabe.LegeBoardAnAsync("mi", "Entwicklung");
            return vergabe;
        }
        catch
        {
            if (vergabe is not null)
            {
                await vergabe.DisposeAsync();
            }
            else
            {
                await konfiguration.DisposeAsync();
                await datenbank.DisposeAsync();
            }

            throw;
        }
    }

    public string Cookie(string kuerzel) => _cookieNachKuerzel[kuerzel];

    public async Task GegebenBenutzerAsync(string kuerzel, string name, string? anmeldename = null)
    {
        if (anmeldename is null) anmeldename = "anmeldung-" + kuerzel;
        await Rechtebestand.LegeBenutzerAnAsync(Verbindung, kuerzel, name, anmeldename, Passwort);
        _cookieNachKuerzel.Add(kuerzel, await EingerichteteInstanz.MeldeAnAsync(Instanz, anmeldename, Passwort));
        _anmeldenameNachKuerzel.Add(kuerzel, anmeldename);
    }

    public async Task<Anmeldeseite> MeldeImBrowserAnAsync(string kuerzel, bool dunkel = false, int breite = 1120, bool alsTouch = false, string pfad = "/")
    {
        var seite = await Instanz.StarteAnmeldeseiteAsync(new Darstellung(breite < 600 || alsTouch, dunkel));
        try
        {
            await seite.Rechte.StellBreiteEinAsync(breite);
            await seite.OeffneAsync(pfad);
            await seite.MeldeAnAsync(AnmeldenameVon(kuerzel), Passwort);
            await seite.OeffneAsync("/");
            if (kuerzel == "superadmin")
            {
                await seite.MeldeAnAsync(kuerzel, SuperadminFestlegen.Beispielpasswort);
            }
            else
            {
                await seite.MeldeAnAsync(AnmeldenameVon(kuerzel), Passwort);
            }
            return seite;
        }
        catch
        {
            await seite.DisposeAsync();
            throw;
        }
    }

    private string AnmeldenameVon(string kuerzel)
    {
        var hatAnmeldenamen = _anmeldenameNachKuerzel.TryGetValue(kuerzel, out var hinzugefuegterName);
        if (hatAnmeldenamen) return hinzugefuegterName!;
        foreach (var (eigenesKuerzel, _, anmeldename) in Leute)
        {
            if (eigenesKuerzel == kuerzel)
            {
                return anmeldename;
            }
        }

        return "anmeldung-" + kuerzel;
    }

    public async Task LegeBoardAnAsync(string kuerzel, string titel)
    {
        var angelegt = await SendeAsync(new Apianfrage(HttpMethod.Post, "/api/boards", JsonSerializer.Serialize(new { titel }), RechteApi.Json,
            Cookie(kuerzel)));
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
    }

    public async Task GegebenHatAsync(string kuerzel, string stufe)
    {
        var gesetzt = await WennGibtAsync("mi", kuerzel, stufe);
        Assert.That(gesetzt.Status, Is.EqualTo(200), $"Gegeben {kuerzel} {stufe}: {gesetzt.Inhalt}");
    }

    public Task<Apiantwort> WennGibtAsync(string wer, string wem, string stufe, string board = Board) =>
        SendeAsync(RechteApi.Setze(board, wem, RechteApi.Stufe(stufe), Cookie(wer)));

    public Task<Apiantwort> WennEntziehtAsync(string wer, string wem, string board = Board) =>
        SendeAsync(RechteApi.Entziehe(board, wem, Cookie(wer)));

    public Task<Apiantwort> WennLiestAsync(string wer, string board = Board) => SendeAsync(RechteApi.Liste(board, Cookie(wer)));

    public Task<Apiantwort> WennDasBoardLiestAsync(string wer) =>
        SendeAsync(new Apianfrage(HttpMethod.Get, $"/api/boards/{Board}", Cookie: Cookie(wer), Accept: RechteApi.Json));

    public async Task<IReadOnlyList<string>> UmschalterVonAsync(string wer)
    {
        var liste = await SendeAsync(new Apianfrage(HttpMethod.Get, "/api/boards?q=" + Board, Cookie: Cookie(wer), Accept: RechteApi.Json));
        Assert.That(liste.Status, Is.EqualTo(200), liste.Inhalt);
        using var dokument = JsonDocument.Parse(liste.Inhalt);
        var slugs = new List<string>();
        foreach (var eintrag in dokument.RootElement.GetProperty("boards").EnumerateArray())
        {
            slugs.Add(eintrag.GetProperty("slug").GetString()!);
        }

        return slugs;
    }

    public async Task<string> KeyVonAsync(string kuerzel)
    {
        var angelegt = await new ApiKeyApi(Instanz).LegeAnAsync("rechte-" + kuerzel, Cookie(kuerzel));
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        return "Bearer " + BenutzerAnlegen.TextfeldAus(angelegt, "schluessel");
    }

    public Task<Apiantwort> SendeAsync(Apianfrage anfrage) => Instanz.SendeAsync(anfrage);

    public Task<string> ZustandAsync() => Rechtebestand.ZustandAsync(Verbindung);

    public Task<IReadOnlyList<Rechtereignis>> RechtereignisseAsync(string board = Board) => Rechtebestand.RechtereignisseAsync(Verbindung, board);

    public Task LiesStromAsync(string wer, Func<Func<Task<Stromrahmen?>>, Task> pruefe, int fristInSekunden = 20) =>
        Instanz.LiesStromrahmenAsync($"/api/ereignisse?board={Board}", Cookie(wer), pruefe, fristInSekunden);

    // Liefert die Stufe, sobald der Server sie meldet, sonst nach fünf Sekunden die zuletzt gelesene.
    public async Task<string> WarteAufStufeAsync(string kuerzel, string erwartet)
    {
        var ende = DateTime.UtcNow.AddSeconds(5);
        var gelesen = await StufeVonAsync(kuerzel);
        while (gelesen != erwartet && DateTime.UtcNow < ende)
        {
            await Task.Delay(50);
            gelesen = await StufeVonAsync(kuerzel);
        }

        return gelesen;
    }

    private async Task<string> StufeVonAsync(string kuerzel)
    {
        var liste = await WennLiestAsync("mi");
        return RechteApi.Rechte(liste).Single(recht => recht["kuerzel"] == kuerzel)["stufe"];
    }

    // Der Server nennt jeden geöffneten Strom im Protokoll; erst danach erreicht ein Ereignis den Browser sicher.
    public async Task WarteAufOffeneStroemeAsync(int anzahl)
    {
        var ende = DateTime.UtcNow.AddSeconds(15);
        while (DateTime.UtcNow < ende)
        {
            var offen = Instanz.Konsolenprotokoll().Count(zeile => zeile.Ereignis == "strom.geoeffnet");
            if (offen >= anzahl)
            {
                return;
            }

            await Task.Delay(100);
        }

        Assert.Fail($"Es öffneten sich keine {anzahl} Ströme.");
    }

    public static void DannAbgewiesen(Apiantwort antwort, int status, string code, string fall = "")
    {
        Assert.That(antwort.Status, Is.EqualTo(status), $"{fall}: {antwort.Inhalt}");
        Assert.That(antwort.Inhalt, Is.EqualTo($$"""{"fehler":"{{code}}"}"""), fall);
    }

    public async ValueTask DisposeAsync()
    {
        await Instanz.DisposeAsync();
        await _konfiguration.DisposeAsync();
        await _datenbank.DisposeAsync();
    }
}
