using System.Text.Json;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Personen;

// Testsprache „Anmeldung für einen abgebildeten Menschen einrichten“ (R00059, I0206): Gegeben der abgebildete Mensch pk „Paula Koch“,
// zuständig an „Login reparieren“ und „Testfall schreiben“; Wenn der Superadmin für pk die Anmeldung pkoch einrichtet; Dann meldet sich pkoch an.
// Ausgangszustand nur über die Wege der Anwendung (Welt von PersonZustand: sa, mi, jb, Agenten entw und arch, hk, tk, „7“).
internal sealed class AnmeldungEinrichten : IAsyncDisposable
{
    public const string Erstpasswort = "Erstpasswort-2026";
    public const string ErsteAufgabe = "Login reparieren probe";
    public const string ZweiteAufgabe = "Testfall schreiben";
    private const string Board = PersonZustand.Board;

    private readonly PersonZustand _welt;
    private readonly Dictionary<string, Guid> _aufgaben;

    private AnmeldungEinrichten(PersonZustand welt, Dictionary<string, Guid> aufgaben)
    {
        _welt = welt;
        _aufgaben = aufgaben;
    }

    public string Superadmin => _welt.Superadmin;

    public string Mi => _welt.Mi;

    public string Jb => _welt.Jb;

    public Testinstanz Instanz => _welt.Instanz;

    public string Verbindung => _welt.Verbindung;

    public PersonZustand Welt => _welt;

    public static async Task<AnmeldungEinrichten> GegebenDerAbgebildeteMenschPkAsync()
    {
        var welt = await PersonZustand.GegebenDieWeltMitAgentenMenschenUndBenutzernAsync();
        try
        {
            await welt.GegebenEinePersonAsync("pk", "Paula Koch", "human");
            await welt.GegebenEinePersonAsync("qa", "Quentin Ahlers", "human");
            foreach (var nummer in Enumerable.Range(1, 4))
            {
                await welt.GegebenEinePersonAsync($"k{nummer}", $"Kandidat {nummer}", "human");
            }

            var aufgaben = new Dictionary<string, Guid>();
            foreach (var titel in new[] { ErsteAufgabe, ZweiteAufgabe })
            {
                var antwort = await welt.LegeAufgabeAnAsync(welt.Mi, titel, "pk", "mi");
                Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
                using var dokument = JsonDocument.Parse(antwort.Inhalt);
                aufgaben[titel] = Guid.Parse(dokument.RootElement.GetProperty("id").GetString()!);
            }

            var still = await welt.LegeStillAsync(welt.Superadmin, "hk");
            Assert.That(still.Status, Is.EqualTo(200), still.Inhalt);
            return new AnmeldungEinrichten(welt, aufgaben);
        }
        catch
        {
            await welt.DisposeAsync();
            throw;
        }
    }

    public Task<Apiantwort> RichteEinAsync(string kuerzelImPfad, string anmeldename, string passwort, string? cookie, string? autorisierung = null,
        string? herkunft = null) =>
        _welt.SendeAsync(AnmeldungApi.Richte(kuerzelImPfad, anmeldename, passwort, cookie, autorisierung, herkunft));

    public Task<Apiantwort> SendeAsync(Apianfrage anfrage) => _welt.SendeAsync(anfrage);

    public Task<Rohantwort> SendeRohAsync(string methode, string ziel, string? cookie, string? rumpf = null, params string[] kopfzeilen) =>
        _welt.SendeRohAsync(methode, ziel, cookie, rumpf, kopfzeilen);

    public async Task<string> RichtePkEinUndMeldeAnAsync(string anmeldename)
    {
        var antwort = await RichteEinAsync("pk", anmeldename, Erstpasswort, Superadmin);
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        return await MeldeAnAsync(anmeldename, Erstpasswort);
    }

    public Task<string> MeldeAnAsync(string anmeldename, string passwort) => new PasswortpflichtApi(Instanz).MeldeAnAsync(anmeldename, passwort);

    public Task<Apiantwort> AnmeldungAsync(string anmeldename, string passwort) => new PasswortpflichtApi(Instanz).AnmeldungAsync(anmeldename, passwort);

    public Task<Apiantwort> WerAsync(string? cookie, string? autorisierung = null) => new PasswortpflichtApi(Instanz).WerAsync(cookie, autorisierung);

    public Task<Apiantwort> WechselAsync(string cookie, string bisheriges, string neues) => new PasswortpflichtApi(Instanz).WechselAsync(cookie, bisheriges, neues);

    public Task<string> KeyAsync(string cookie, string name) => _welt.KeyAsync(cookie, name);

    public Task<string> SitzungUnterPasswortpflichtAsync(string kuerzel) => _welt.SitzungUnterPasswortpflichtAsync(kuerzel);

    // mi ist in der Welt von PersonZustand nur Bearbeiter; zur Administratorin macht sie der Superadmin, dann gibt sie pk das Recht (US-2).
    public async Task GegebenMiGibtPkDasRechtBearbeitenAsync()
    {
        var befoerdert = await Instanz.SendeAsync(RechteApi.Setze(Board, "mi", RechteApi.Stufe("administrator"), Superadmin));
        Assert.That(befoerdert.Status, Is.EqualTo(200), befoerdert.Inhalt);
        var antwort = await Instanz.SendeAsync(RechteApi.Setze(Board, "pk", RechteApi.Stufe("bearbeiten"), Mi));
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
    }

    // Die Zuständigen einer Aufgabe, gelesen mit der Sitzung des Aufrufers (Sichtbarkeit hängt nur am Board-Recht).
    public async Task<Apiantwort> LiesAufgabeAsync(string cookie, string titel) => await new AufgabeApi(Instanz).LiesAsync(cookie, _aufgaben[titel].ToString("D"));

    public async Task<IReadOnlyList<string>> ZustaendigeAnAsync(string cookie, string titel)
    {
        var antwort = await LiesAufgabeAsync(cookie, titel);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty("zustaendige").EnumerateArray().Select(eintrag => eintrag.GetProperty("kuerzel").GetString() ?? "").ToList();
    }

    public Task<Anmeldeseite> ImBrowserAsync(bool alsSuperadmin, bool dunkel = false, int breite = 1120) => _welt.ImBrowserAsync(alsSuperadmin, dunkel, breite);

    public Task<Apiantwort> LegeStillAsync(string kuerzel) => _welt.LegeStillAsync(Superadmin, kuerzel);

    public Task GegebenEinePersonAsync(string kuerzel, string name, string art) => _welt.GegebenEinePersonAsync(kuerzel, name, art);

    public Task<Apiantwort> LoescheBenutzerAsync(string kuerzel) => Instanz.SendeAsync(BenutzerverwaltungApi.Loeschen(kuerzel, Superadmin));

    public Task<Apiantwort> BenenneKuerzelUmAsync(string alt, string neu) => Instanz.SendeAsync(KuerzelApi.Wechsel(alt, KuerzelApi.Bestaetigt(neu), Superadmin));

    public Task<string> StandAsync() => Anmeldungsbestand.StandAsync(Verbindung);

    public Task<string> BenutzerzeileAsync(string kuerzel) => Anmeldungsbestand.BenutzerzeileAsync(Verbindung, kuerzel);

    public Task<int> AnzahlBenutzerzeilenAsync(string kuerzel) => Anmeldungsbestand.AnzahlBenutzerzeilenAsync(Verbindung, kuerzel);

    public Task<int> AnzahlPersonenAsync() => Anmeldungsbestand.AnzahlPersonenAsync(Verbindung);

    public Task<int> AnzahlEreignisseAsync() => Anmeldungsbestand.AnzahlEreignisseAsync(Verbindung);

    public Task<string> EreignisseAsync() => Anmeldungsbestand.EreignisseAsync(Verbindung);

    public Task<string> ZustaendigeAsync(string titel) => Anmeldungsbestand.ZustaendigeAsync(Verbindung, titel);

    public async Task PruefeInvariantenAsync() =>
        Assert.That(await Anmeldungsbestand.VerletzteInvariantenAsync(Verbindung), Is.EqualTo(0), "Invariante der Matrix verletzt");

    public Task<IReadOnlyList<string>> ProtokollNachDemBeendenAsync() => _welt.ProtokollNachDemBeendenAsync();

    public static void PruefeAbgewiesen(Apiantwort antwort, int status, string code) => PersonZustand.PruefeAbgewiesen(antwort, status, code);

    public ValueTask DisposeAsync() => _welt.DisposeAsync();
}
