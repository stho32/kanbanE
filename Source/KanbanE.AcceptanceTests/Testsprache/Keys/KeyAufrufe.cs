using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Keys;

// R00103 (I0031): die eingerichtete Instanz mit mi (bearbeiten auf „Entwicklung“, kein Recht auf „Personal“), dem Key „factory“ von mi,
// dem Key „admin“ des Superadmin und dem Key „pflicht“ von jb (mit gesetzter Passwortpflicht). Jeder Aufruf geht über den API-Treiber
// gegen das echte Programm; die Antwort mit dem Key wird mit der Antwort der Sitzung von mi verglichen, nie mit einer Konstanten.
internal sealed partial class KeyAufrufe : IAsyncDisposable
{
    public const string Json = "application/json";
    public const string Ausweis401 = "{\"fehler\":\"anmeldung.erforderlich\"}";
    public const string Herausforderung = "www-authenticate: Bearer realm=\"kanbanE\"";
    public const string Sitzungskopf = "anmeldung.sitzung-erforderlich";
    private const string Personal = "personal";

    private readonly AufgabeAnlegen _welt;
    private readonly ApiKeyApi _keys;
    private string _factory = "";
    private string _admin = "";
    private string _pflicht = "";

    private KeyAufrufe(AufgabeAnlegen welt)
    {
        _welt = welt;
        _keys = new ApiKeyApi(welt.Instanz);
    }

    public Testinstanz Instanz => _welt.Instanz;

    public string Testdatenbank => _welt.Testdatenbank;

    public string Factory => _factory;

    public string Admin => _admin;

    public string Pflicht => _pflicht;

    public string Superadmin => _welt.Superadmin;

    public Task<string> MiAsync() => _welt.MiAsync();

    public Ziel Entwicklung { get; private set; } = Ziel.Leer;

    public Ziel FremdesBoard { get; private set; } = Ziel.Leer;

    // Das Info-Schreiben eines Boards ist gedrosselt: der Vergleich mit der Sitzung läuft auf einem zweiten Board von mi, das erst der Vergleich anlegt
    // (die Lesetests nennen genau die Boards, die mi sieht).
    public async Task<Ziel> LegeVergleichsbrettAnAsync()
    {
        var cookie = await _welt.MiAsync();
        var vergleich = await new BoardApi(Instanz).LegeAnAsync("Vergleich", cookie);
        Assert.That(vergleich.Status, Is.EqualTo(201), vergleich.Inhalt);
        return await LegeZielAnAsync("vergleich", cookie);
    }

    // Ein Board des Superadmin mit einer Startkarte, auf dem mi nur die gegebene Stufe hat (1 = eingeladen, 2 = bearbeiten, null = kein Recht).
    // Der Slug ist der Titel in Kleinbuchstaben, ohne Leerzeichen.
    public async Task<Ziel> LegeBoardMitStufeVonMiAnAsync(string titel, byte? stufe)
    {
        var slug = titel.ToLowerInvariant();
        var angelegt = await new BoardApi(Instanz).LegeAnAsync(titel, _welt.Superadmin);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        var ziel = await LegeZielAnAsync(slug, _welt.Superadmin);
        if (stufe is byte gewaehrt)
        {
            await Aufgabenbestand.GewaehreAsync(_welt.Testdatenbank, slug, "mi", gewaehrt);
        }

        return ziel;
    }

    public static Task<KeyAufrufe> GegebenDieEingerichteteInstanzAsync(IReadOnlyDictionary<string, string>? umgebung = null) =>
        GegebenAsync(false, umgebung);

    // Anmeldename und Kürzel sind verschieden (michaela, Kürzel mi): der Anmeldename darf nirgends als „über Key von“ auftauchen (Matrix I0032 H1).
    public static Task<KeyAufrufe> GegebenDieEingerichteteInstanzMitMichaelaAsync() => GegebenAsync(true, null);

    private static async Task<KeyAufrufe> GegebenAsync(bool mitMichaela, IReadOnlyDictionary<string, string>? umgebung)
    {
        var welt = mitMichaela
            ? await AufgabeAnlegen.GegebenMichaelaMitKuerzelMiAufEntwicklungAsync()
            : await AufgabeAnlegen.GegebenMiAufEntwicklungAsync("Debug", umgebung);
        var fall = new KeyAufrufe(welt);
        try
        {
            await fall.RichteBoardsUndKeysEinAsync();
            return fall;
        }
        catch
        {
            await welt.DisposeAsync();
            throw;
        }
    }

    // C3: nur die 401 der Anmeldepflicht nennt das Schema — jede andere Antwort dieser Tests (200, 403, 404, 405, 413, 415) trägt den Kopf nie.
    public async Task<Apiantwort> RufeAsync(string methode, string pfad, string? bearer = null, string? cookie = null, string? inhalt = null,
        string? herkunft = null, string typ = Json, IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null)
    {
        var inhaltstyp = inhalt is null ? null : typ;
        var antwort = await Instanz.SendeAsync(new Apianfrage(new HttpMethod(methode), pfad, inhalt, inhaltstyp, cookie, herkunft, Autorisierung: bearer,
            KoerperbytesLesen: true, Zusatzkoepfe: zusatzkoepfe));
        var nenntSchema = antwort.Kopfzeilen.Any(zeile => zeile.StartsWith("www-authenticate", StringComparison.Ordinal));
        var istAusweisfehler = antwort.Status == 401;
        Assert.That(nenntSchema, Is.EqualTo(istAusweisfehler), $"{methode} {pfad}: WWW-Authenticate nur an der 401 ({antwort.Status})");
        return antwort;
    }

    public Task<Rohantwort> RufeRohAsync(string methode, string ziel, string? bearer, params string[] kopfzeilen)
    {
        var alle = new List<string>(kopfzeilen);
        if (bearer is not null)
        {
            alle.Add($"Authorization: {bearer}");
        }

        return Instanz.SendeRohMitMethodeAsync(methode, ziel, alle, null);
    }

    public string Schluessel(string bearer) => bearer["Bearer ".Length..];

    public async Task<IReadOnlyList<(string Slug, string Titel)>> SichtbareBoardsAsync(string? bearer, string? cookie)
    {
        var antwort = await RufeAsync("GET", "/api/boards?q=e&proSeite=100", bearer, cookie);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var eintraege = dokument.RootElement.GetProperty("boards").EnumerateArray();
        return eintraege.Select(eintrag => (eintrag.GetProperty("slug").GetString()!, eintrag.GetProperty("titel").GetString()!)).ToList();
    }

    public async Task<string> ZustandAsync()
    {
        var bestand = await Aufgabenbestand.BestandAsync(_welt.Testdatenbank);
        var rechte = await Rechtebestand.ZustandAsync(_welt.Testdatenbank);
        return string.Join(',', bestand) + "|" + rechte + "|" + await ZaehleAsync("dbo.ApiKey") + "|" + await ZaehleAsync("dbo.Sitzung")
            + "|" + await ZaehleAsync("dbo.Person") + "|" + await ZaehleAsync("dbo.Board");
    }

    public Task SetzeStufeVonMiAufEntwicklungAsync(byte stufe) =>
        Aufgabenbestand.SetzeStufeAsync(_welt.Testdatenbank, AufgabeAnlegen.Board, "mi", stufe);

    public Task EntzieheMiDasRechtAufEntwicklungAsync() => Aufgabenbestand.EntzieheAsync(_welt.Testdatenbank, AufgabeAnlegen.Board, "mi");

    public Task GibMiDasRechtAufEntwicklungZurueckAsync() => Aufgabenbestand.GewaehreAsync(_welt.Testdatenbank, AufgabeAnlegen.Board, "mi", 2);

    public async Task<Apiantwort> LegeKeyAnAsync(string name, string cookie)
    {
        var angelegt = await _keys.LegeAnAsync(name, cookie);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        return angelegt;
    }

    public static string Fehlercode(Apiantwort antwort)
    {
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        return dokument.RootElement.GetProperty("fehler").GetString() ?? "";
    }

    public IReadOnlyList<Protokollzeile> Wege() => Instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "api.endpunkt").ToArray();

    public async ValueTask DisposeAsync() => await _welt.DisposeAsync();

    private async Task RichteBoardsUndKeysEinAsync()
    {
        await SetzeStufeVonMiAufEntwicklungAsync(2);
        var sa = _welt.Superadmin;
        var signal = await new SignalApi(Instanz).AnlegenAsync(sa, "probe", "Probe", "amber");
        Assert.That(signal.Status, Is.EqualTo(201), signal.Inhalt);
        var personal = await new BoardApi(Instanz).LegeAnAsync("Personal", sa);
        Assert.That(personal.Status, Is.EqualTo(201), personal.Inhalt);
        Entwicklung = await LegeZielAnAsync(AufgabeAnlegen.Board, await _welt.MiAsync());
        FremdesBoard = await LegeZielAnAsync(Personal, sa);

        _factory = "Bearer " + BenutzerAnlegen.TextfeldAus(await LegeKeyAnAsync("factory", await _welt.MiAsync()), "schluessel");
        _admin = "Bearer " + BenutzerAnlegen.TextfeldAus(await LegeKeyAnAsync("admin", sa), "schluessel");
        _pflicht = "Bearer " + BenutzerAnlegen.TextfeldAus(await LegeKeyAnAsync("pflicht", await _welt.JbAsync()), "schluessel");
        await Passwortpflichtsetzer.SetzeAsync(_welt.Testdatenbank, AufgabeAnlegen.Jb);
    }

    private async Task<Ziel> LegeZielAnAsync(string slug, string cookie)
    {
        var spalte = await _welt.SpalteAsync(slug, "Zu erledigen");
        var weiter = await _welt.SpalteAsync(slug, "In Arbeit");
        var aufgabe = await new AufgabeApi(Instanz).LegeAnAsync(cookie, "Startkarte " + slug, slug, spalte: spalte);
        Assert.That(aufgabe.Status, Is.EqualTo(201), aufgabe.Inhalt);
        using var dokument = JsonDocument.Parse(aufgabe.Inhalt);
        return new Ziel(slug, spalte, weiter, dokument.RootElement.GetProperty("id").GetGuid());
    }

    private async Task<long> ZaehleAsync(string tabelle)
    {
        await using var verbindung = new Microsoft.Data.SqlClient.SqlConnection(_welt.Testdatenbank);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = $"SELECT COUNT_BIG(*) FROM {tabelle}";
        return Convert.ToInt64(await befehl.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
    }

    internal sealed record Ziel(string Slug, int Spalte, int Weiter, Guid Aufgabe)
    {
        public static readonly Ziel Leer = new("", 0, 0, Guid.Empty);
    }
}
