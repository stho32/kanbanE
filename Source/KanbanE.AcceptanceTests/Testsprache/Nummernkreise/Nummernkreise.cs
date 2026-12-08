using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Nummernkreise;

// Testsprache „Boardübergreifende Nummernkreise“ (R00100): eine eingerichtete Instanz mit Superadmin `sa`, `mi` mit `bearbeiten` auf „Einkauf“, den Boards „Einkauf“
// (mit den Aufgaben einkauf#1 und einkauf#2) und „Vertrieb“. Gegeben, Wenn und Dann gehen über die Wege der Anwendung; Pfade und Felder stehen im Treiber.
internal sealed class Nummernkreise : IAsyncDisposable
{
    public const string Einkauf = "einkauf";
    public const string Vertrieb = "vertrieb";

    private readonly SuperadminFestlegen _einrichtung;

    private Nummernkreise(SuperadminFestlegen einrichtung, string sa, string mi)
    {
        _einrichtung = einrichtung;
        Sa = sa;
        Mi = mi;
        Api = new NummernkreiseApi(einrichtung.Instanz);
    }

    public string Sa { get; }

    public string Mi { get; }

    public NummernkreiseApi Api { get; }

    public Testinstanz Instanz => _einrichtung.Instanz;

    public string Verbindung => _einrichtung.Verbindungszeichenfolge;

    public static async Task<Nummernkreise> GegebenEineEingerichteteInstanzAsync()
    {
        var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        try
        {
            var (sa, _) = await EingerichteteInstanz.RichteEinAsync(einrichtung.Instanz);
            await Benutzeranlage.LegeAnAsync(einrichtung.Verbindungszeichenfolge, BenutzerAnlegen.Mi, BenutzerAnlegen.PasswortVonMi);
            var mi = await EingerichteteInstanz.MeldeAnAsync(einrichtung.Instanz, BenutzerAnlegen.Mi, BenutzerAnlegen.PasswortVonMi);
            var welt = new Nummernkreise(einrichtung, sa, mi);
            await welt.LegeBoardAnAsync("Einkauf");
            await welt.LegeBoardAnAsync("Vertrieb");
            await welt.GibMiBearbeitenAsync(Einkauf);
            await welt.GegebenEineAufgabeAsync(Einkauf);
            await welt.GegebenEineAufgabeAsync(Einkauf);
            return welt;
        }
        catch
        {
            await einrichtung.DisposeAsync();
            throw;
        }
    }

    public async Task<string> GegebenEinKeyVonAsync(string cookie)
    {
        var angelegt = await new ApiKeyApi(Instanz).LegeAnAsync($"Kreisprobe {Guid.NewGuid():N}"[..20], cookie);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        return "Bearer " + BenutzerAnlegen.TextfeldAus(angelegt, "schluessel");
    }

    public async Task<Nummer> GegebenEineAufgabeAsync(string slug, string? cookie = null)
    {
        var angelegt = await new AufgabeApi(Instanz).LegeAnAsync(cookie ?? Sa, $"Aufgabe {Guid.NewGuid():N}"[..16], slug);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        return NummerAus(angelegt, "nummer");
    }

    public async Task WennDerSuperadminDenKreisAnlegtAsync(string praefix)
    {
        var antwort = await Api.LegeAnAsync(Sa, praefix);
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
    }

    public async Task<string> WennDerSuperadminDasBoardUmstelltAsync(string slug, string kreis)
    {
        var antwort = await Api.StelleUmAsync(Sa, slug, kreis);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        return antwort.Inhalt;
    }

    public async Task<Nummer> DieAufgabeInderLeseantwortAsync(string kennung)
    {
        var antwort = await new AufgabeApi(Instanz).LiesAsync(Sa, kennung);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        return NummerAus(antwort, "nummer");
    }

    public async Task<(JsonDocument Antwort, Nummer[] Karten)> DasBoardAsync(string slug)
    {
        var antwort = await new BoardApi(Instanz).LiesAsync(slug, Sa);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        var dokument = JsonDocument.Parse(antwort.Inhalt);
        var karten = new List<Nummer>();
        foreach (var spalte in dokument.RootElement.GetProperty("spalten").EnumerateArray())
        {
            foreach (var karte in spalte.GetProperty("karten").EnumerateArray())
            {
                karten.Add(NummernkreiseApi.LiesNummer(karte.GetProperty("nummer")));
            }
        }

        return (dokument, [.. karten]);
    }

    public static Nummer NummerAus(Apiantwort antwort, string feld)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return NummernkreiseApi.LiesNummer(dokument.RootElement.GetProperty(feld));
    }

    public static string KennungAus(Apiantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty("id").GetString()!;
    }

    // Gegeben NUM mit `anzahl` Boards (Einkauf plus „Zeug 0001“ ff.) und ZWEI mit Vertrieb.
    public async Task GegebenNumMitBoardsAsync(int anzahl)
    {
        await WennDerSuperadminDenKreisAnlegtAsync("NUM");
        await WennDerSuperadminDenKreisAnlegtAsync("ZWEI");
        await WennDerSuperadminDasBoardUmstelltAsync(Einkauf, "NUM");
        await WennDerSuperadminDasBoardUmstelltAsync(Vertrieb, "ZWEI");
        await Nummernkreisbestand.LegeBoardsImKreisAnAsync(Verbindung, "NUM", anzahl - 1);
    }

    public Task GegebenWeitereBoardsAsync(int anzahl) => Nummernkreisbestand.LegeBoardsAnAsync(Verbindung, anzahl);

    public Task<Anmeldeseite> MeldeSuperadminImBrowserAnAsync(bool dunkel, int breite) =>
        MeldeImBrowserAnAsync(BenutzerAnlegen.Superadmin, SuperadminFestlegen.Beispielpasswort, dunkel, breite);

    public Task<string> ZustandAsync() => Nummernkreisbestand.ZustandAsync(Verbindung);

    public async ValueTask DisposeAsync() => await _einrichtung.DisposeAsync();

    private async Task<Anmeldeseite> MeldeImBrowserAnAsync(string anmeldename, string passwort, bool dunkel, int breite)
    {
        var seite = await Instanz.StarteAnmeldeseiteAsync(new Darstellung(breite < 600, dunkel));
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

    private async Task LegeBoardAnAsync(string titel)
    {
        var angelegt = await new BoardApi(Instanz).LegeAnAsync(titel, Sa);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
    }

    private async Task GibMiBearbeitenAsync(string slug)
    {
        var gesetzt = await Instanz.SendeAsync(RechteApi.Setze(slug, BenutzerAnlegen.Mi, RechteApi.Stufe("bearbeiten"), Sa));
        Assert.That(gesetzt.Status, Is.EqualTo(200), gesetzt.Inhalt);
    }
}
