using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Steuert die Leseantworten `GET /api/aufgaben/{guid}` des Aufgabenfensters: hält sie an (die Antwort steht mit dem Stand des Abrufs fest und wird später
// zugestellt, also als ältere Lesung) oder antwortet mit einem Fehlerstatus (R00051 K6, Nacharbeit zu B1/B2).
internal sealed class Lesehalter
{
    private readonly object _sperre = new();
    private readonly List<TaskCompletionSource<int>> _wartend = [];
    private bool _haelt = true;
    private int? _fehlerstatus;
    private int _lesungen;

    private IPage _seite = null!;

    private Lesehalter()
    {
    }

    public static async Task<Lesehalter> StarteAsync(IPage seite, bool haelt = true, int? fehlerstatus = null, Guid? aufgabe = null)
    {
        var halter = new Lesehalter { _seite = seite, _haelt = haelt, _fehlerstatus = fehlerstatus };
        var kennung = "[0-9a-f-]{36}";
        if (aufgabe is Guid gewaehlte)
        {
            kennung = gewaehlte.ToString();
        }

        await seite.RouteAsync(new Regex($"/api/aufgaben/{kennung}$"), halter.BehandleAsync);
        return halter;
    }

    // Alle Lesungen, die der Halter gesehen hat (auch die schon zugestellten), ohne die Lesungen des Treibers selbst.
    public int Lesungen => Volatile.Read(ref _lesungen);

    public int Wartend
    {
        get
        {
            lock (_sperre)
            {
                return _wartend.Count;
            }
        }
    }

    public async Task WarteAufAsync(int anzahl)
    {
        var frist = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < frist)
        {
            if (Wartend >= anzahl)
            {
                return;
            }

            await Task.Delay(50);
        }

        Assert.Fail($"Es warteten nicht {anzahl} Leseantworten innerhalb von 30 Sekunden (es waren {Wartend}).");
    }

    // Wartet höchstens `frist` darauf, dass `anzahl` Antworten warten; sagt, ob es so kam (die Prüfung, ob es kommen soll, bleibt beim Aufrufer).
    public async Task<bool> WartetBisAsync(int anzahl, TimeSpan frist)
    {
        var ende = DateTime.UtcNow + frist;
        while (DateTime.UtcNow < ende)
        {
            if (Wartend >= anzahl)
            {
                return true;
            }

            await Task.Delay(50);
        }

        return false;
    }

    // Stellt die älteste wartende Antwort zu, mit dem gelesenen Stand (200) oder mit einem Fehlerstatus.
    public void Gib(int status = 200)
    {
        lock (_sperre)
        {
            _wartend[0].SetResult(status);
            _wartend.RemoveAt(0);
        }
    }

    // Stellt die jüngste wartende Antwort zu (eine spätere Lesung überholt die ältere).
    public void GibDieJuengste(int status = 200)
    {
        lock (_sperre)
        {
            _wartend[^1].SetResult(status);
            _wartend.RemoveAt(_wartend.Count - 1);
        }
    }

    public void LasseAbJetztDurch()
    {
        lock (_sperre)
        {
            _haelt = false;
            _fehlerstatus = null;
            _wartend.ForEach(wartend => wartend.SetResult(200));
            _wartend.Clear();
        }
    }

    public void AntworteAbJetztMit(int? status)
    {
        lock (_sperre)
        {
            _fehlerstatus = status;
        }
    }

    private async Task BehandleAsync(IRoute route)
    {
        // Der Treiber liest selbst (Kennzeichen X-Probe) und lässt diese Anfrage durch.
        if (route.Request.Method != "GET" || route.Request.Headers.ContainsKey("x-probe"))
        {
            await route.FallbackAsync();
            return;
        }

        Interlocked.Increment(ref _lesungen);
        int? fehlerstatus;
        bool haelt;
        lock (_sperre)
        {
            fehlerstatus = _fehlerstatus;
            haelt = _haelt;
        }

        if (fehlerstatus is int status)
        {
            await route.FulfillAsync(new() { Status = status, ContentType = "application/json", Body = "{}" });
            return;
        }

        if (!haelt)
        {
            await route.FallbackAsync();
            return;
        }

        // Der Stand steht jetzt fest (aus der Seite gelesen, mit ihrer Sitzung und ihrem Zertifikatsvertrauen); zugestellt wird er später.
        var koerper = await _seite.EvaluateAsync<string>("""
            async adresse => {
              const antwort = await fetch(adresse, { headers: { Accept: "application/json", "X-Probe": "1" } });
              return await antwort.text();
            }
            """, route.Request.Url);
        var warte = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_sperre)
        {
            _wartend.Add(warte);
        }

        var zustellstatus = await warte.Task;
        if (zustellstatus != 200)
        {
            koerper = "{}";
        }

        await route.FulfillAsync(new() { Status = zustellstatus, ContentType = "application/json", Body = koerper });
    }
}
