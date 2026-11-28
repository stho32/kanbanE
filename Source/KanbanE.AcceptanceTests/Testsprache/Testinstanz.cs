using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using KanbanE.BL.Instanz;

namespace KanbanE.AcceptanceTests.Testsprache;

internal sealed class Testinstanz : IAsyncDisposable
{
    private readonly Programmprozess _prozess;
    private readonly ApiTreiber _apiTreiber = new();
    private readonly BrowserTreiber _browserTreiber = new();

    private Testinstanz(Programmprozess prozess)
    {
        _prozess = prozess;
        ErsteAntwortAm = DateTimeOffset.UtcNow;
    }

    public DateTimeOffset ErsteAntwortAm { get; }

    public int ProzessId => _prozess.ProzessId;

    public string Adresse => _prozess.Adresse;

    public static async Task<Testinstanz> StarteAsync(Testkonfiguration konfiguration, string adresse, IReadOnlyDictionary<string, string>? umgebung, IReadOnlyList<string>? argumente, string? konfigurationspfad = null)
    {
        var prozess = Programmprozess.Starte(konfiguration, adresse, umgebung, argumente, konfigurationspfad);
        try
        {
            await prozess.WarteAufBereitschaftAsync();
        }
        catch
        {
            await prozess.DisposeAsync();
            throw;
        }

        return new Testinstanz(prozess);
    }

    public async Task<Instanzauskunft> RufeInstanzAsync()
    {
        return await _apiTreiber.RufeInstanzAsync(Adresse);
    }

    public async Task<Apiantwort> RufeAsync(string pfad)
    {
        return await _apiTreiber.RufeAsync(Adresse, pfad);
    }

    public async Task<Startseite> OeffneOberflaecheAsync()
    {
        return await _browserTreiber.OeffneOberflaecheAsync(Adresse);
    }

    public async Task<string> WarteAufStartzeileAsync()
    {
        return await _prozess.WarteAufStartzeileAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _prozess.DisposeAsync();
    }
}
