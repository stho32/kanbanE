using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testsprache.Personen;

internal sealed class PersonAnlegen : IAsyncDisposable
{
    private readonly Testdatenbank _datenbank;
    private readonly Testkonfiguration _konfiguration;
    private readonly Testinstanz _instanz;
    private readonly PersonenApi _api;
    private readonly string _mi;
    private readonly string _jb;
    private readonly List<string> _gesendetePersonenangaben = [];

    private PersonAnlegen(Testdatenbank datenbank, Testkonfiguration konfiguration, Testinstanz instanz,
        PersonenApi api, string mi, string jb)
    {
        _datenbank = datenbank;
        _konfiguration = konfiguration;
        _instanz = instanz;
        _api = api;
        _mi = mi;
        _jb = jb;
    }

    public static async Task<PersonAnlegen> GegebenEingerichtetMitMiUndJbAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(datenbank.Verbindungszeichenfolge, "127.0.0.1", out var port);
        Testinstanz? instanz = null;
        try
        {
            instanz = await Testinstanz.StarteAsync(konfiguration, port, null, null);
            TestContext.Out.WriteLine($"Personen-Testinstanz PID={instanz.ProzessId} Port={instanz.Port} DB={datenbank.Name}");
            var (superadmin, _) = await EingerichteteInstanz.RichteEinAsync(instanz);
            var api = new PersonenApi(instanz, superadmin);
            var mi = await api.RichteBenutzerEinAsync("mi");
            var jb = await api.RichteBenutzerEinAsync("jb");
            return new PersonAnlegen(datenbank, konfiguration, instanz, api, mi, jb);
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

    // Ein Key darf später wie eine Sitzung anlegen (I0031).
    public async Task MiLegtPersonAnAsync(string kuerzel, string name, string art)
    {
        var antwort = await SendeAlsMiAsync(Angaben(kuerzel, name, art));
        PersonenApi.PruefeAngelegt(antwort, kuerzel, name, art);
    }

    public async Task JbLegtMenschenAnAsync(string kuerzel, string name, string anzeigename)
    {
        var antwort = await _api.SendeAsync(Angaben(kuerzel, name, "human"), _jb);
        PersonenApi.PruefeAngelegt(antwort, kuerzel, anzeigename, "human");
    }

    public async Task MiWirdWegenDerAngabenAbgewiesenAsync(string inhalt, string fehler)
    {
        var antwort = await SendeAlsMiAsync(inhalt);
        PersonenApi.PruefeFormfehler(antwort, fehler);
    }

    public async Task MiWirdWegenDerAngabenAbgewiesenAsync(string kuerzel, string name, string art, string fehler) =>
        await MiWirdWegenDerAngabenAbgewiesenAsync(Angaben(kuerzel, name, art), fehler);

    public async Task MiKannPersonWegenKonfliktNichtAnlegenAsync(string kuerzel, string name, string art, string fehler)
    {
        var antwort = await SendeAlsMiAsync(Angaben(kuerzel, name, art));
        PersonenApi.PruefeKonflikt(antwort, fehler);
    }

    public async Task Gegeben999PersonenAsync()
    {
        await using var verbindung = new SqlConnection(_datenbank.Verbindungszeichenfolge);
        await verbindung.OpenAsync();
        await using var befehl = verbindung.CreateCommand();
        befehl.CommandText = """
            INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm)
                 SELECT CONCAT(N'fuell', value), N'Füllperson', 2, SYSDATETIMEOFFSET()
                   FROM GENERATE_SERIES(1, 996);
            """;
        await befehl.ExecuteNonQueryAsync();
        Assert.That(await ZaehleAsync(), Is.EqualTo((999, 3)));
    }

    public async Task DannIstDieZugangsgrenzeWirksamAsync()
    {
        var angaben = Angaben("grenze", "Probe", "agent");
        var zuGross = angaben.PadRight(16385);
        await PruefeOhneAnlageAsync(_api.SendeAsync(zuGross, null, "text/plain"), PersonenApi.PruefeSitzungFehlt);
        await PruefeOhneAnlageAsync(_api.SendeAsync(zuGross, _mi, "text/plain"), PersonenApi.PruefeKeinJson);
        await _api.PruefeAbweisungVorDemLesenAsync(_mi);
        Assert.That(await ZaehleAsync(), Is.EqualTo((3, 3)));
        await PruefeOhneAnlageAsync(_api.SendeAsync(zuGross, _mi), PersonenApi.PruefeZuGross);
        await PruefeOhneAnlageAsync(_api.SendeAsync(angaben.PadRight(1024 * 1024), _mi, gestueckelt: true), PersonenApi.PruefeZuGross);
        var erlaubt = await _api.SendeAsync(angaben.PadRight(16384), _mi);
        PersonenApi.PruefeAngelegt(erlaubt, "grenze", "Probe", "agent");
    }

    public async Task SuperadminLegtBenutzerAnAsync(string anmeldename, string kuerzel)
    {
        var antwort = await _api.LegeBenutzerAnAsync(anmeldename, kuerzel);
        PersonenApi.PruefeBenutzerAngelegt(antwort);
    }

    public async Task SuperadminKannBenutzerMitVergebenemKuerzelNichtAnlegenAsync(string anmeldename, string kuerzel)
    {
        var antwort = await _api.LegeBenutzerAnAsync(anmeldename, kuerzel);
        PersonenApi.PruefeKonflikt(antwort, "benutzer.kuerzel-vergeben");
    }

    public Task DannKannEinAbgebildeterMenschSichNichtAnmeldenAsync() => _api.PruefeAnmeldungAbgewiesenAsync("pk");

    public async Task DannBleibtDieArtUnveraendertAsync()
    {
        await _api.PruefeArtIstNichtAenderbarAsync(_mi);
        var personen = await PersonenMitKuerzelAsync("entw");
        Assert.That(personen.Select(person => person.Art), Is.EqualTo(new byte[] { 2 }));
    }

    public Task<IReadOnlyList<Personenzeile>> PersonenMitKuerzelAsync(string kuerzel) =>
        Benutzerbestand.PersonenMitKuerzelAsync(_datenbank.Verbindungszeichenfolge, kuerzel);

    public async Task<(int Personen, int Benutzer)> ZaehleAsync() =>
        (await Benutzerbestand.AnzahlPersonenAsync(_datenbank.Verbindungszeichenfolge),
            await Benutzerbestand.AnzahlBenutzerAsync(_datenbank.Verbindungszeichenfolge));

    public async Task DannStehenNurKennungenImProtokollAsync(string marke)
    {
        // Geordnetes Beenden leert die Protokollsenken vor dem Zählen.
        await _instanz.BeendeGeordnetAsync();
        var protokoll = _instanz.Konsolenprotokoll();
        var angelegt = protokoll.Where(zeile => zeile.Ereignis == "person.angelegt").ToArray();
        Assert.That(angelegt.Select(zeile => (zeile.Text("kuerzel"), zeile.Text("art"))),
            Is.EqualTo(new[] { ("entw", "agent") }));
        var abgewiesen = protokoll.Where(zeile => zeile.Ereignis == "person.anlegen-abgewiesen");
        Assert.That(abgewiesen.Select(zeile => zeile.Text("grund")), Is.EqualTo(new[] { "kuerzel-vergeben", "ungueltig" }));
        bool EnthaeltMarke(string zeile) => zeile.Contains(marke, StringComparison.Ordinal);
        var roheZeilen = _instanz.Konsolenausgabe().Concat(_instanz.RoheDateizeilen()).ToArray();
        Assert.That(roheZeilen.Count(EnthaeltMarke), Is.Zero);
        Assert.That(roheZeilen.Append($"{{\"name\":\"{marke}\"}}").Count(EnthaeltMarke), Is.EqualTo(1));
        Assert.That(_gesendetePersonenangaben.Count(EnthaeltMarke), Is.EqualTo(3));
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await _instanz.BeendeGeordnetAsync();
        }
        finally
        {
            await _instanz.DisposeAsync();
            await _konfiguration.DisposeAsync();
            await _datenbank.DisposeAsync();
        }
    }

    private static string Angaben(string kuerzel, string name, string art) => JsonSerializer.Serialize(new { kuerzel, name, art });

    private Task<Apiantwort> SendeAlsMiAsync(string inhalt)
    {
        _gesendetePersonenangaben.Add(inhalt);
        return _api.SendeAsync(inhalt, _mi);
    }

    private async Task PruefeOhneAnlageAsync(Task<Apiantwort> anfrage, Action<Apiantwort> pruefeAbweisung)
    {
        pruefeAbweisung(await anfrage);
        Assert.That(await ZaehleAsync(), Is.EqualTo((3, 3)));
    }
}
