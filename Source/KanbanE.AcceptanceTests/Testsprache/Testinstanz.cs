using System.Net;
using System.Net.Sockets;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using KanbanE.BL.Instanz;

namespace KanbanE.AcceptanceTests.Testsprache;

internal sealed class Testinstanz : IAsyncDisposable
{
    private readonly Programmprozess _prozess;
    private readonly ApiTreiber _apiTreiber;
    private readonly BrowserTreiber _browserTreiber = new();

    private Testinstanz(Programmprozess prozess, ApiTreiber apiTreiber, int port)
    {
        _prozess = prozess;
        _apiTreiber = apiTreiber;
        Port = port;
        ErsteAntwortAm = DateTimeOffset.UtcNow;
    }

    public DateTimeOffset ErsteAntwortAm { get; }

    public int ProzessId => _prozess.ProzessId;

    public int Port { get; }

    public string Adresse => AdresseUeber("127.0.0.1");

    public static async Task<Testinstanz> StarteAsync(Testkonfiguration konfiguration, int port, IReadOnlyDictionary<string, string>? umgebung, IReadOnlyList<string>? argumente, string? konfigurationspfad = null)
    {
        var apiTreiber = ApiTreiber.MitStammzertifikat(konfiguration.Stammzertifikat);
        var prozess = Programmprozess.Starte(konfiguration, umgebung, argumente, konfigurationspfad);
        try
        {
            await prozess.WarteAufBereitschaftAsync(() => IstBereitAsync(apiTreiber, konfiguration.Stammzertifikat, $"https://127.0.0.1:{port}"));
        }
        catch
        {
            await prozess.DisposeAsync();
            throw;
        }

        return new Testinstanz(prozess, apiTreiber, port);
    }

    public string AdresseUeber(string host)
    {
        var istIpv6Adresse = IPAddress.TryParse(host, out var adresse) && adresse.AddressFamily == AddressFamily.InterNetworkV6;
        if (istIpv6Adresse)
        {
            return $"https://[{host}]:{Port}";
        }

        return $"https://{host}:{Port}";
    }

    public async Task<Instanzauskunft> RufeInstanzAsync()
    {
        return await _apiTreiber.RufeInstanzAsync(Adresse);
    }

    public async Task<Apiantwort> RufeAsync(string pfad)
    {
        return await _apiTreiber.RufeAsync(Adresse, pfad);
    }

    public async Task<Apiantwort> SendeAsync(Apianfrage anfrage)
    {
        return await _apiTreiber.SendeAsync(Adresse, anfrage);
    }

    public async Task<string> RufeEinrichtungszustandAsync()
    {
        return await _apiTreiber.RufeEinrichtungszustandAsync(Adresse);
    }

    public async Task<Einrichtungsseite> OeffneEinrichtungsseiteAsync(Seitenbreite breite)
    {
        var schluesselPin = _apiTreiber.LetzterSchluesselPin;
        if (schluesselPin is null)
        {
            throw new InvalidOperationException("Kein TLS-Handschlag gesehen, der Schlüssel-Pin fehlt.");
        }

        return await Einrichtungsseite.StarteAsync(Adresse, schluesselPin, breite);
    }

    public async Task<Anmeldeseite> StarteAnmeldeseiteAsync(Darstellung? darstellung = null)
    {
        var schluesselPin = _apiTreiber.LetzterSchluesselPin;
        if (schluesselPin is null)
        {
            throw new InvalidOperationException("Kein TLS-Handschlag gesehen, der Schlüssel-Pin fehlt.");
        }

        return await Anmeldeseite.StarteAsync(Adresse, schluesselPin, Seitenbreite.Breit, WaehleDarstellung(darstellung));
    }

    public async Task<Tlsversuch> VersucheInstanzUeberAsync(string host)
    {
        return await _apiTreiber.VersucheInstanzAsync(AdresseUeber(host));
    }

    public async Task<Tlsversuch> VersucheInstanzOhneStammzertifikatUeberAsync(string host)
    {
        return await ApiTreiber.OhneStammzertifikat().VersucheInstanzAsync(AdresseUeber(host));
    }

    public async Task<Startseite> OeffneOberflaecheAsync()
    {
        return await OeffneOberflaecheUeberAsync("127.0.0.1");
    }

    public async Task<Startseite> OeffneOberflaecheUeberAsync(string host)
    {
        var schluesselPin = _apiTreiber.LetzterSchluesselPin;
        if (schluesselPin is null)
        {
            throw new InvalidOperationException("Kein TLS-Handschlag gesehen, der Schlüssel-Pin fehlt.");
        }

        return await _browserTreiber.OeffneOberflaecheAsync($"{AdresseUeber(host)}/", schluesselPin);
    }

    public async Task<string> OeffneOberflaecheOhneSchluesselPinUeberAsync(string host)
    {
        return await _browserTreiber.VersucheOberflaecheOhneSchluesselPinAsync($"{AdresseUeber(host)}/");
    }

    public async Task<Klartextantwort> SendeKlartextAsync(string pfad)
    {
        return await Klartextprobe.SendeAsync("127.0.0.1", Port, pfad);
    }

    public IReadOnlyList<int> LauschendePorts()
    {
        return Testumgebung.LauschendePorts.DesProzesses(ProzessId);
    }

    public IReadOnlyList<string> Konsolenausgabe()
    {
        return [.. _prozess.Ausgabe(), .. _prozess.Fehlerausgabe()];
    }

    public async Task<string> WarteAufStartzeileAsync()
    {
        return await _prozess.WarteAufStartzeileAsync(Adresse);
    }

    public async Task<string> WarteAufStartzeileFuerAlleSchnittstellenAsync()
    {
        return await _prozess.WarteAufStartzeileAsync(AdresseUeber("::"));
    }

    public async ValueTask DisposeAsync()
    {
        await _prozess.DisposeAsync();
    }

    private static Darstellung WaehleDarstellung(Darstellung? gewuenscht)
    {
        if (gewuenscht is null)
        {
            return Darstellung.Desktop;
        }

        return gewuenscht;
    }

    private static async Task<bool> IstBereitAsync(ApiTreiber apiTreiber, string stammzertifikat, string adresse)
    {
        var stammzertifikatLiegtVor = File.Exists(stammzertifikat);
        if (!stammzertifikatLiegtVor)
        {
            return false;
        }

        try
        {
            var antwort = await apiTreiber.RufeAsync(adresse, "/api/instanz");
            return antwort.Status == 200;
        }
        catch (HttpRequestException)
        {
            return false;
        }
    }
}
