using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Transkripterfassung;

// Testsprache „Vorgabe ‚Transkripte erfassen‘ setzen“ (R00098): eine eingerichtete Instanz mit den Boards „Entwicklung“ und „Personal“; `mi` hat Leserecht auf
// „Entwicklung“, nicht auf „Personal“. Gegeben, Wenn und Dann gehen über die Wege der Anwendung; nur der Board-Wert kommt bis I0082 aus der Hilfe der Testumgebung.
internal sealed class Transkriptvorgabe : IAsyncDisposable
{
    public const string Entwicklung = "entwicklung";
    public const string Personal = "personal";
    public const string Unbekannt = "gibt-es-nicht";

    private readonly SuperadminFestlegen _einrichtung;
    private string _sa;
    private string _mi;

    private Transkriptvorgabe(SuperadminFestlegen einrichtung, string sa, string mi)
    {
        _einrichtung = einrichtung;
        _sa = sa;
        _mi = mi;
        Api = new TranskriptvorgabeApi(einrichtung.Instanz);
    }

    public string Sa => _sa;

    public string Mi => _mi;

    public TranskriptvorgabeApi Api { get; private set; }

    public Testinstanz Instanz => _einrichtung.Instanz;

    public static async Task<Transkriptvorgabe> GegebenEineEingerichteteInstanzAsync()
    {
        var einrichtung = await SuperadminFestlegen.GegebenEineLeereDatenbankAsync();
        try
        {
            var (sa, _) = await EingerichteteInstanz.RichteEinAsync(einrichtung.Instanz);
            await Benutzeranlage.LegeAnAsync(einrichtung.Verbindungszeichenfolge, BenutzerAnlegen.Mi, BenutzerAnlegen.PasswortVonMi);
            var mi = await EingerichteteInstanz.MeldeAnAsync(einrichtung.Instanz, BenutzerAnlegen.Mi, BenutzerAnlegen.PasswortVonMi);
            var welt = new Transkriptvorgabe(einrichtung, sa, mi);
            await welt.LegeBoardAnAsync("Entwicklung");
            await welt.LegeBoardAnAsync("Personal");
            await welt.GibMiLeserechtAsync(Entwicklung);
            return welt;
        }
        catch
        {
            await einrichtung.DisposeAsync();
            throw;
        }
    }

    // Über den Weg der Anwendung (I0082), gesetzt vom Superadmin; mi hat auf den Boards nur Leserechte.
    public async Task GegebenDasBoardHatDenEigenenWertAsync(string slug, bool erfassen)
    {
        var antwort = await new BoardTranskripteApi(Instanz).WaehleAsync(slug, _sa, erfassen);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
    }

    public async Task<string> GegebenEinKeyVonAsync(string cookie)
    {
        var angelegt = await new ApiKeyApi(Instanz).LegeAnAsync($"Transkriptprobe {Guid.NewGuid():N}"[..20], cookie);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        return "Bearer " + BenutzerAnlegen.TextfeldAus(angelegt, "schluessel");
    }

    public async Task<Vorgabestand> WennDerSuperadminDieVorgabeSetztAsync(bool erfassen)
    {
        var antwort = await Api.SetzeAsync(_sa, erfassen);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        return TranskriptvorgabeApi.LiesStand(antwort);
    }

    public async Task<Vorgabestand> DieVorgabeLautetAsync(string? cookie = null, string? autorisierung = null)
    {
        var antwort = await Api.LiesAsync(cookie ?? (autorisierung is null ? _sa : null), autorisierung);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        return TranskriptvorgabeApi.LiesStand(antwort);
    }

    public async Task DannGiltFuerDasBoardAsync(string slug, bool erfassen, string quelle, string? cookie = null, string? autorisierung = null)
    {
        var antwort = await Api.LiesBoardAsync(slug, cookie ?? (autorisierung is null ? _sa : null), autorisierung);
        Assert.That(antwort.Status, Is.EqualTo(200), $"{slug}: {antwort.Inhalt}");
        Assert.That(TranskriptvorgabeApi.LiesBoardwert(antwort), Is.EqualTo(new Boardwert(erfassen, quelle)), slug);
    }

    public async Task<int> SuperadminIdAsync() =>
        (int)(await LiesSkalarAsync("SELECT Id FROM dbo.Benutzer WHERE IstSuperadmin = 1;"))!;

    // „Zustand unverändert“: die ganze Zeile der Vorgabe, Zeichen für Zeichen vergleichbar.
    public async Task<string> VorgabezeileAsync() =>
        (string)(await LiesSkalarAsync("""
            SELECT CONCAT(Id, '|', Erfassen, '|', ISNULL(FORMAT(GesetztAm, 'O'), 'leer'), '|', ISNULL(CONVERT(VARCHAR(20), GesetztVonBenutzerId), 'leer'))
              FROM dbo.Transkriptvorgabe;
            """))!;

    private async Task<object?> LiesSkalarAsync(string sql)
    {
        await using var verbindung = new Microsoft.Data.SqlClient.SqlConnection(_einrichtung.Verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = sql;
        return await befehl.ExecuteScalarAsync();
    }

    public async Task StarteDasProgrammNeuAsync()
    {
        await _einrichtung.StarteNeuAsync();
        _sa = await EingerichteteInstanz.MeldeAnAsync(_einrichtung.Instanz, BenutzerAnlegen.Superadmin, SuperadminFestlegen.Beispielpasswort);
        _mi = await EingerichteteInstanz.MeldeAnAsync(_einrichtung.Instanz, BenutzerAnlegen.Mi, BenutzerAnlegen.PasswortVonMi);
        Api = new TranskriptvorgabeApi(_einrichtung.Instanz);
    }

    public IReadOnlyList<Protokollzeile> Zeilen(string ereignis) =>
        Instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == ereignis).ToArray();

    // Die Protokollsuche misst nur, wenn sie eine bekannte Zeile findet (Positivkontrolle): erst danach zählt „keine Zeile“.
    public async Task<bool> ProtokollEnthaeltBinnenSekundenAsync(Func<Protokollzeile, bool> gesucht, int sekunden)
    {
        var ende = DateTime.UtcNow.AddSeconds(sekunden);
        while (DateTime.UtcNow < ende)
        {
            if (Instanz.Konsolenprotokoll().Any(gesucht))
            {
                return true;
            }

            await Task.Delay(50);
        }

        return false;
    }

    public Task<Anmeldeseite> MeldeSuperadminImBrowserAnAsync(bool dunkel, int breite) =>
        MeldeImBrowserAnAsync(BenutzerAnlegen.Superadmin, SuperadminFestlegen.Beispielpasswort, dunkel, breite);

    public Task<Anmeldeseite> MeldeMiImBrowserAnAsync(int breite) =>
        MeldeImBrowserAnAsync(BenutzerAnlegen.Mi, BenutzerAnlegen.PasswortVonMi, false, breite);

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
        var angelegt = await new BoardApi(Instanz).LegeAnAsync(titel, _sa);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
    }

    private async Task GibMiLeserechtAsync(string slug)
    {
        var gesetzt = await Instanz.SendeAsync(RechteApi.Setze(slug, BenutzerAnlegen.Mi, RechteApi.Stufe("eingeladen"), _sa));
        Assert.That(gesetzt.Status, Is.EqualTo(200), gesetzt.Inhalt);
    }
}
