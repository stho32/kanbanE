using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

// Die Einrichtungssperre antwortet vor dem Routing: während der Einrichtung gibt es nie 404 oder 405 mit Allow.
internal sealed class FalscheMethodeInDerEinrichtung : IAsyncDisposable
{
    private readonly Testdatenbank _datenbank;
    private readonly Testkonfiguration _konfiguration;
    private readonly Testinstanz _instanz;

    private FalscheMethodeInDerEinrichtung(Testdatenbank datenbank, Testkonfiguration konfiguration, Testinstanz instanz)
    {
        _datenbank = datenbank;
        _konfiguration = konfiguration;
        _instanz = instanz;
    }

    public Testinstanz Instanz => _instanz;

    public static async Task<FalscheMethodeInDerEinrichtung> GegebenEineInstanzOhneEinrichtungAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(datenbank.Verbindungszeichenfolge, "127.0.0.1", out var port, logStufe: "Information");
        Testinstanz? instanz = null;
        try
        {
            instanz = await Testinstanz.StarteAsync(konfiguration, port, null, null);
            return new FalscheMethodeInDerEinrichtung(datenbank, konfiguration, instanz);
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

    public async Task DannAntwortenDieMethodenwegeWaehrendDerEinrichtungMit409Async()
    {
        Assert.That((await _instanz.RufeAsync("/api/instanz")).Status, Is.EqualTo(200), "Kontrolle");
        await PruefeGesperrtAsync("einrichtung.offen", null);

        var cookie = await EingerichteteInstanz.LegeNurSuperadminFestAsync(_instanz);
        await PruefeGesperrtAsync("einrichtung.ablage-fehlt", cookie);
    }

    private async Task PruefeGesperrtAsync(string fehler, string? cookie)
    {
        foreach (var (methode, pfad) in new[] { ("PUT", "/api/einrichtung/superadmin"), ("POST", "/api/instanz"), ("PUT", "/api/sitzung"), ("DELETE", "/api/gibt-es-nicht"), ("DELETE", "/api/benutzer-suche") })
        {
            var antwort = await _instanz.SendeAsync(new Apianfrage(new HttpMethod(methode), pfad, Cookie: cookie));
            var bleibtZu = antwort.Status == 409 && antwort.Inhalt == $"{{\"fehler\":\"{fehler}\"}}";
            Assert.That(bleibtZu, Is.True, $"{methode} {pfad}: {antwort.Status} {antwort.Inhalt}");
            Assert.That(antwort.Kopfzeilen, Has.None.StartWith("allow:"));
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _instanz.DisposeAsync();
        await _konfiguration.DisposeAsync();
        await _datenbank.DisposeAsync();
    }
}
