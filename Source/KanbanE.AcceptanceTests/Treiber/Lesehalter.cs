using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Steuert die Leseantworten `GET /api/aufgaben/{guid}` des Aufgabenfensters: hält sie an (die Antwort steht mit dem Stand des Abrufs fest und wird später
// zugestellt, also als ältere Lesung) oder antwortet mit einem Fehlerstatus (R00051 K6, Nacharbeit zu B1/B2).
internal sealed class Lesehalter
{
    private readonly object _sperre = new();
    private readonly List<TaskCompletionSource> _wartend = [];
    private bool _haelt = true;
    private int? _fehlerstatus;

    private IPage _seite = null!;

    private Lesehalter()
    {
    }

    public static async Task<Lesehalter> StarteAsync(IPage seite, bool haelt = true, int? fehlerstatus = null)
    {
        var halter = new Lesehalter { _seite = seite, _haelt = haelt, _fehlerstatus = fehlerstatus };
        await seite.RouteAsync(new Regex("/api/aufgaben/[0-9a-f-]{36}$"), halter.BehandleAsync);
        return halter;
    }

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

    // Stellt die älteste wartende Antwort zu.
    public void Gib()
    {
        lock (_sperre)
        {
            _wartend[0].SetResult();
            _wartend.RemoveAt(0);
        }
    }

    public void LasseAbJetztDurch()
    {
        lock (_sperre)
        {
            _haelt = false;
            _fehlerstatus = null;
            _wartend.ForEach(wartend => wartend.SetResult());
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
        var warte = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_sperre)
        {
            _wartend.Add(warte);
        }

        await warte.Task;
        await route.FulfillAsync(new() { Status = 200, ContentType = "application/json", Body = koerper });
    }
}
