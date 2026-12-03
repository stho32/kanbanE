using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testsprache.Klassenvorgabe;

internal sealed class Klassenpflege(BenutzerAnlegen instanz) : IAsyncDisposable
{
    public static readonly Klassenzeile Bug = new("bug", "Fehler", "red");
    public static readonly Klassenzeile Feature = new("feature", "Funktion", "#b04a8c");
    private readonly KlassenApi _api = new(instanz.Instanz);

    public static async Task<Klassenpflege> GegebenEingerichteteInstanzAsync() =>
        new(await BenutzerAnlegen.GegebenDerAngemeldeteSuperadminUndMiAsync());

    public Task LegeBoardsAnAsync() => _api.LegeBoardsAnAsync(instanz.CookieDesSuperadmins);

    public async Task PruefeVorgabeAufBeidenBoardsAsync(params Klassenzeile[] erwartet)
    {
        Assert.That(await LiesAsync(), Is.EqualTo(erwartet));
        await _api.PruefeBoardsAsync(instanz.CookieDesSuperadmins, erwartet);
    }

    public async Task<Klassenzeile[]> LiesAsync(string? lesender = null) =>
        KlassenApi.LiesZeilen(await _api.ListeAsync(Sitzung(lesender)));

    // R00061 K6: eine Bezeichnung aus der Zeit vor der Einzeilerregel; der heutige Weg nimmt sie nicht mehr an, darum direkt in der Test-Datenbank.
    public async Task GegebenDieBezeichnungAusDerVorversionAsync(string schluessel, string bezeichnung)
    {
        const string sql = """
            UPDATE v
               SET v.Bezeichnung = @Bezeichnung
              FROM dbo.Klassenvorgabe v
              JOIN dbo.Klasse         k ON k.Id = v.KlasseId
             WHERE k.Schluessel = @Schluessel;
            """;
        await using var verbindung = new SqlConnection(instanz.TestdatenbankVerbindung);
        await verbindung.OpenAsync();
        await using var befehl = new SqlCommand(sql, verbindung);
        befehl.Parameters.AddWithValue("@Bezeichnung", bezeichnung);
        befehl.Parameters.AddWithValue("@Schluessel", schluessel);
        var zeilen = await befehl.ExecuteNonQueryAsync();
        Assert.That(zeilen, Is.EqualTo(1), "die Klasse gibt es");
    }

    public Task<Apiantwort> LiesOhneSitzungAsync() => _api.ListeAsync(null);

    public Task<Apiantwort> LegeAnAsync(Klassenzeile klasse, string? pflegender = null) =>
        _api.LegeAnAsync(Sitzung(pflegender), klasse);

    public Task<Apiantwort> AendereAsync(Klassenzeile klasse, string? pflegender = null) =>
        _api.AendereAsync(Sitzung(pflegender), klasse);

    public Task<Apiantwort> EntferneAsync(string schluessel, string? pflegender = null) =>
        _api.EntferneAsync(Sitzung(pflegender), schluessel);

    public Task<Apiantwort> SendeKoerperAsync(string? schluessel, string inhalt, string typ = "application/json",
        bool gestueckelt = false) => _api.SendeAsync(instanz.CookieDesSuperadmins, schluessel, inhalt, typ, gestueckelt);

    public Task<string> SitzungVonMiAsync() => instanz.MeldeAnUndHoleCookieAsync(BenutzerAnlegen.Mi, BenutzerAnlegen.PasswortVonMi);

    public Task PruefeVertragAsync() => _api.PruefeVertragAsync(instanz.CookieDesSuperadmins);

    public async Task<Anmeldeseite> MeldeImBrowserAnAsync(bool dunkel, int breite)
    {
        var seite = await instanz.Instanz.StarteAnmeldeseiteAsync(new Darstellung(breite < 600, dunkel));
        try
        {
            await seite.Klassen.StellBreiteEinAsync(breite);
            await seite.OeffneAsync("/");
            await seite.MeldeAnAsync(BenutzerAnlegen.Superadmin, SuperadminFestlegen.Beispielpasswort);
            return seite;
        }
        catch
        {
            await seite.DisposeAsync();
            throw;
        }
    }

    public Task<bool> WarteAufProtokollAsync(string ereignis, string feld, string wert) =>
        instanz.ProtokollEnthaeltBinnenSekundenAsync(zeile => zeile.Ereignis == ereignis && zeile.Text(feld) == wert, 10);

    public IReadOnlyList<string> Protokolltext() => instanz.Konsolenausgabe();

    public static void ErwarteAbweisung(Apiantwort antwort, int status, string code)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        Assert.That(BenutzerAnlegen.FehlercodeAus(antwort), Is.EqualTo(code));
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await instanz.Instanz.BeendeGeordnetAsync();
        }
        finally
        {
            await instanz.DisposeAsync();
        }
    }

    private string Sitzung(string? pflegender)
    {
        if (pflegender is not null)
        {
            return pflegender;
        }

        return instanz.CookieDesSuperadmins;
    }
}
