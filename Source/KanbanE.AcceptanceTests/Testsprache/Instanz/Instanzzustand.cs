using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Ablage;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Instanz;

// Testsprache „Zustand von Datenbank und Ablageordner“ (R00097): eine Instanz in einem Einrichtungsschritt, ihre Antwort auf
// GET /api/instanz und das Warten auf einen Zustand (bis höchstens 10 s, keine feste Pause).
internal sealed class Instanzzustand : IAsyncDisposable
{
    internal static string[] Schluessel => ["adresse", "version", "einrichtung", "datenbank", "ablage"];
    private static readonly TimeSpan Wartefrist = TimeSpan.FromSeconds(10);

    private readonly Ablageverwaltung? _verwaltung;
    private bool _istAus;

    private Instanzzustand(SuperadminFestlegen einrichtung, Ablageverwaltung? verwaltung, string? sa)
    {
        Einrichtung = einrichtung;
        _verwaltung = verwaltung;
        Sa = sa;
    }

    public SuperadminFestlegen Einrichtung { get; }
    public Testinstanz Instanz => Einrichtung.Instanz;
    public string? Sa { get; private set; }
    public string? OrdnerA => _verwaltung?.OrdnerA;
    public string? Wegwerfordner => _verwaltung?.Wegwerfordner;
    public Ablageverwaltung? Verwaltung => _verwaltung;

    public static async Task<Instanzzustand> GegebenEineEingerichteteInstanzAsync(string ordnername = "a", string? logStufe = null)
    {
        var verwaltung = await Ablageverwaltung.GegebenEineEingerichteteInstanzAsync(ordnername, logStufe);
        return new Instanzzustand(verwaltung.Einrichtung, verwaltung, verwaltung.Sa);
    }

    public static async Task<Instanzzustand> GegebenEineInstanzMitOffenerEinrichtungAsync(string? logStufe = null)
    {
        var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync(logStufe);
        return new Instanzzustand(einrichtung, null, null);
    }

    public static async Task<Instanzzustand> GegebenEineInstanzImEinrichtungsschrittAblageAsync(string? logStufe = null)
    {
        var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync(logStufe);
        try
        {
            var sa = await EingerichteteInstanz.LegeNurSuperadminFestAsync(einrichtung.Instanz);
            return new Instanzzustand(einrichtung, null, sa);
        }
        catch
        {
            await einrichtung.DisposeAsync();
            throw;
        }
    }

    public async Task<Zustandsantwort> LiesAsync(string? cookie = null, string? autorisierung = null, string? host = null,
        IReadOnlyList<KeyValuePair<string, string>>? koepfe = null, string pfad = "/api/instanz", HttpMethod? methode = null)
    {
        var antwort = await Instanz.SendeAsync(new Apianfrage(methode ?? HttpMethod.Get, pfad, Cookie: cookie, Autorisierung: autorisierung, Host: host,
            Zusatzkoepfe: koepfe, KoerperbytesLesen: true));
        return new Zustandsantwort(antwort);
    }

    public async Task<Zustandsantwort> WarteAufAsync(Func<Zustandsantwort, bool> bedingung, string beschreibung)
    {
        var ende = DateTime.UtcNow + Wartefrist;
        var letzte = await LiesAsync();
        while (!bedingung(letzte) && DateTime.UtcNow < ende)
        {
            await Task.Delay(100);
            letzte = await LiesAsync();
        }

        Assert.That(bedingung(letzte), Is.True, $"Der Zustand „{beschreibung}“ trat binnen {Wartefrist.TotalSeconds:0} s nicht ein; letzte Antwort: {letzte.Antwort.Status} {letzte.Antwort.Inhalt}");
        return letzte;
    }

    public async Task SchalteDatenbankAusAsync()
    {
        await Datenbankzustand.SchalteAusAsync(Einrichtung.Datenbankname);
        _istAus = true;
    }

    public async Task SchalteDatenbankEinAsync()
    {
        await Datenbankzustand.SchalteEinAsync(Einrichtung.Datenbankname);
        _istAus = false;
    }

    public async ValueTask DisposeAsync()
    {
        if (_istAus)
        {
            await Datenbankzustand.SchalteEinAsync(Einrichtung.Datenbankname);
        }

        await Einrichtung.DisposeAsync();
    }

    internal sealed record Zustandsantwort(Apiantwort Antwort)
    {
        public int Status => Antwort.Status;

        public string[] Schluessel => Dokument().RootElement.EnumerateObject().Select(feld => feld.Name).ToArray();

        public string Wert(string name) => Dokument().RootElement.GetProperty(name).GetString() ?? "";

        public (string Einrichtung, string Datenbank, string Ablage) Zustand => (Wert("einrichtung"), Wert("datenbank"), Wert("ablage"));

        public bool VerbietetZwischenspeicher => Antwort.Kopfzeilen.Any(zeile => zeile.Equals("cache-control: no-store", StringComparison.OrdinalIgnoreCase));

        public bool IstZustand(string einrichtung, string datenbank, string ablage)
        {
            if (Antwort.Status != 200)
            {
                return false;
            }

            return Zustand == (einrichtung, datenbank, ablage);
        }

        private JsonDocument Dokument() => JsonDocument.Parse(Antwort.Inhalt);
    }
}
