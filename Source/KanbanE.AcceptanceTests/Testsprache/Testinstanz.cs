using System.Net;
using System.Net.Sockets;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using KanbanE.BL.Instanz;

namespace KanbanE.AcceptanceTests.Testsprache;

internal sealed class Testinstanz : IAsyncDisposable
{
    private const int AntwortfristDerBereitschaftsprobeInMillisekunden = 1000;
    private const int HoechstensStartversuche = 3;
    private readonly Programmprozess _prozess;
    private readonly Testkonfiguration _konfiguration;
    private readonly ApiTreiber _apiTreiber;
    private readonly BrowserTreiber _browserTreiber = new();

    private Testinstanz(Programmprozess prozess, Testkonfiguration konfiguration, ApiTreiber apiTreiber, int port)
    {
        _prozess = prozess;
        _konfiguration = konfiguration;
        _apiTreiber = apiTreiber;
        Port = port;
        ErsteAntwortAm = DateTimeOffset.UtcNow;
    }

    public DateTimeOffset ErsteAntwortAm { get; }

    public int ProzessId => _prozess.ProzessId;

    public int Port { get; }

    public string Adresse => AdresseUeber("127.0.0.1");

    public static async Task<Testinstanz> StarteAsync(Testkonfiguration konfiguration, int port, IReadOnlyDictionary<string, string>? umgebung, IReadOnlyList<string>? argumente, string? konfigurationspfad = null, Action<int>? vorProgrammstart = null)
    {
        var darfPortWechseln = IstPortDurchEigeneDateiVorgegeben(konfiguration, port, umgebung, argumente, konfigurationspfad);
        var versuchtePorts = new List<int>(HoechstensStartversuche);
        var startport = port;
        while (true)
        {
            versuchtePorts.Add(startport);
            try
            {
                vorProgrammstart?.Invoke(startport);
                return await StarteEinmalAsync(konfiguration, startport, umgebung, argumente, konfigurationspfad);
            }
            catch (Programmprozess.VorBereitschaftBeendetException fehler) when (darfPortWechseln && fehler.BetrifftBelegtenPort(startport))
            {
                var alleVersucheErschoepft = versuchtePorts.Count == HoechstensStartversuche;
                if (alleVersucheErschoepft)
                {
                    throw new InvalidOperationException($"{fehler.Message} Versuchte Ports: {string.Join(", ", versuchtePorts)}.", fehler);
                }

                startport = konfiguration.WechsleReserviertenPort(versuchtePorts);
            }
        }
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

    public Task<(int Status, byte[] Inhalt)> RufeBytesAsync(string pfad)
    {
        return _apiTreiber.RufeBytesAsync(Adresse, pfad);
    }

    public async Task<Apiantwort> SendeAsync(Apianfrage anfrage)
    {
        // Der Weg „Ziehen“ verlangt die Instanz im Kopf (R00156); die allgemeinen Proben über alle Wege senden ohne eigene Köpfe und bekommen eine, damit sie den Weg erreichen.
        var brauchtInstanzkopf = anfrage.Zusatzkoepfe is null && anfrage.Methode == HttpMethod.Post && anfrage.Pfad.EndsWith("/ziehen", StringComparison.Ordinal);
        if (brauchtInstanzkopf)
        {
            anfrage = anfrage with { Zusatzkoepfe = [new KeyValuePair<string, string>("X-KanbanE-Instanz", "wegprobe")] };
        }

        return await _apiTreiber.SendeAsync(Adresse, anfrage);
    }

    public Task LiesStromAsync(string pfad, string cookie, Func<Func<Task<string>>, Task> pruefe, int fristInSekunden) =>
        _apiTreiber.LiesStromAsync(Adresse, pfad, cookie, pruefe, fristInSekunden);

    public Task<Stromoeffnung> OeffneStromAsync(string pfad, string? cookie, string? autorisierung, int fristInSekunden, string? wer = null) =>
        _apiTreiber.OeffneStromAsync(Adresse, pfad, cookie, autorisierung, fristInSekunden, wer);

    public Task LiesStromrahmenAsync(string pfad, string cookie, Func<Func<Task<Stromrahmen?>>, Task> pruefe, int fristInSekunden,
        string? letzteId = null) =>
        _apiTreiber.LiesStromrahmenAsync(Adresse, pfad, cookie, pruefe, fristInSekunden, letzteId);

    public Task<string?> SendeOffenenChunkAsync(string pfad, string cookie, string anfang, string methode = "POST") =>
        _apiTreiber.SendeOffenenChunkAsync(new Uri(Adresse), pfad, cookie, anfang, methode);

    public Task<string?> SendeAngekuendigtenRumpfNieAsync(string pfad, string cookie, int fristInSekunden) =>
        _apiTreiber.SendeAngekuendigtenRumpfNieAsync(new Uri(Adresse), pfad, cookie, fristInSekunden);

    public Task<Lieferergebnis> LiefereKoerperAsync(Koerperlieferung lieferung, int budgetInSekunden = 60) =>
        Koerperliefertreiber.LiefereAsync(_apiTreiber, new Uri(Adresse), lieferung, TimeSpan.FromSeconds(budgetInSekunden));

    public Task<int?> SendeHttp2TroepfelndAsync(string pfad, byte[] rumpf, int bytesJeTakt, int taktInMillisekunden, int abbruchNachMillisekunden,
        int budgetInSekunden = 60, string methode = "POST", string? cookie = null) =>
        _apiTreiber.SendeHttp2TroepfelndAsync(new Uri(Adresse), pfad, rumpf, bytesJeTakt, taktInMillisekunden, abbruchNachMillisekunden, budgetInSekunden, methode, cookie);

    public Task<string?> SendeNurKopfAsync(string pfad, string cookie, int inhaltslaenge, string methode = "POST") =>
        _apiTreiber.SendeNurKopfAsync(new Uri(Adresse), pfad, cookie, inhaltslaenge, methode);

    public Task<string?> SendeNurKopfMitKopfzeilenAsync(string methode, string pfad, IReadOnlyList<string> kopfzeilen, int inhaltslaenge, bool gestueckelt = false) =>
        _apiTreiber.SendeNurKopfMitKopfzeilenAsync(new Uri(Adresse), methode, pfad, kopfzeilen, inhaltslaenge, gestueckelt);

    public Task<string?> SendeKopfInZweiTeilenAsync(string pfad, Func<Task> beiOffenemKopf) =>
        _apiTreiber.SendeKopfInZweiTeilenAsync(new Uri(Adresse), pfad, beiOffenemKopf);

    public Task<string?> SendeErwartungVorRumpfAsync(string pfad, string? autorisierung, string? cookie) =>
        _apiTreiber.SendeErwartungVorRumpfAsync(new Uri(Adresse), pfad, autorisierung, cookie);

    public Task<Apiantwort> SendeHttp2Async(string pfad, string autorisierung, params KeyValuePair<string, string>[] koepfe) =>
        _apiTreiber.SendeHttp2Async(Adresse, pfad, autorisierung, koepfe);

    public Task<Http2Antwort> SendeHttp2RohAsync(Uri adresse, string methode, string pfad) =>
        _apiTreiber.SendeHttp2RohAsync(adresse, methode, pfad);

    public Task<Rohantwort> SendeRohAsync(string pfad, params string[] kopfzeilen) =>
        _apiTreiber.SendeRohAsync(new Uri(Adresse), pfad, kopfzeilen);

    public Task<byte[]> SendeBytesUnveraendertAsync(byte[] bytes) =>
        _apiTreiber.SendeBytesUnveraendertAsync(new Uri(Adresse), bytes);

    public Task<Rohantwort> SendeRohMitMethodeAsync(string methode, string ziel, IReadOnlyList<string> kopfzeilen, string? rumpf = null,
        bool kopfAlsUtf8 = false) =>
        _apiTreiber.SendeRohMitMethodeAsync(new Uri(Adresse), methode, ziel, kopfzeilen, rumpf, kopfAlsUtf8);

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

    public async Task<Pfadmessung> MessePfadueberschriftDerBeschreibungAsync(Seitenbreite breite, bool dunkel, string pfad)
    {
        var schluesselPin = _apiTreiber.LetzterSchluesselPin;
        if (schluesselPin is null)
        {
            throw new InvalidOperationException("Kein TLS-Handschlag gesehen, der Schlüssel-Pin fehlt.");
        }

        return await Beschreibungsansicht.MessePfadueberschriftAsync(Adresse, schluesselPin, breite, dunkel, pfad);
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

    public IReadOnlyList<Protokollzeile> Konsolenprotokoll()
    {
        return Protokollleser.AusKonsole(_prozess.Ausgabe());
    }

    public IReadOnlyList<Protokollzeile> Dateiprotokoll()
    {
        return Protokollleser.AusDatei(_konfiguration.Logordner);
    }

    public IReadOnlyList<string> NichtLesbareKonsolenzeilen()
    {
        return Protokollleser.NichtLesbareZeilen(_prozess.Ausgabe());
    }

    public IReadOnlyList<string> RoheDateizeilen()
    {
        return Protokollleser.DateiZeilen(_konfiguration.Logordner);
    }

    public string Logordner => _konfiguration.Logordner;

    public string Zertifikatsordner => _konfiguration.Zertifikatsordner;

    public string NeuerAblageordner()
    {
        return Directory.CreateDirectory(Path.Combine(_konfiguration.Ordner, $"ablage-{Guid.NewGuid():N}")).FullName;
    }

    public async Task BeendeAsync()
    {
        await _prozess.BeendeAsync();
    }

    public async Task BeendeGeordnetAsync()
    {
        await _prozess.BeendeGeordnetAsync();
    }

    public async Task<Protokollzeile> WarteAufStartzeileAsync()
    {
        return await WarteAufStartzeileMitAdresseAsync(Adresse);
    }

    public async Task<Protokollzeile> WarteAufStartzeileFuerAlleSchnittstellenAsync()
    {
        return await WarteAufStartzeileMitAdresseAsync(AdresseUeber("::"));
    }

    public async ValueTask DisposeAsync()
    {
        await _prozess.DisposeAsync();
    }

    private static bool IstPortDurchEigeneDateiVorgegeben(Testkonfiguration konfiguration, int port,
        IReadOnlyDictionary<string, string>? umgebung, IReadOnlyList<string>? argumente, string? konfigurationspfad)
    {
        var nutzeEigeneDatei = konfigurationspfad is null || Path.GetFullPath(konfigurationspfad, konfiguration.Ordner) == konfiguration.Pfad;
        var hatStartvorgaben = argumente?.Count is > 0 || HatPortvorgabeInUmgebung(umgebung);
        return nutzeEigeneDatei && !hatStartvorgaben && konfiguration.ReservierterPort == port;
    }

    private static bool HatPortvorgabeInUmgebung(IReadOnlyDictionary<string, string>? umgebung)
    {
        const string portvariable = "KANBANE_PORT";
        return umgebung?.ContainsKey(portvariable) == true || Environment.GetEnvironmentVariable(portvariable) is not null;
    }

    private static async Task<Testinstanz> StarteEinmalAsync(Testkonfiguration konfiguration, int port,
        IReadOnlyDictionary<string, string>? umgebung, IReadOnlyList<string>? argumente, string? konfigurationspfad)
    {
        var apiTreiber = ApiTreiber.MitStammzertifikat(konfiguration.Stammzertifikat);
        var prozess = Programmprozess.Starte(konfiguration, umgebung, argumente, konfigurationspfad);
        try
        {
            await prozess.WarteAufBereitschaftAsync(() => IstBereitAsync(apiTreiber, konfiguration.Stammzertifikat, $"https://127.0.0.1:{port}"));
            return new Testinstanz(prozess, konfiguration, apiTreiber, port);
        }
        catch
        {
            await prozess.DisposeAsync();
            throw;
        }
    }

    private async Task<Protokollzeile> WarteAufStartzeileMitAdresseAsync(string adresse)
    {
        var roh = await _prozess.WarteAufStartzeileAsync(adresse);
        return Protokollzeile.Lies(roh) ?? throw new InvalidOperationException($"Die Startzeile ist kein JSON: {roh}");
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
            // Ein fremder Listener darf die Prüfung auf das Prozessende nicht blockieren.
            var probe = new Apianfrage(HttpMethod.Get, "/api/instanz", AbbruchNachMillisekunden: AntwortfristDerBereitschaftsprobeInMillisekunden);
            var antwort = await apiTreiber.SendeAsync(adresse, probe);
            return antwort.Status == 200;
        }
        catch (HttpRequestException)
        {
            return false;
        }
    }
}
