using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Protokoll;

internal sealed class ProtokollSchreiben : IAsyncDisposable
{
    public const string Marke = "Marke-XY";
    public const string Key = "kbe_Schluessel-4711";
    public const string Boardpfad = "/api/boards";
    public const string Pfadkey = "kbe_Qx7mVd2LpR9sTw4YzB6nCk1HjF8aGe3UoI5vNtXyZ0q";
    public const string LesbarerSlug = "pfadmarke-lesbar";
    public const string FremdeHerkunft = "https://fremd.example";

    private readonly Testdatenbank _datenbank;
    private readonly Testkonfiguration _konfiguration;
    private readonly List<string> _gesendet = [];
    private Testinstanz _instanz;
    private string? _cookie;

    private ProtokollSchreiben(Testdatenbank datenbank, Testkonfiguration konfiguration, Testinstanz instanz)
    {
        _datenbank = datenbank;
        _konfiguration = konfiguration;
        _instanz = instanz;
    }

    public IReadOnlyList<string> Gesendet => _gesendet.ToArray();

    public string Logordner => _konfiguration.Logordner;

    public static async Task<ProtokollSchreiben> GegebenEineEingerichteteInstanzMitLogStufeAsync(string logStufe)
    {
        return await GegebenEineInstanzMitLogStufeAsync(logStufe, einrichten: true);
    }

    public static async Task<ProtokollSchreiben> GegebenEineInstanzOhneEinrichtungMitLogStufeAsync(string logStufe)
    {
        return await GegebenEineInstanzMitLogStufeAsync(logStufe, einrichten: false);
    }

    public const string VorhandeneZeile = "{\"zeit\":\"2026-01-01T00:00:00.000+01:00\",\"stufe\":\"Information\",\"ereignis\":\"vorher.da\",\"nachricht\":\"\"}";

    public static async Task<ProtokollSchreiben> GegebenEineInstanzMitVorhandenerTagesdateiAsync()
    {
        return await GegebenEineInstanzAsync("Information", null, einrichten: false, vorhandeneZeile: VorhandeneZeile);
    }

    public static async Task<ProtokollSchreiben> GegebenEineEingerichteteInstanzOhneLogEinstellungenAsync()
    {
        return await GegebenEineInstanzAsync(logStufe: null, logOrdner: null, einrichten: true);
    }

    public async Task<Apiantwort> WennOhneAnmeldungMitRumpfUndKeyGesendetWirdAsync(string pfad = Boardpfad)
    {
        var rumpf = JsonSerializer.Serialize(new Dictionary<string, string> { ["titel"] = Marke });
        return await SendeAsync(new Apianfrage(HttpMethod.Post, pfad, rumpf, "application/json", Autorisierung: $"Bearer {Key}"));
    }

    // Der Key im Pfad in vier Nebenformen (R00103: Protokoll nie Key) und zur Gegenprobe ein normaler Slug als Positivkontrolle.
    public async Task WennDerKeyInNebenformenImPfadGesendetWirdAsync()
    {
        var rumpf = Pfadkey["kbe_".Length..];
        var pfade = new[]
        {
            $"/api/%6Bbe_{rumpf}",
            $"/api/%256Bbe_{rumpf}",
            $"/api/kbe_{rumpf[..20]}/{rumpf[20..]}",
            $"/api/{Pfadkey[..42]}",
            $"{Boardpfad}/{LesbarerSlug}"
        };
        foreach (var pfad in pfade)
        {
            await SendeAsync(new Apianfrage(HttpMethod.Get, pfad));
        }
    }

    public async Task<Apiantwort> WennGesendetWirdAsync(Apianfrage anfrage)
    {
        return await SendeAsync(anfrage);
    }

    public async Task<Apiantwort> WennMitSitzungGesendetWirdAsync(string methode, string pfad)
    {
        return await SendeAsync(new Apianfrage(new HttpMethod(methode), pfad, Cookie: _cookie));
    }

    public async Task<IReadOnlyList<Apiantwort>> WennJedeArtAbgewiesenWirdAsync()
    {
        var klein = new string('x', 17 * 1024);
        var falsch = JsonSerializer.Serialize(new Dictionary<string, string> { ["anmeldename"] = Superadmin, ["passwort"] = "falsch-falsch-1" });
        var zuGross = "{\"anmeldename\":\"" + klein + "\",\"passwort\":\"x\"}";
        var zweitesFestlegen = JsonSerializer.Serialize(new Dictionary<string, string> { ["passwort"] = SuperadminFestlegen.Beispielpasswort });
        return
        [
            await SendeAsync(new Apianfrage(HttpMethod.Post, Boardpfad, "{}", "application/json")),
            await SendeAsync(new Apianfrage(HttpMethod.Post, "/api/sitzung", falsch, "application/json")),
            await SendeAsync(new Apianfrage(HttpMethod.Post, "/api/sitzung", falsch, "application/json", Herkunft: FremdeHerkunft)),
            await SendeAsync(new Apianfrage(HttpMethod.Post, SuperadminFestlegen.Einrichtungspfad, zweitesFestlegen, "application/json", _cookie)),
            await SendeAsync(new Apianfrage(HttpMethod.Post, "/api/sitzung", "{}", "application/json")),
            await SendeAsync(new Apianfrage(HttpMethod.Post, "/api/sitzung", zuGross, "application/json")),
            await SendeAsync(new Apianfrage(HttpMethod.Post, "/api/sitzung", "anmeldename=x", "text/plain")),
            await SendeAsync(new Apianfrage(HttpMethod.Get, "/api/gibt-es-nicht", Cookie: _cookie))
        ];
    }

    public async Task WennSichDerSuperadminAnUndAbmeldetAsync()
    {
        var inhalt = JsonSerializer.Serialize(new Dictionary<string, string> { ["anmeldename"] = Superadmin, ["passwort"] = SuperadminFestlegen.Beispielpasswort });
        var angemeldet = await SendeAsync(new Apianfrage(HttpMethod.Post, "/api/sitzung", inhalt, "application/json"));
        var cookie = SuperadminFestlegen.SitzungscookieAus(angemeldet) ?? throw new InvalidOperationException($"Anmeldung antwortete {angemeldet.Status}.");
        await SendeAsync(new Apianfrage(HttpMethod.Delete, "/api/sitzung", Cookie: cookie));
    }

    public async Task WennDieInstanzNeuMitLogStufeStartetAsync(string logStufe)
    {
        var port = _instanz.Port;
        await _instanz.DisposeAsync();
        _konfiguration.SetzeLogStufe(logStufe);
        _instanz = await Testinstanz.StarteAsync(_konfiguration, port, null, null);
    }

    public async Task<int> WennJederRegistrierteWegOhneSitzungGerufenWirdAsync()
    {
        var wege = Ansicht().KonsoleAlsZeilen.Where(zeile => zeile.Ereignis == "api.endpunkt" && zeile.Text("anonym") == "nein").ToList();
        foreach (var weg in wege)
        {
            var methode = weg.Text("methode") == "*" ? "GET" : weg.Text("methode")!;
            var pfad = System.Text.RegularExpressions.Regex.Replace(weg.Text("pfad")!, "\\{[^}]+\\}", "beispiel");
            await SendeAsync(new Apianfrage(new HttpMethod(methode), pfad));
        }

        return wege.Count;
    }

    public async Task<bool> WarteBisAsync(Func<Protokollansicht, bool> bedingung, int sekunden = 10)
    {
        var ende = DateTime.UtcNow.AddSeconds(sekunden);
        while (DateTime.UtcNow < ende)
        {
            if (bedingung(Ansicht()))
            {
                return true;
            }

            await Task.Delay(50);
        }

        return bedingung(Ansicht());
    }

    public async Task<Protokollansicht> BeendeUndLiesDasProtokollAsync()
    {
        await _instanz.BeendeAsync();
        return Ansicht();
    }

    public async Task<Protokollansicht> BeendeGeordnetUndLiesDasProtokollAsync()
    {
        await _instanz.BeendeGeordnetAsync();
        return Ansicht();
    }

    public async Task<Apiantwort> WennDieEinrichtungGesendetWirdAsync(string rumpf, string inhaltstyp)
    {
        return await SendeAsync(new Apianfrage(HttpMethod.Post, SuperadminFestlegen.Einrichtungspfad, rumpf, inhaltstyp));
    }

    // Die Methode geht Byte für Byte so hinaus, wie sie dasteht: HttpClient schriebe „post“ als „POST“ und die Probe mäße den Client.
    public async Task<int> WennMitMethodeUnveraendertGesendetWirdAsync(string methode, string pfad)
    {
        var antwort = await _instanz.SendeRohMitMethodeAsync(methode, pfad, [], null);
        return antwort.Status;
    }

    public async Task<Apiantwort> WennMitFremderHerkunftGesendetWirdAsync(string methode, string pfad)
    {
        return await SendeAsync(new Apianfrage(new HttpMethod(methode), pfad, Cookie: _cookie, Herkunft: FremdeHerkunft));
    }

    public Protokollansicht Ansicht()
    {
        return new Protokollansicht(_instanz.Konsolenausgabe(), _instanz.Konsolenprotokoll(), _instanz.RoheDateizeilen(), _instanz.Dateiprotokoll(), _instanz.NichtLesbareKonsolenzeilen());
    }

    public async ValueTask DisposeAsync()
    {
        await _instanz.DisposeAsync();
        await _konfiguration.DisposeAsync();
        await _datenbank.DisposeAsync();
    }

    private static string Superadmin => KanbanE.BL.Benutzer.Superadmin.Anmeldename;

    private static async Task<ProtokollSchreiben> GegebenEineInstanzMitLogStufeAsync(string logStufe, bool einrichten)
    {
        return await GegebenEineInstanzAsync(logStufe, "protokoll", einrichten);
    }

    private static async Task<ProtokollSchreiben> GegebenEineInstanzAsync(string? logStufe, string? logOrdner, bool einrichten, string? vorhandeneZeile = null)
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(datenbank.Verbindungszeichenfolge, "127.0.0.1", out var port, logOrdner, logStufe);
        Testinstanz? instanz = null;
        try
        {
            if (vorhandeneZeile is not null)
            {
                Directory.CreateDirectory(konfiguration.Logordner);
                await File.WriteAllTextAsync(konfiguration.Tagesdatei, vorhandeneZeile + "\n");
            }

            instanz = await Testinstanz.StarteAsync(konfiguration, port, null, null);
            var lauf = new ProtokollSchreiben(datenbank, konfiguration, instanz);
            if (einrichten)
            {
                await lauf.RichteEinAsync();
            }

            return lauf;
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

    private async Task RichteEinAsync()
    {
        var (cookie, _) = await EingerichteteInstanz.RichteEinAsync(_instanz);
        _cookie = cookie;
    }

    private async Task<Apiantwort> SendeAsync(Apianfrage anfrage)
    {
        _gesendet.Add($"{anfrage.Inhalt} | {anfrage.Autorisierung} | {anfrage.Pfad}");
        return await _instanz.SendeAsync(anfrage);
    }
}

internal sealed record Protokollansicht(
    IReadOnlyList<string> Konsole,
    IReadOnlyList<Protokollzeile> KonsoleAlsZeilen,
    IReadOnlyList<string> DateiRoh,
    IReadOnlyList<Protokollzeile> DateiAlsZeilen,
    IReadOnlyList<string> KonsoleNichtLesbar)
{
    public IReadOnlyList<Protokollzeile> Abweisungen(IReadOnlyList<Protokollzeile> zeilen)
    {
        return zeilen.Where(zeile => zeile.Ereignis == "anfrage.abgewiesen").ToList();
    }

    public int AnzahlAbweisungenInKonsoleUndDatei()
    {
        return Math.Min(Abweisungen(KonsoleAlsZeilen).Count, Abweisungen(DateiAlsZeilen).Count);
    }
}
