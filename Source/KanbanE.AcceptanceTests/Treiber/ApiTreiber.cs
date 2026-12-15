using System.Collections.Immutable;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using System.Text;
using KanbanE.BL.Instanz;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class ApiTreiber
{
    private readonly string? _stammzertifikatPfad;

    private ApiTreiber(string? stammzertifikatPfad)
    {
        _stammzertifikatPfad = stammzertifikatPfad;
    }

    public string? LetzterSchluesselPin { get; private set; }

    public static ApiTreiber MitStammzertifikat(string stammzertifikatPfad)
    {
        return new ApiTreiber(stammzertifikatPfad);
    }

    public static ApiTreiber OhneStammzertifikat()
    {
        return new ApiTreiber(null);
    }

    public async Task<Instanzauskunft> RufeInstanzAsync(string adresse)
    {
        var antwort = await RufeAsync(adresse, "/api/instanz");
        if (antwort.Status != 200)
        {
            throw new InvalidOperationException($"GET /api/instanz antwortete {antwort.Status}.");
        }

        var gelesen = JsonSerializer.Deserialize<Instanzantwort>(antwort.Inhalt, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (gelesen?.Adresse is null || gelesen.Version is null || gelesen.Einrichtung is null || gelesen.Datenbank is null || gelesen.Ablage is null)
        {
            throw new InvalidOperationException("GET /api/instanz lieferte nicht Adresse, Version, Einrichtung, Datenbank und Ablage.");
        }

        return new Instanzauskunft(gelesen.Adresse, gelesen.Version, gelesen.Einrichtung, gelesen.Datenbank, gelesen.Ablage);
    }

    public async Task<Apiantwort> RufeAsync(string adresse, string pfad)
    {
        return await SendeAsync(adresse, new Apianfrage(HttpMethod.Get, pfad));
    }

    public async Task<(int Status, byte[] Inhalt)> RufeBytesAsync(string adresse, string pfad)
    {
        using var client = ErzeugeClient();
        using var antwort = await client.GetAsync(adresse + pfad);
        var inhalt = await antwort.Content.ReadAsByteArrayAsync();
        return ((int)antwort.StatusCode, inhalt);
    }

    public async Task<Apiantwort> SendeAsync(string adresse, Apianfrage anfrage)
    {
        var unveraenderterPfad = new Uri($"{adresse}{anfrage.Pfad}", new UriCreationOptions { DangerousDisablePathAndQueryCanonicalization = true });
        string? verbindungshost = null;
        if (anfrage.Host is not null)
        {
            verbindungshost = unveraenderterPfad.IdnHost;
        }

        using var client = ErzeugeClient(verbindungshost);
        using var nachricht = new HttpRequestMessage(anfrage.Methode, unveraenderterPfad);
        if (anfrage.Http2)
        {
            nachricht.Version = HttpVersion.Version20;
            nachricht.VersionPolicy = HttpVersionPolicy.RequestVersionExact;
        }

        FuegeInhaltHinzu(nachricht, anfrage);
        nachricht.Headers.ExpectContinue = anfrage.Inhalt is not null && !anfrage.Gestueckelt && anfrage.Inhalt.Length > 1024 * 1024 ? true : null;
        FuegeKopfzeilenHinzu(nachricht, anfrage);

        using var antwort = await SendeOderMeldeAbbruchAsync(client, nachricht, anfrage);
        if (antwort is null)
        {
            return new Apiantwort(0, "", [], []);
        }

        if (anfrage.Http2)
        {
            Assert.That(antwort.Version, Is.EqualTo(HttpVersion.Version20), "die Probe lief wirklich über HTTP/2");
        }

        var inhalt = await antwort.Content.ReadAsStringAsync();
        var gesetzteCookies = LiesGesetzteCookies(antwort);
        var kopfzeilen = LiesKopfzeilen(antwort);
        ReadOnlyMemory<byte> koerperbytes = default;
        if (anfrage.KoerperbytesLesen)
        {
            koerperbytes = await antwort.Content.ReadAsByteArrayAsync();
        }

        return new Apiantwort((int)antwort.StatusCode, inhalt, gesetzteCookies, kopfzeilen, koerperbytes);
    }

    // HTTP/2 schneidet Leerraum am Rand eines Kopfwerts nicht ab (anders als Kestrel über HTTP/1.1, PO 6 zu I0032).
    public async Task<Apiantwort> SendeHttp2Async(string adresse, string pfad, string autorisierung, IReadOnlyList<KeyValuePair<string, string>> koepfe)
    {
        using var client = ErzeugeClient();
        using var anfrage = new HttpRequestMessage(HttpMethod.Get, adresse + pfad)
        {
            Version = HttpVersion.Version20,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact
        };
        anfrage.Headers.TryAddWithoutValidation("Authorization", autorisierung);
        foreach (var kopf in koepfe)
        {
            anfrage.Headers.TryAddWithoutValidation(kopf.Key, kopf.Value);
        }

        using var antwort = await client.SendAsync(anfrage);
        Assert.That(antwort.Version, Is.EqualTo(HttpVersion.Version20));
        return new Apiantwort((int)antwort.StatusCode, await antwort.Content.ReadAsStringAsync(), [], []);
    }

    public async Task LiesStromAsync(string adresse, string pfad, string cookie, Func<Func<Task<string>>, Task> pruefe, int fristInSekunden)
    {
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(fristInSekunden));
        using var client = ErzeugeClient();
        using var anfrage = new HttpRequestMessage(HttpMethod.Get, adresse + pfad)
        {
            Version = HttpVersion.Version20,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact
        };
        anfrage.Headers.TryAddWithoutValidation("Cookie", cookie);
        using var antwort = await client.SendAsync(anfrage, HttpCompletionOption.ResponseHeadersRead, frist.Token);
        Assert.That((int)antwort.StatusCode, Is.EqualTo(200));
        Assert.That(antwort.Content.Headers.ContentType?.MediaType, Is.EqualTo("text/event-stream"));
        Assert.That(antwort.Version, Is.EqualTo(HttpVersion.Version20));
        Assert.That(antwort.Headers.CacheControl?.NoStore, Is.True);
        using var strom = new StreamReader(await antwort.Content.ReadAsStreamAsync(frist.Token));
        Assert.That(await strom.ReadLineAsync(frist.Token), Is.EqualTo("retry: 2000"));
        await pruefe(() => LiesNaechsteMeldungAsync(strom, frist.Token));
    }

    public Task<Stromoeffnung> OeffneStromAsync(string adresse, string pfad, string? cookie, string? autorisierung, int fristInSekunden) =>
        Stromoeffnung.OeffneAsync(ErzeugeClient(), adresse, pfad, cookie, autorisierung, fristInSekunden, LiesKopfzeilen);

    // Wie LiesStromAsync, liefert aber je Rahmen Art und Daten; am Ende des Stroms null statt einer Ausnahme.
    public async Task LiesStromrahmenAsync(string adresse, string pfad, string cookie, Func<Func<Task<Stromrahmen?>>, Task> pruefe,
        int fristInSekunden, string? letzteId = null)
    {
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(fristInSekunden));
        using var client = ErzeugeClient();
        using var anfrage = new HttpRequestMessage(HttpMethod.Get, adresse + pfad)
        {
            Version = HttpVersion.Version20,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact
        };
        anfrage.Headers.TryAddWithoutValidation("Cookie", cookie);
        if (letzteId is not null)
        {
            anfrage.Headers.TryAddWithoutValidation("Last-Event-ID", letzteId);
        }

        using var antwort = await client.SendAsync(anfrage, HttpCompletionOption.ResponseHeadersRead, frist.Token);
        Assert.That((int)antwort.StatusCode, Is.EqualTo(200));
        using var strom = new StreamReader(await antwort.Content.ReadAsStreamAsync(frist.Token));
        Assert.That(await strom.ReadLineAsync(frist.Token), Is.EqualTo("retry: 2000"));
        await pruefe(() => LiesNaechstenRahmenAsync(strom, frist.Token));
    }

    private static async Task<Stromrahmen?> LiesNaechstenRahmenAsync(StreamReader strom, CancellationToken ct)
    {
        string? art = null;
        string? daten = null;
        while (await strom.ReadLineAsync(ct) is { } zeile)
        {
            var istRahmenende = zeile.Length == 0 && daten is not null;
            if (istRahmenende)
            {
                return new Stromrahmen(art, daten!);
            }

            if (zeile.StartsWith("event: ", StringComparison.Ordinal))
            {
                art = zeile["event: ".Length..];
            }

            if (zeile.StartsWith("data: ", StringComparison.Ordinal))
            {
                daten = zeile["data: ".Length..];
            }
        }

        return null;
    }

    private static async Task<string> LiesNaechsteMeldungAsync(StreamReader strom, CancellationToken ct)
    {
        const string datenpraefix = "data: ";
        while (await strom.ReadLineAsync(ct) is { } zeile)
        {
            if (zeile.StartsWith(datenpraefix, StringComparison.Ordinal))
            {
                return zeile[datenpraefix.Length..];
            }
        }

        throw new EndOfStreamException("Der Ereignisstrom endete vor dem erwarteten Weckruf.");
    }

    public async Task<string?> SendeOffenenChunkAsync(Uri adresse, string pfad, string cookie, string anfang, string methode = "POST")
    {
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        using var tcp = new TcpClient();
        await using var tls = await VerbindeTlsAsync(tcp, adresse, frist.Token);
        var inhalt = Encoding.UTF8.GetBytes(anfang);
        const int angekuendigteChunkGroesse = 1024 * 1024;
        var kopf = $"{methode} {pfad} HTTP/1.1\r\nHost: {adresse.Authority}\r\nCookie: {cookie}\r\nContent-Type: application/json\r\n" +
            $"Transfer-Encoding: chunked\r\nConnection: close\r\n\r\n{angekuendigteChunkGroesse:X}\r\n";
        await tls.WriteAsync(Encoding.ASCII.GetBytes(kopf), frist.Token);
        await tls.WriteAsync(inhalt, frist.Token);
        await tls.FlushAsync(frist.Token);
        using var antwort = new StreamReader(tls);
        return await antwort.ReadLineAsync(frist.Token);
    }

    // Kündigt einen Rumpf an und liefert ihn nie: Der Server beendet die Anfrage erst an der Mindestrate seines Transports.
    public async Task<string?> SendeAngekuendigtenRumpfNieAsync(Uri adresse, string pfad, string cookie, int frist)
    {
        using var ende = new CancellationTokenSource(TimeSpan.FromSeconds(frist));
        using var tcp = new TcpClient();
        await using var tls = await VerbindeTlsAsync(tcp, adresse, ende.Token);
        var kopf = $"PUT {pfad} HTTP/1.1\r\nHost: {adresse.Authority}\r\nCookie: {cookie}\r\nContent-Type: application/json\r\n" +
            "Content-Length: 4096\r\nConnection: close\r\n\r\n";
        await tls.WriteAsync(Encoding.ASCII.GetBytes(kopf), ende.Token);
        await tls.WriteAsync(Encoding.ASCII.GetBytes("{\"text\":\""), ende.Token);
        await tls.FlushAsync(ende.Token);
        using var antwort = new StreamReader(tls);
        return await antwort.ReadLineAsync(ende.Token);
    }

    // HTTP/2 über ALPN: der Körper kommt mit eigener Rate; nach `abbruchNachMillisekunden` bricht der Client den Strom ab (0 = nie).
    // Liefert den Status der Antwort oder null, wenn der Strom ohne Antwort endete (der Server bricht bei zu niedriger Rate die Verbindung ab).
    public async Task<int?> SendeHttp2TroepfelndAsync(Uri adresse, string pfad, byte[] rumpf, int bytesJeTakt, int taktInMillisekunden,
        int abbruchNachMillisekunden, int budgetInSekunden, string methode = "POST", string? cookie = null)
    {
        using var ende = new CancellationTokenSource(TimeSpan.FromSeconds(budgetInSekunden));
        if (abbruchNachMillisekunden > 0)
        {
            ende.CancelAfter(abbruchNachMillisekunden);
        }

        using var client = ErzeugeClient();
        client.Timeout = Timeout.InfiniteTimeSpan;
        using var anfrage = new HttpRequestMessage(new HttpMethod(methode), new Uri(adresse, pfad))
        {
            Version = HttpVersion.Version20,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
            Content = new TroepfelInhalt(rumpf, bytesJeTakt, taktInMillisekunden)
        };
        if (cookie is not null)
        {
            anfrage.Headers.TryAddWithoutValidation("Cookie", cookie);
        }

        anfrage.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/json");
        try
        {
            using var antwort = await client.SendAsync(anfrage, HttpCompletionOption.ResponseHeadersRead, ende.Token);
            return (int)antwort.StatusCode;
        }
        catch (Exception fehler) when (fehler is HttpRequestException or OperationCanceledException or IOException)
        {
            // Der Server beendet den Strom (Mindestrate) oder der Client gibt auf: beides ist hier der erwartete Ausgang.
            TestContext.Out.WriteLine($"HTTP/2 ohne Antwort: {fehler.GetType().Name}: {fehler.Message}");
            return null;
        }
    }

    public async Task<string?> SendeNurKopfAsync(Uri adresse, string pfad, string cookie, int inhaltslaenge, string methode = "POST")
    {
        using var ende = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var tcp = new TcpClient();
        await using var tls = await VerbindeTlsAsync(tcp, adresse, ende.Token);
        var kopf = $"{methode} {pfad} HTTP/1.1\r\nHost: {adresse.Authority}\r\nCookie: {cookie}\r\n" +
            $"Content-Type: application/json\r\nContent-Length: {inhaltslaenge}\r\nConnection: close\r\n\r\n";
        await tls.WriteAsync(Encoding.ASCII.GetBytes(kopf), ende.Token);
        await tls.FlushAsync(ende.Token);
        using var antwort = new StreamReader(tls);
        return await antwort.ReadLineAsync(ende.Token);
    }

    // Sendet nur den Kopf mit den gegebenen Kopfzeilen (etwa Authorization und X-KanbanE-Wer) und kündigt einen Rumpf an, den er nie liefert (Content-Length oder chunked);
    // liefert die Statuszeile der Antwort — der Beweis, dass der Server antwortet, bevor das erste Körperbyte da ist (I0046).
    public async Task<string?> SendeNurKopfMitKopfzeilenAsync(Uri adresse, string methode, string pfad, IReadOnlyList<string> kopfzeilen, int inhaltslaenge, bool gestueckelt)
    {
        using var ende = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        using var tcp = new TcpClient();
        await using var tls = await VerbindeTlsAsync(tcp, adresse, ende.Token);
        var laenge = gestueckelt ? "Transfer-Encoding: chunked" : $"Content-Length: {inhaltslaenge}";
        var kopf = $"{methode} {pfad} HTTP/1.1\r\nHost: {adresse.Authority}\r\n{string.Concat(kopfzeilen.Select(zeile => zeile + "\r\n"))}" +
            $"Content-Type: application/json\r\n{laenge}\r\nConnection: close\r\n\r\n";
        await tls.WriteAsync(Encoding.ASCII.GetBytes(kopf), ende.Token);
        await tls.FlushAsync(ende.Token);
        using var antwort = new StreamReader(tls);
        return await antwort.ReadLineAsync(ende.Token);
    }

    // Sendet den Kopf in zwei Teilen; `beiOffenemKopf` läuft, solange der Kopf noch nicht vollständig ist. Liefert die Statuszeile der Antwort.
    public async Task<string?> SendeKopfInZweiTeilenAsync(Uri adresse, string pfad, Func<Task> beiOffenemKopf)
    {
        using var ende = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        using var tcp = new TcpClient();
        await using var tls = await VerbindeTlsAsync(tcp, adresse, ende.Token);
        var anfang = $"GET {pfad} HTTP/1.1\r\nHost: {adresse.Authority}\r\nConnection: close\r\n";
        await tls.WriteAsync(Encoding.ASCII.GetBytes(anfang), ende.Token);
        await tls.FlushAsync(ende.Token);
        await beiOffenemKopf();
        await tls.WriteAsync("\r\n"u8.ToArray(), ende.Token);
        await tls.FlushAsync(ende.Token);
        using var antwort = new StreamReader(tls);
        return await antwort.ReadLineAsync(ende.Token);
    }

    public async Task<string?> SendeErwartungVorRumpfAsync(Uri adresse, string pfad, string? autorisierung, string? cookie)
    {
        using var ende = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        using var tcp = new TcpClient();
        await using var tls = await VerbindeTlsAsync(tcp, adresse, ende.Token);
        var kopf = $"POST {pfad} HTTP/1.1\r\nHost: {adresse.Authority}\r\n";
        if (autorisierung is not null)
        {
            kopf += $"Authorization: {autorisierung}\r\n";
        }
        if (cookie is not null)
        {
            kopf += $"Cookie: {cookie}\r\n";
        }
        kopf += "Content-Type: application/json\r\nContent-Length: 15\r\nExpect: 100-continue\r\nConnection: close\r\n\r\n";
        await tls.WriteAsync(Encoding.ASCII.GetBytes(kopf), ende.Token);
        await tls.FlushAsync(ende.Token);
        using var antwort = new StreamReader(tls);
        return await antwort.ReadLineAsync(ende.Token);
    }

    // Schickt jede Kopfzeile unverändert und einzeln über eine rohe TLS-Verbindung: HttpClient würde zwei
    // gleichnamige Zeilen zu einem Wert zusammenfassen und so die Mehrfachzeile vor dem Server verstecken.
    public async Task<Rohantwort> SendeRohAsync(Uri adresse, string pfad, IReadOnlyList<string> kopfzeilen)
    {
        using var ende = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        using var tcp = new TcpClient();
        await using var tls = await VerbindeTlsAsync(tcp, adresse, ende.Token);
        var anfrage = $"GET {pfad} HTTP/1.1\r\nHost: {adresse.Authority}\r\n{string.Concat(kopfzeilen.Select(zeile => zeile + "\r\n"))}Connection: close\r\n\r\n";
        await tls.WriteAsync(Encoding.ASCII.GetBytes(anfrage), ende.Token);
        await tls.FlushAsync(ende.Token);
        using var puffer = new MemoryStream();
        await tls.CopyToAsync(puffer, ende.Token);
        return Rohantwort.Lies(puffer.ToArray());
    }

    // Die Bytes gehen unverändert hinaus, ohne dass der Treiber sie zu einer Anfrage ergänzt: so lassen sich Anfragen senden, die Kestrel schon vor der
    // Anwendung abweist. Gelesen wird bis zum Ende der Verbindung; bricht der Server sie vorher ab, zählt, was bis dahin ankam.
    public async Task<byte[]> SendeBytesUnveraendertAsync(Uri adresse, byte[] bytes)
    {
        using var ende = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        using var tcp = new TcpClient();
        await using var tls = await VerbindeTlsAsync(tcp, adresse, ende.Token);
        using var puffer = new MemoryStream();
        try
        {
            await tls.WriteAsync(bytes, ende.Token);
            await tls.FlushAsync(ende.Token);
            await tls.CopyToAsync(puffer, ende.Token);
        }
        catch (Exception fehler) when (fehler is IOException or SocketException or OperationCanceledException or ObjectDisposedException)
        {
            // Der Server hat die Verbindung beendet, bevor alle Bytes draußen waren; die Antwort bis dahin gilt.
        }

        return puffer.ToArray();
    }

    // Wie SendeRohAsync, aber mit Methode und Rumpf: das Request-Target geht Byte für Byte so hinaus, wie es dasteht — HttpClient und Uri
    // lösen Punktsegmente auf und dekodieren %2E, die Probe mäße sonst den Client (Angriffsmatrix I0108, Linie „L2 roh“).
    public async Task<Rohantwort> SendeRohMitMethodeAsync(Uri adresse, string methode, string ziel, IReadOnlyList<string> kopfzeilen, string? rumpf,
        bool kopfAlsUtf8 = false)
    {
        using var ende = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        using var tcp = new TcpClient();
        await using var tls = await VerbindeTlsAsync(tcp, adresse, ende.Token);
        var rumpfbytes = Encoding.UTF8.GetBytes(rumpf ?? "");
        var laenge = "";
        if (rumpf is not null)
        {
            laenge = $"Content-Length: {rumpfbytes.Length}\r\n";
        }

        await tls.WriteAsync(Anfragekopf(adresse.Authority, methode, ziel, kopfzeilen, laenge, kopfAlsUtf8), ende.Token);
        await tls.WriteAsync(rumpfbytes, ende.Token);
        await tls.FlushAsync(ende.Token);
        using var puffer = new MemoryStream();
        await tls.CopyToAsync(puffer, ende.Token);
        return Rohantwort.Lies(puffer.ToArray());
    }

    // Die Bytes des Kopfes, wie sie hinausgehen: Anfragezeile, Host und Rahmen sind immer ASCII; nur die Kopfzeilen des Aufrufers gehen auf Wunsch als
    // UTF-8, jedes Zeichen mit seinen eigenen Bytes (é als C3 A9, nie als zweimal kodiertes Latin-1).
    internal static byte[] Anfragekopf(string authority, string methode, string ziel, IReadOnlyList<string> kopfzeilen, string laenge, bool kopfAlsUtf8)
    {
        var kopfzeilenkodierung = kopfAlsUtf8 ? Encoding.UTF8 : Encoding.ASCII;
        var bytes = new List<byte>();
        bytes.AddRange(Encoding.ASCII.GetBytes($"{methode} {ziel} HTTP/1.1\r\nHost: {authority}\r\n"));
        foreach (var zeile in kopfzeilen)
        {
            bytes.AddRange(kopfzeilenkodierung.GetBytes(zeile));
            bytes.AddRange("\r\n"u8.ToArray());
        }

        bytes.AddRange(Encoding.ASCII.GetBytes($"{laenge}Connection: close\r\n\r\n"));
        return [.. bytes];
    }

    // Eine h2-Anfrage mit Rohrahmen: `:path` geht unverändert hinaus (HttpClient löste `..` selbst auf); der Aushandlung per ALPN wird vertraut und belegt.
    public async Task<Http2Antwort> SendeHttp2RohAsync(Uri adresse, string methode, string pfad)
    {
        using var ende = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        var caPfad = _stammzertifikatPfad ?? throw new InvalidOperationException("Die Test-CA fehlt.");
        using var ca = X509Certificate2.CreateFromPem(File.ReadAllText(caPfad));
        using var tcp = new TcpClient();
        await tcp.ConnectAsync(adresse.Host, adresse.Port, ende.Token);
        await using var tls = new SslStream(tcp.GetStream(), false, (_, zertifikat, _, fehler) => PruefeGegenStammzertifikat(ca, zertifikat, fehler));
        await tls.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = adresse.Host, ApplicationProtocols = [SslApplicationProtocol.Http2] }, ende.Token);
        Assert.That(tls.NegotiatedApplicationProtocol, Is.EqualTo(SslApplicationProtocol.Http2), "die Anwendung bietet h2 an HTTPS an");
        return await Http2Rohprobe.SendeAsync(tls, methode, adresse.Authority, pfad, ende.Token);
    }

    public Task<SslStream> VerbindeRohAsync(TcpClient tcp, Uri adresse, CancellationToken ct) => VerbindeTlsAsync(tcp, adresse, ct);

    private async Task<SslStream> VerbindeTlsAsync(TcpClient tcp, Uri adresse, CancellationToken ct)
    {
        var caPfad = _stammzertifikatPfad ?? throw new InvalidOperationException("Die Test-CA fehlt.");
        using var ca = X509Certificate2.CreateFromPem(File.ReadAllText(caPfad));
        await tcp.ConnectAsync(adresse.Host, adresse.Port, ct);
        var tls = new SslStream(tcp.GetStream(), false, (_, zertifikat, _, fehler) => PruefeGegenStammzertifikat(ca, zertifikat, fehler));
        await tls.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = adresse.Host }, ct);
        return tls;
    }

    private static async Task<HttpResponseMessage?> SendeOderMeldeAbbruchAsync(HttpClient client, HttpRequestMessage nachricht, Apianfrage anfrage)
    {
        try
        {
            using var abbruch = new CancellationTokenSource();
            if (anfrage.AbbruchNachMillisekunden is int frist)
            {
                abbruch.CancelAfter(frist);
            }

            return await client.SendAsync(nachricht, abbruch.Token);
        }
        catch (OperationCanceledException) when (anfrage.AbbruchNachMillisekunden is not null)
        {
            // Der Client gibt auf, während der Server noch wartet: die Antwort geht bewusst verloren.
            return null;
        }
        catch (HttpRequestException fehler) when (anfrage.Gestueckelt && fehler.InnerException is IOException)
        {
            // Der Server beendet die Verbindung, noch während der Client den Rest sendet; die Antwort geht dabei verloren.
            return null;
        }
    }

    public async Task<string> RufeEinrichtungszustandAsync(string adresse)
    {
        var antwort = await RufeAsync(adresse, "/api/instanz");
        if (antwort.Status != 200)
        {
            throw new InvalidOperationException($"GET /api/instanz antwortete {antwort.Status}.");
        }

        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var hatEinrichtung = dokument.RootElement.TryGetProperty("einrichtung", out var einrichtung);
        if (!hatEinrichtung)
        {
            return "(fehlt)";
        }

        return einrichtung.GetString() ?? "(leer)";
    }

    public async Task<Tlsversuch> VersucheInstanzAsync(string adresse)
    {
        try
        {
            var auskunft = await RufeInstanzAsync(adresse);
            return Tlsversuch.Bestanden(auskunft);
        }
        catch (HttpRequestException fehler)
        {
            if (fehler.InnerException is not AuthenticationException tlsFehler)
            {
                throw;
            }

            return Tlsversuch.Gescheitert(tlsFehler.Message);
        }
    }

    private static void FuegeInhaltHinzu(HttpRequestMessage nachricht, Apianfrage anfrage)
    {
        var bytes = InhaltsbytesVon(anfrage);
        if (bytes is null)
        {
            return;
        }

        HttpContent inhalt = anfrage.Gestueckelt ? new GestueckelterInhalt(bytes) : new ByteArrayContent(bytes);
        if (anfrage.Inhaltstyp is not null)
        {
            inhalt.Headers.TryAddWithoutValidation("Content-Type", anfrage.Inhaltstyp);
        }

        nachricht.Content = inhalt;
    }

    // Rohe Bytes gehen unverändert hinaus; ein Text würde ein einzelnes Ersatzzeichen beim Kodieren still durch U+FFFD ersetzen.
    private static byte[]? InhaltsbytesVon(Apianfrage anfrage)
    {
        if (anfrage.Inhaltsbytes is not null)
        {
            return anfrage.Inhaltsbytes;
        }

        if (anfrage.Inhalt is null)
        {
            return null;
        }

        return System.Text.Encoding.UTF8.GetBytes(anfrage.Inhalt);
    }

    private static void FuegeKopfzeilenHinzu(HttpRequestMessage nachricht, Apianfrage anfrage)
    {
        nachricht.Headers.Host = anfrage.Host;
        if (anfrage.Accept is not null)
        {
            nachricht.Headers.Accept.ParseAdd(anfrage.Accept);
        }

        if (anfrage.Cookie is not null)
        {
            nachricht.Headers.TryAddWithoutValidation("Cookie", anfrage.Cookie);
        }

        if (anfrage.Herkunft is not null)
        {
            nachricht.Headers.TryAddWithoutValidation("Origin", anfrage.Herkunft);
        }

        if (anfrage.AbrufStelle is not null)
        {
            nachricht.Headers.TryAddWithoutValidation("Sec-Fetch-Site", anfrage.AbrufStelle);
        }

        if (anfrage.Autorisierung is not null)
        {
            nachricht.Headers.TryAddWithoutValidation("Authorization", anfrage.Autorisierung);
        }

        if (anfrage.Zusatzkoepfe is not null)
        {
            foreach (var kopf in anfrage.Zusatzkoepfe)
            {
                // Kopfzeilen des Inhalts (Content-Encoding, …) gehören an den Inhalt; am Nachrichtenkopf würde sie der Client stumm verwerfen.
                var gehoertZumInhalt = nachricht.Content is not null && kopf.Key.StartsWith("Content-", StringComparison.OrdinalIgnoreCase);
                var ziel = gehoertZumInhalt ? nachricht.Content!.Headers : (System.Net.Http.Headers.HttpHeaders)nachricht.Headers;
                var angenommen = ziel.TryAddWithoutValidation(kopf.Key, kopf.Value);
                if (gehoertZumInhalt && !angenommen)
                {
                    throw new InvalidOperationException($"Kopfzeile {kopf.Key} wurde vom Client nicht angenommen und ginge nie hinaus.");
                }
            }
        }
    }

    private static string[] LiesGesetzteCookies(HttpResponseMessage antwort)
    {
        var hatCookies = antwort.Headers.TryGetValues("Set-Cookie", out var werte);
        if (!hatCookies || werte is null)
        {
            return [];
        }

        return werte.ToArray();
    }

    private static string[] LiesKopfzeilen(HttpResponseMessage antwort)
    {
        var alleKoepfe = antwort.Headers.Concat(antwort.Content.Headers);
        return alleKoepfe.Select(AlsZeile).Order(StringComparer.Ordinal).ToArray();
    }

    private static string AlsZeile(KeyValuePair<string, IEnumerable<string>> kopf)
    {
        var werte = string.Join(", ", kopf.Value);
        return $"{kopf.Key.ToLowerInvariant()}: {werte}";
    }

    private HttpClient ErzeugeClient(string? verbindungshost = null)
    {
        var handler = new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.Zero, UseCookies = false };
        var stammzertifikatPfad = _stammzertifikatPfad;
        if (stammzertifikatPfad is not null)
        {
            var stammzertifikat = X509Certificate2.CreateFromPem(File.ReadAllText(stammzertifikatPfad));
            handler.SslOptions.RemoteCertificateValidationCallback =
                (_, zertifikat, _, fehler) => PruefeGegenStammzertifikat(stammzertifikat, zertifikat, fehler, verbindungshost);
        }

        return new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(20) };
    }

    private bool PruefeGegenStammzertifikat(X509Certificate2 stammzertifikat, X509Certificate? zertifikat,
        SslPolicyErrors fehler, string? verbindungshost = null)
    {
        if (zertifikat is null)
        {
            return false;
        }

        using var serverzertifikat = new X509Certificate2(zertifikat);
        LetzterSchluesselPin = BildeSchluesselPin(serverzertifikat);

        var nameStehtNichtImZertifikat = fehler.HasFlag(SslPolicyErrors.RemoteCertificateNameMismatch);
        if (verbindungshost is not null)
        {
            nameStehtNichtImZertifikat = !serverzertifikat.MatchesHostname(verbindungshost);
        }
        if (nameStehtNichtImZertifikat)
        {
            return false;
        }

        using var kette = new X509Chain();
        kette.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        kette.ChainPolicy.CustomTrustStore.Add(stammzertifikat);
        kette.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        return kette.Build(serverzertifikat);
    }

    private static string BildeSchluesselPin(X509Certificate2 serverzertifikat)
    {
        var schluesselinfo = serverzertifikat.PublicKey.ExportSubjectPublicKeyInfo();
        return Convert.ToBase64String(SHA256.HashData(schluesselinfo));
    }

    private sealed record Instanzantwort(string? Adresse, string? Version, string? Einrichtung, string? Datenbank, string? Ablage);
}

internal sealed record Apianfrage(HttpMethod Methode, string Pfad, string? Inhalt = null, string? Inhaltstyp = null,
    string? Cookie = null, string? Herkunft = null, string? AbrufStelle = null, bool Gestueckelt = false,
    string? Autorisierung = null, int? AbbruchNachMillisekunden = null, string? Host = null, string? Accept = null,
    bool KoerperbytesLesen = false, IReadOnlyList<KeyValuePair<string, string>>? Zusatzkoepfe = null, byte[]? Inhaltsbytes = null, bool Http2 = false);

internal sealed record Stromrahmen(string? Art, string Daten);

internal sealed record Apiantwort(int Status, string Inhalt, string[] GesetzteCookies, string[] Kopfzeilen,
    ReadOnlyMemory<byte> Koerperbytes = default);

// Ein Körper, der mit eigener Rate geschrieben wird; die angekündigte Länge ist die des ganzen Rumpfs.
internal sealed class TroepfelInhalt(byte[] bytes, int bytesJeTakt, int taktInMillisekunden) : HttpContent
{
    protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? kontext)
    {
        for (var position = 0; position < bytes.Length; position += bytesJeTakt)
        {
            await stream.WriteAsync(bytes.AsMemory(position, Math.Min(bytesJeTakt, bytes.Length - position)));
            await stream.FlushAsync();
            await Task.Delay(taktInMillisekunden);
        }
    }

    protected override bool TryComputeLength(out long length)
    {
        length = bytes.Length;
        return true;
    }
}

internal sealed class GestueckelterInhalt(byte[] bytes) : HttpContent
{
    protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? kontext)
    {
        await stream.WriteAsync(bytes);
    }

    protected override bool TryComputeLength(out long length)
    {
        length = 0;
        return false;
    }
}

internal sealed record Rohantwort(int Status, string[] Kopfzeilen, byte[] Koerper)
{
    private static readonly ImmutableArray<string> UnvergleichbareKoepfe = ["date:", "connection:", "transfer-encoding:", "content-length:"];

    public IEnumerable<string> VergleichbareKopfzeilen =>
        Kopfzeilen.Where(zeile => !UnvergleichbareKoepfe.Any(kopf => zeile.StartsWith(kopf, StringComparison.Ordinal)));

    public bool SetztCookie => Kopfzeilen.Any(zeile => zeile.StartsWith("set-cookie:", StringComparison.Ordinal));

    public static Rohantwort Lies(byte[] bytes)
    {
        var trenner = "\r\n\r\n"u8;
        var kopfende = bytes.AsSpan().IndexOf(trenner);
        var kopf = Encoding.ASCII.GetString(bytes, 0, kopfende).Split("\r\n");
        var status = int.Parse(kopf[0].Split(' ')[1], System.Globalization.CultureInfo.InvariantCulture);
        var zeilen = kopf.Skip(1).Select(zeile => zeile.ToLowerInvariant()).Order(StringComparer.Ordinal).ToArray();
        var koerper = bytes.AsSpan(kopfende + trenner.Length).ToArray();
        var istGestueckelt = zeilen.Contains("transfer-encoding: chunked");
        return new Rohantwort(status, zeilen, istGestueckelt ? Entstueckele(koerper) : koerper);
    }

    private static byte[] Entstueckele(byte[] roh)
    {
        var ergebnis = new List<byte>();
        var position = 0;
        while (position < roh.Length)
        {
            var zeilenende = roh.AsSpan(position).IndexOf("\r\n"u8) + position;
            var laenge = Convert.ToInt32(Encoding.ASCII.GetString(roh, position, zeilenende - position), 16);
            if (laenge == 0)
            {
                break;
            }
            ergebnis.AddRange(roh.AsSpan(zeilenende + 2, laenge).ToArray());
            position = zeilenende + 2 + laenge + 2;
        }
        return ergebnis.ToArray();
    }
}
