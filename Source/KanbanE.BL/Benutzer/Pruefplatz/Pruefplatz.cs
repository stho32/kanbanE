namespace KanbanE.BL.Benutzer.Pruefplatz;

public sealed class Pruefplatz
{
    public static readonly TimeSpan Belegfrist = TimeSpan.FromSeconds(1);

    private readonly SemaphoreSlim _plaetze;
    private readonly TimeProvider _uhr;

    public Pruefplatz(int kernzahl, TimeProvider uhr)
    {
        var anzahl = AnzahlPlaetze(kernzahl);
        _plaetze = new SemaphoreSlim(anzahl, anzahl);
        _uhr = uhr;
    }

    public static int AnzahlPlaetze(int kernzahl)
    {
        return Math.Max(1, kernzahl / 2);
    }

    public async Task<IDisposable?> BelegeAsync(CancellationToken ct)
    {
        var istSofortFrei = _plaetze.Wait(0);
        if (istSofortFrei)
        {
            return new BelegterPlatz(_plaetze);
        }

        return await WarteAufEinenPlatzAsync(ct);
    }

    private async Task<IDisposable?> WarteAufEinenPlatzAsync(CancellationToken ct)
    {
        using var belegfrist = new CancellationTokenSource(Belegfrist, _uhr);
        using var ende = CancellationTokenSource.CreateLinkedTokenSource(ct, belegfrist.Token);
        try
        {
            await _plaetze.WaitAsync(ende.Token);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return null;
        }

        return new BelegterPlatz(_plaetze);
    }

    private sealed class BelegterPlatz : IDisposable
    {
        private readonly SemaphoreSlim _plaetze;
        private int _freigegeben;

        public BelegterPlatz(SemaphoreSlim plaetze)
        {
            _plaetze = plaetze;
        }

        public void Dispose()
        {
            var warSchonFrei = Interlocked.Exchange(ref _freigegeben, 1) == 1;
            if (!warSchonFrei)
            {
                _plaetze.Release();
            }
        }
    }
}
