using System.Text;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

// I0034 B1133 (ADR-0073 Entscheidung 4): die Umgebung ist fest „Production“, auch wenn der Betreiber „Development“ setzt.
internal sealed class FehlerformUmgebung : IAsyncDisposable
{
    private readonly Testdatenbank _datenbank;
    private readonly Testkonfiguration _konfiguration;
    private readonly Testinstanz _instanz;
    private readonly string _cookie;

    private FehlerformUmgebung(Testdatenbank datenbank, Testkonfiguration konfiguration, Testinstanz instanz, string cookie)
    {
        _datenbank = datenbank;
        _konfiguration = konfiguration;
        _instanz = instanz;
        _cookie = cookie;
    }

    public static async Task<FehlerformUmgebung> GegebenEineInstanzMitUmgebungAsync(IReadOnlyDictionary<string, string> umgebung)
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        var konfiguration = Testkonfiguration.SchreibeMitFreiemPort(datenbank.Verbindungszeichenfolge, "127.0.0.1", out var port, logStufe: "Information");
        Testinstanz? instanz = null;
        try
        {
            instanz = await Testinstanz.StarteAsync(konfiguration, port, umgebung, null);
            var (cookie, _) = await EingerichteteInstanz.RichteEinAsync(instanz);
            return new FehlerformUmgebung(datenbank, konfiguration, instanz, cookie);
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

    public void DannLaeuftDasProgrammInDerUmgebungProduction()
    {
        var bereit = _instanz.Konsolenprotokoll().Single(zeile => zeile.Ereignis == "start.bereit");
        Assert.That(bereit.Text("umgebung"), Is.EqualTo("Production"));
    }

    public async Task DannAntwortetEinAbgeschnittenerKoerperMit400JsonStattMitEinerFehlerseiteAsync()
    {
        var antwort = await _instanz.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/aufgaben", "{", "application/json", Cookie: _cookie, KoerperbytesLesen: true));

        Assert.That(antwort.Status, Is.EqualTo(400), antwort.Inhalt);
        Assert.That(antwort.Kopfzeilen, Does.Contain("content-type: application/json; charset=utf-8"));
        Assert.That(Encoding.UTF8.GetString(antwort.Koerperbytes.Span), Does.StartWith("{\"fehler\":\"").And.Not.Contain("<"));
    }

    public async ValueTask DisposeAsync()
    {
        await _instanz.DisposeAsync();
        await _konfiguration.DisposeAsync();
        await _datenbank.DisposeAsync();
    }
}
