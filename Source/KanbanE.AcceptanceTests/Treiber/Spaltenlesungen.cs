using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Hält die Leseantworten einer Spalte an, so wie der Server sie im Augenblick der Anfrage gab, und gibt sie in beliebiger Reihenfolge
// frei: so kommt eine ältere Antwort nach einer jüngeren an, ohne dass ihr Inhalt dem jüngeren Stand gleicht.
internal sealed class Spaltenlesungen(IPage seite, Regex adresse)
{
    private const string Probekopf = "x-spaltenprobe";

    private readonly object _sperre = new();
    private bool _allesFrei;
    private readonly List<(TaskCompletionSource Angekommen, TaskCompletionSource Freigabe)> _lesungen = [];

    public async Task BehandleAsync(IRoute route)
    {
        if (route.Request.Headers.ContainsKey(Probekopf))
        {
            await route.ContinueAsync();
            return;
        }

        TaskCompletionSource angekommen = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource freigabe = new(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_sperre)
        {
            _lesungen.Add((angekommen, freigabe));
            if (_allesFrei)
            {
                freigabe.TrySetResult();
            }
        }

        // Die Seite fragt selbst (mit Sitzung und dem Schlüssel-Pin des Browsers) und hält, was der Server jetzt antwortet.
        var antwort = await seite.EvaluateAsync<JsonElement>(
            "async url => { const r = await fetch(url, { headers: { Accept: 'application/json', '" + Probekopf + "': '1' } }); return { status: r.status, body: await r.text() }; }",
            route.Request.Url);
        angekommen.TrySetResult();
        await freigabe.Task;
        await route.FulfillAsync(new() { Status = antwort.GetProperty("status").GetInt32(), ContentType = "application/json",
            Body = antwort.GetProperty("body").GetString() });
    }

    public async Task WarteAufAsync(int anzahl)
    {
        var frist = DateTime.UtcNow.AddSeconds(10);
        while (Anzahl() < anzahl)
        {
            Assert.That(DateTime.UtcNow, Is.LessThan(frist), $"{anzahl} Leseanfragen der Spalte sind nicht angekommen");
            await Task.Delay(50);
        }

        await Lesung(anzahl - 1).Angekommen.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }

    // Gibt die n-te Antwort (ab 0) frei und kehrt zurück, nachdem die Seite sie verarbeitet hat.
    public async Task GibFreiAsync(int nummer)
    {
        var verarbeitet = seite.WaitForResponseAsync(adresse);
        Lesung(nummer).Freigabe.TrySetResult();
        await verarbeitet;
        await seite.EvaluateAsync("async () => { await fetch('/api/instanz'); }");
    }

    // Gibt auch alle Lesungen frei, die erst danach ankommen (etwa die Meldung der eigenen Aktion).
    public void GibAllesFrei()
    {
        lock (_sperre)
        {
            _allesFrei = true;
            _lesungen.ForEach(lesung => lesung.Freigabe.TrySetResult());
        }
    }

    private int Anzahl()
    {
        lock (_sperre)
        {
            return _lesungen.Count;
        }
    }

    private (TaskCompletionSource Angekommen, TaskCompletionSource Freigabe) Lesung(int nummer)
    {
        lock (_sperre)
        {
            return _lesungen[nummer];
        }
    }
}
