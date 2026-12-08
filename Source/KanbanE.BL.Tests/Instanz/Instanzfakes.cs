using KanbanE.BL.Ablage;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Instanz;
using Serilog.Core;
using Serilog.Events;

namespace KanbanE.BL.Tests.Instanz;

internal sealed class DatenbankpruefungFake : IDatenbankpruefung
{
    private int _aufrufe;

    public int Aufrufe => Volatile.Read(ref _aufrufe);

    public CancellationToken LetztesToken { get; private set; }

    public Func<CancellationToken, Task> Verhalten { get; set; } = _ => Task.CompletedTask;

    public Task PruefeAsync(CancellationToken ct)
    {
        Interlocked.Increment(ref _aufrufe);
        LetztesToken = ct;
        return Verhalten(ct);
    }
}

internal sealed class EinrichtungsstandFake : IEinrichtungsstand
{
    private int _lesungen;

    public bool IstAbschlussGemerkt { get; set; }

    public Einrichtungsschritt Schritt { get; set; } = Einrichtungsschritt.Abgeschlossen;

    public Exception? Wirft { get; set; }

    public int Lesungen => Volatile.Read(ref _lesungen);

    public Task<Einrichtungsschritt> LiesAsync(CancellationToken ct)
    {
        Interlocked.Increment(ref _lesungen);
        if (Wirft is not null)
        {
            throw Wirft;
        }

        return Task.FromResult(Schritt);
    }
}

internal sealed class AblagegesundheitFake : IAblagegesundheit
{
    private int _aufrufe;

    public int Aufrufe => Volatile.Read(ref _aufrufe);

    public Func<CancellationToken, Task<Ablagegesundheit>> Verhalten { get; set; } = _ => Task.FromResult(Ablagegesundheit.Ok);

    public Task<Ablagegesundheit> GesundheitAsync(CancellationToken ct)
    {
        Interlocked.Increment(ref _aufrufe);
        return Verhalten(ct);
    }
}

internal sealed class Protokollsammler : ILogEventSink
{
    private readonly List<LogEvent> _zeilen = [];

    public IReadOnlyList<LogEvent> Zeilen
    {
        get
        {
            lock (_zeilen)
            {
                return _zeilen.ToList();
            }
        }
    }

    public void Emit(LogEvent logEvent)
    {
        lock (_zeilen)
        {
            _zeilen.Add(logEvent);
        }
    }

    public IEnumerable<string> Vorlagen() => Zeilen.Select(zeile => $"{zeile.Level}|{zeile.MessageTemplate.Text}");
}
