using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Eingeladener;

// Die Welt der Angriffsmatrix I0089: mi (Administratorin), jb (nur eingeladen, mit Sitzung und Key), tk (bearbeiten), die Anwendung kd, das Signal probe.
// Jeder Fall bekommt ein eigenes Board, auf dem jb nur eingeladen ist; so verbraucht ein zerstörender Weg keinen anderen Fall.
internal sealed class Eingeladenenwelt : IAsyncDisposable
{
    public const string Json = "application/json";
    public const string Anwendung = "kd";
    public const string Signal = "probe";
    private readonly AufgabeAnlegen _welt;
    private string _jbKey = "";
    private int _nummer;

    private Eingeladenenwelt(AufgabeAnlegen welt)
    {
        _welt = welt;
    }

    public string Verbindung => _welt.Testdatenbank;

    public Testinstanz Instanz => _welt.Instanz;

    public AufgabeAnlegen Welt => _welt;

    public string JbBearer => $"Bearer {_jbKey}";

    public static string Koerper(object inhalt) => JsonSerializer.Serialize(inhalt);

    public static async Task<Eingeladenenwelt> GegebenAsync()
    {
        var welt = new Eingeladenenwelt(await AufgabeAnlegen.GegebenMiAufEntwicklungAsync());
        try
        {
            await welt.BereiteAsync();
            return welt;
        }
        catch
        {
            await welt.DisposeAsync();
            throw;
        }
    }

    public async Task<Wegziel> NeuesZielAsync()
    {
        _nummer++;
        var angelegt = await RufeAlsMiAsync("POST", "/api/boards", Koerper(new { titel = $"Fall {_nummer}" }));
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        var slug = JsonDocument.Parse(angelegt.Inhalt).RootElement.GetProperty("slug").GetString()!;
        await Aufgabenbestand.GewaehreAsync(Verbindung, slug, AufgabeAnlegen.Jb, 1);
        var aufgabe = await RufeAlsMiAsync("POST", "/api/aufgaben", Koerper(new { titel = "Login reparieren", board = slug }));
        Assert.That(aufgabe.Status, Is.EqualTo(201), aufgabe.Inhalt);
        return new Wegziel(this, slug, JsonDocument.Parse(aufgabe.Inhalt).RootElement.GetProperty("id").GetGuid());
    }

    public async Task<Apiantwort> RufeAlsMiAsync(string methode, string pfad, string? koerper) =>
        await RufeAsync(methode, pfad, koerper, await _welt.MiAsync(), null);

    public async Task<Apiantwort> RufeAlsJbMitSitzungAsync(string methode, string pfad, string? koerper) =>
        await RufeAsync(methode, pfad, koerper, await _welt.JbAsync(), null);

    public Task<Apiantwort> RufeAlsJbMitKeyAsync(string methode, string pfad, string? koerper) =>
        RufeAsync(methode, pfad, koerper, null, JbBearer);

    public Task<Apiantwort> RufeAsync(string methode, string pfad, string? koerper, string? cookie, string? bearer)
    {
        string? inhaltstyp = null;
        if (koerper is not null)
        {
            inhaltstyp = Json;
        }

        return Instanz.SendeAsync(new Apianfrage(new HttpMethod(methode), pfad, koerper, inhaltstyp, cookie, Autorisierung: bearer, KoerperbytesLesen: true,
            Zusatzkoepfe: Instanzkopf(pfad)));
    }

    // Die Reservierungswege verlangen die Instanz im Kopf (R00145); jeder Aufruf dieser Pfade trägt sie, damit die Abtastungen den Weg wirklich erreichen.
    private static List<KeyValuePair<string, string>>? Instanzkopf(string pfad)
    {
        var istReservierung = pfad.EndsWith("/reservierung", StringComparison.Ordinal) || pfad.EndsWith("/ziehen", StringComparison.Ordinal);
        if (!istReservierung)
        {
            return null;
        }

        return [new("X-KanbanE-Instanz", "wegfall-abtastung")];
    }

    public ValueTask DisposeAsync() => _welt.DisposeAsync();

    private async Task BereiteAsync()
    {
        await _welt.GegebenTkMitBearbeitungsrechtAsync();
        var superadmin = _welt.Superadmin;
        var anwendung = await RufeAsync("POST", "/api/anwendungen", Koerper(new { kuerzel = Anwendung, name = "Probewerkzeug" }), superadmin, null);
        Assert.That(anwendung.Status, Is.EqualTo(201), anwendung.Inhalt);
        var signal = await RufeAsync("POST", "/api/signale", Koerper(new { schluessel = Signal, bezeichnung = "Probe", farbe = "amber" }), superadmin, null);
        Assert.That(signal.Status, Is.EqualTo(201), signal.Inhalt);
        var key = await new ApiKeyApi(Instanz).LegeAnAsync("jb-key", await _welt.JbAsync());
        Assert.That(key.Status, Is.EqualTo(201), key.Inhalt);
        _jbKey = BenutzerAnlegen.TextfeldAus(key, "schluessel");
    }
}
