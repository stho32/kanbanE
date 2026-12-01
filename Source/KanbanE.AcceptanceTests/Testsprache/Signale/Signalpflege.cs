using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Signale;

internal sealed class Signalpflege(BenutzerAnlegen instanz) : IAsyncDisposable
{
    public static readonly Signalzeile Faellig = new("due", "Fällig", "amber", true);
    public static readonly Signalzeile Fragen = new("fragen", "Ich habe Fragen", "violet");
    public static readonly Signalzeile Wartet = new("wartet", "Wartet auf Systemressourcen", "grey");
    private readonly SignalApi _api = new(instanz.Instanz);

    public static async Task<Signalpflege> GegebenEingerichteteInstanzAsync() =>
        new(await BenutzerAnlegen.GegebenDerAngemeldeteSuperadminUndMiAsync());

    public Task<Apiantwort> LegeAnAsync(Signalzeile signal, string? pflegender = null) =>
        _api.AnlegenAsync(SitzungOderSuperadmin(pflegender), signal.Schluessel, signal.Bezeichnung, signal.Farbe);

    public Task<Apiantwort> AendereAsync(Signalzeile signal, string? pflegender = null) =>
        _api.AendernAsync(SitzungOderSuperadmin(pflegender), signal.Schluessel, signal.Bezeichnung, signal.Farbe);

    public Task<Apiantwort> EntferneAsync(string schluessel, string? pflegender = null) =>
        _api.EntfernenAsync(SitzungOderSuperadmin(pflegender), schluessel);

    public Task<Apiantwort> SendeKoerperAsync(bool aendern, string inhalt, string typ = "application/json", bool gestueckelt = false) =>
        _api.SendeAsync(aendern, instanz.CookieDesSuperadmins, Fragen.Schluessel, inhalt, typ, gestueckelt);

    public async Task<Signalzeile[]> LiesAsync(string? lesender = null) =>
        SignalApi.LiesZeilen(await _api.ListeAsync(SitzungOderSuperadmin(lesender)));

    public Task<Apiantwort> LiesOhneSitzungAsync() => _api.ListeAsync(null);

    public Task<string> SitzungVonMiAsync() => instanz.MeldeAnUndHoleCookieAsync(BenutzerAnlegen.Mi, BenutzerAnlegen.PasswortVonMi);

    public async Task<Anmeldeseite> MeldeImBrowserAnAsync(bool superadmin, bool dunkel, int breite)
    {
        var seite = await instanz.Instanz.StarteAnmeldeseiteAsync(new Darstellung(breite < 600, dunkel));
        try
        {
            await seite.Signale.StellBreiteEinAsync(breite);
            await seite.OeffneAsync("/");
            if (superadmin)
            {
                await seite.MeldeAnAsync(BenutzerAnlegen.Superadmin, SuperadminFestlegen.Beispielpasswort);
            }
            else
            {
                await seite.MeldeAnAsync(BenutzerAnlegen.Mi, BenutzerAnlegen.PasswortVonMi);
            }

            return seite;
        }
        catch
        {
            await seite.DisposeAsync();
            throw;
        }
    }

    public Task PruefeVertragAsync() => _api.PruefeVertragAsync(instanz.CookieDesSuperadmins);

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

    private string SitzungOderSuperadmin(string? sitzung)
    {
        if (sitzung is null)
        {
            return instanz.CookieDesSuperadmins;
        }

        return sitzung;
    }
}
