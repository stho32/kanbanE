using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Ablage;

// Testsprache „Ablageordner sehen und ändern“ (R00041): eine eingerichtete Instanz mit dem Ablageordner <w>/a.
internal sealed class Ablageverwaltung : IAsyncDisposable
{
    private readonly SuperadminFestlegen _einrichtung;
    private readonly AblageApi _api;

    private Ablageverwaltung(SuperadminFestlegen einrichtung, string sa, string ordnerA, string wegwerfordner)
    {
        _einrichtung = einrichtung;
        _api = new AblageApi(einrichtung.Instanz);
        Sa = sa;
        OrdnerA = ordnerA;
        Wegwerfordner = wegwerfordner;
    }

    public string Sa { get; private set; }
    public string OrdnerA { get; }
    public string Wegwerfordner { get; }
    public AblageApi Api => _api;
    public SuperadminFestlegen Einrichtung => _einrichtung;

    public static async Task<Ablageverwaltung> GegebenEineEingerichteteInstanzAsync(string ordnername = "a", string? logStufe = null)
    {
        var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync(logStufe);
        try
        {
            var sa = await EingerichteteInstanz.LegeNurSuperadminFestAsync(einrichtung.Instanz);
            var wegwerfordner = einrichtung.Instanz.NeuerAblageordner();
            var ordnerA = Path.Combine(wegwerfordner, ordnername);
            Directory.CreateDirectory(ordnerA);
            var festgelegt = await EingerichteteInstanz.SendeAblageAsync(einrichtung.Instanz, ordnerA, sa);
            Assert.That(festgelegt.Status, Is.EqualTo(200), festgelegt.Inhalt);
            return new Ablageverwaltung(einrichtung, sa, ordnerA, wegwerfordner);
        }
        catch
        {
            await einrichtung.DisposeAsync();
            throw;
        }
    }

    public string Ordner(string name)
    {
        var pfad = Path.Combine(Wegwerfordner, name);
        Directory.CreateDirectory(pfad);
        return pfad;
    }

    public async Task<string> MiMeldetSichAnAsync()
    {
        await _einrichtung.LegeBestandsbenutzerAnAsync();
        return await EingerichteteInstanz.MeldeAnAsync(_einrichtung.Instanz, "mi", AnmeldenUndAbmelden.PasswortVonMi);
    }

    public async Task<string> KeyVonAsync(string cookie)
    {
        var angelegt = await new ApiKeyApi(_einrichtung.Instanz).LegeAnAsync($"Ablageprobe {Guid.NewGuid():N}"[..20], cookie);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        using var dokument = JsonDocument.Parse(angelegt.Inhalt);
        return "Bearer " + dokument.RootElement.GetProperty("schluessel").GetString();
    }

    public async Task StarteNeuAsync()
    {
        await _einrichtung.StarteNeuAsync();
        Sa = await EingerichteteInstanz.MeldeAnAsync(_einrichtung.Instanz, "superadmin", SuperadminFestlegen.Beispielpasswort);
    }

    public Task<Anmeldeseite> MeldeSuperadminImBrowserAnAsync(bool dunkel, int breite) =>
        MeldeImBrowserAnAsync("superadmin", SuperadminFestlegen.Beispielpasswort, dunkel, breite);

    public async Task<Anmeldeseite> MeldeImBrowserAnAsync(string anmeldename, string passwort, bool dunkel, int breite)
    {
        var seite = await _einrichtung.Instanz.StarteAnmeldeseiteAsync(new Darstellung(breite < 600, dunkel));
        try
        {
            await seite.Klassen.StellBreiteEinAsync(breite);
            await seite.OeffneAsync("/");
            await seite.MeldeAnAsync(anmeldename, passwort);
            return seite;
        }
        catch
        {
            await seite.DisposeAsync();
            throw;
        }
    }

    public Task<Apiantwort> WennDerSuperadminDenAblageordnerAnsiehtAsync() => _api.LiesAsync(Sa);

    public Task<Apiantwort> WennDerSuperadminAendertAsync(int bisher, string pfad) => _api.AendereAsync(bisher, pfad, Sa);

    public int ZeilenImProtokoll(string ereignis) => _einrichtung.Konsolenprotokoll().Count(zeile => zeile.Ereignis == ereignis);

    public IReadOnlyList<Protokollzeile> Protokoll() => _einrichtung.Konsolenprotokoll();

    public static Ansicht AnsichtAus(Apiantwort antwort)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var wurzel = dokument.RootElement;
        var frueher = new List<(int, string)>();
        foreach (var zeile in wurzel.GetProperty("frueher").EnumerateArray())
        {
            Assert.That(zeile.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(new[] { "id", "pfad", "abgeloestAm" }));
            frueher.Add((zeile.GetProperty("id").GetInt32(), zeile.GetProperty("pfad").GetString()!));
        }

        var festleger = wurzel.GetProperty("festgelegtVon");
        Assert.That(festleger.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(new[] { "id", "kuerzel" }));
        Assert.That(wurzel.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(new[]
            { "id", "pfad", "erreichbar", "schreibbar", "geprueftAm", "festgelegtAm", "festgelegtVon", "frueher" }));
        return new Ansicht(wurzel.GetProperty("id").GetInt32(), wurzel.GetProperty("pfad").GetString()!,
            wurzel.GetProperty("erreichbar").GetBoolean(), wurzel.GetProperty("schreibbar").GetBoolean(),
            wurzel.GetProperty("geprueftAm").ValueKind == JsonValueKind.String, festleger.GetProperty("kuerzel").GetString()!, frueher);
    }

    public async ValueTask DisposeAsync() => await _einrichtung.DisposeAsync();

    internal sealed record Ansicht(int Id, string Pfad, bool Erreichbar, bool Schreibbar, bool HatPruefzeit, string FestgelegtVon,
        List<(int Id, string Pfad)> Frueher);
}
