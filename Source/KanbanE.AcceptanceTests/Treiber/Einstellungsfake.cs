using System.Threading.Channels;
using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

// Der verzögert antwortende Fake der Seite „Einrichten · Spalten“ (R00149 F0121, B1535): fängt jedes PATCH …/einstellungen ab, hält die Antwort, bis der Test sie freigibt, und
// merkt sich die Körper. So steht die Seite nachweisbar zwischen Aktion und Antwort („sendet“), und der Test bestimmt Status und Inhalt der Antwort.
internal sealed class Einstellungsfake
{
    private readonly Channel<TaskCompletionSource<(int Status, string Inhalt)>> _wartend = Channel.CreateUnbounded<TaskCompletionSource<(int Status, string Inhalt)>>();
    private readonly List<string> _koerper = [];
    private readonly object _sperre = new();

    public IReadOnlyList<string> Koerper
    {
        get
        {
            lock (_sperre)
            {
                return [.. _koerper];
            }
        }
    }

    public async Task InstalliereAsync(IPage seite) =>
        await seite.RouteAsync("**/api/boards/*/spalten/*/einstellungen", async route =>
        {
            var antwort = new TaskCompletionSource<(int Status, string Inhalt)>(TaskCreationOptions.RunContinuationsAsynchronously);
            lock (_sperre)
            {
                _koerper.Add(route.Request.PostData ?? "");
            }

            await _wartend.Writer.WriteAsync(antwort);
            var (status, inhalt) = await antwort.Task;
            await route.FulfillAsync(new() { Status = status, ContentType = "application/json", Body = inhalt });
        });

    // Wartet, bis die nächste Anfrage angekommen ist, und beantwortet sie. Ohne Anfrage scheitert der Test nach zehn Sekunden mit einer Meldung.
    public async Task BeantworteAsync(int status, string inhalt)
    {
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            var antwort = await _wartend.Reader.ReadAsync(frist.Token);
            antwort.SetResult((status, inhalt));
        }
        catch (OperationCanceledException)
        {
            throw new AssertionException("Die Seite sandte keine Anfrage an …/einstellungen.");
        }
    }

    // Wartet, bis die nächste Anfrage angekommen ist, ohne sie zu beantworten (die Seite steht dann „sendet“).
    public async Task WarteAufAnfrageAsync(int anzahl)
    {
        using var frist = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (Koerper.Count < anzahl)
        {
            if (frist.IsCancellationRequested)
            {
                throw new AssertionException($"Erwartet waren {anzahl} Anfragen, angekommen sind {Koerper.Count}.");
            }

            await Task.Delay(25, CancellationToken.None);
        }
    }
}
