using System.Net;

namespace KanbanE.AcceptanceTests.Treiber;

// Ein Teil des Stroms: ein Herzschlagkommentar (Art „herzschlag“) oder ein Ereignisrahmen (Art = Name des Ereignisses, Daten = data-Zeile).
internal sealed record Stromteil(string Art, string Daten, string? Id = null);

// Das Öffnen eines Ereignisstroms mit frei wählbarem Ausweis (Cookie oder Kopf `Authorization`): bei 200 ein Leser, der jeden Rahmen einzeln
// und mit Zeitmarke liefert, sonst Status, Kopfzeilen und Körper der Abweisung. „Ende“ heißt: der Server hat die Verbindung ohne weiteres Byte beendet.
internal sealed class Stromoeffnung : IDisposable
{
    private readonly CancellationTokenSource _frist;
    private readonly HttpClient? _client;
    private readonly HttpResponseMessage? _antwort;
    private readonly StreamReader? _leser;

    private Stromoeffnung(int status, string[] kopfzeilen, string inhalt, CancellationTokenSource frist, HttpClient? client,
        HttpResponseMessage? antwort, StreamReader? leser)
    {
        Status = status;
        Kopfzeilen = kopfzeilen;
        Inhalt = inhalt;
        _frist = frist;
        _client = client;
        _antwort = antwort;
        _leser = leser;
    }

    public int Status { get; }

    public string[] Kopfzeilen { get; }

    public string Inhalt { get; }

    public bool IstOffen => _leser is not null;

    public static async Task<Stromoeffnung> OeffneAsync(HttpClient client, string adresse, string pfad, string? cookie, string? autorisierung,
        int fristInSekunden, Func<HttpResponseMessage, string[]> liesKopfzeilen, string? wer = null)
    {
        var frist = new CancellationTokenSource(TimeSpan.FromSeconds(fristInSekunden));
        using var anfrage = new HttpRequestMessage(HttpMethod.Get, adresse + pfad)
        {
            Version = HttpVersion.Version20,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact
        };
        anfrage.Headers.TryAddWithoutValidation("Accept", "text/event-stream");
        if (cookie is not null)
        {
            anfrage.Headers.TryAddWithoutValidation("Cookie", cookie);
        }

        if (autorisierung is not null)
        {
            anfrage.Headers.TryAddWithoutValidation("Authorization", autorisierung);
        }

        if (wer is not null)
        {
            anfrage.Headers.TryAddWithoutValidation("X-KanbanE-Wer", wer);
        }

        var antwort = await client.SendAsync(anfrage, HttpCompletionOption.ResponseHeadersRead, frist.Token);
        var kopfzeilen = liesKopfzeilen(antwort);
        var status = (int)antwort.StatusCode;
        if (status != 200)
        {
            var inhalt = await antwort.Content.ReadAsStringAsync(frist.Token);
            return new Stromoeffnung(status, kopfzeilen, inhalt, frist, client, antwort, null);
        }

        var leser = new StreamReader(await antwort.Content.ReadAsStreamAsync(frist.Token));
        var vorspann = await leser.ReadLineAsync(frist.Token);
        Assert.That(vorspann, Is.EqualTo("retry: 2000"));
        Assert.That(await leser.ReadLineAsync(frist.Token), Is.EqualTo(""));
        return new Stromoeffnung(status, kopfzeilen, "", frist, client, antwort, leser);
    }

    // Liefert den nächsten Teil; null, wenn der Strom ohne weiteres Byte endet. Eine halbe Zeile am Ende wäre ein Fehler.
    public async Task<Stromteil?> LiesNaechstenAsync()
    {
        Assert.That(IstOffen, Is.True, $"der Strom ist nicht offen: {Status} {Inhalt}");
        string? art = null;
        string? daten = null;
        string? id = null;
        var istHerzschlag = false;
        while (await _leser!.ReadLineAsync(_frist.Token) is { } zeile)
        {
            var istRahmenende = zeile.Length == 0;
            if (istRahmenende)
            {
                if (istHerzschlag)
                {
                    return new Stromteil("herzschlag", "");
                }

                Assert.That(daten, Is.Not.Null, "ein Rahmen ohne data-Zeile");
                return new Stromteil(art ?? "message", daten!, id);
            }

            if (zeile.StartsWith(": herzschlag", StringComparison.Ordinal))
            {
                istHerzschlag = true;
            }
            else if (zeile.StartsWith("event: ", StringComparison.Ordinal))
            {
                art = zeile["event: ".Length..];
            }
            else if (zeile.StartsWith("id: ", StringComparison.Ordinal))
            {
                id = zeile["id: ".Length..];
            }
            else if (zeile.StartsWith("data: ", StringComparison.Ordinal))
            {
                daten = zeile["data: ".Length..];
            }
            else
            {
                Assert.Fail($"unerwartete Zeile im Strom: {zeile}");
            }
        }

        Assert.That(art is null && daten is null && id is null && !istHerzschlag, Is.True, "der Strom endet mitten in einem Rahmen");
        return null;
    }

    public void Dispose()
    {
        _leser?.Dispose();
        _antwort?.Dispose();
        _client?.Dispose();
        _frist.Dispose();
    }
}
