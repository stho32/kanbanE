namespace KanbanE.BL.Aufgaben.Abhaengigkeiten;

// Der eine Schreibplatz der Abhängigkeiten (ADR-0120 N2, Muster Pruefplatz, ADR-0019): höchstens ein Schreiber hält ihn, höchstens `hoechsteWartende` warten in der Warteschlange der Anwendung,
// jeder weitere wird sofort abgewiesen. Wer wartet, hält keine Datenbankverbindung; die Datenbank sieht höchstens einen Schreiber am Schloss. Wer in der Wartefrist keinen Platz bekommt, wird ebenfalls
// abgewiesen (Beschaeftigt, Antwort 503 mit Retry-After).
internal sealed class Schreibplatz(TimeProvider uhr, int hoechsteWartende = Schreibplatz.HoechsteWartende, TimeSpan? wartefrist = null)
{
    public const int HoechsteWartende = 32;
    public static readonly TimeSpan Standardfrist = TimeSpan.FromSeconds(5);

    private readonly SemaphoreSlim _platz = new(1, 1);
    private readonly TimeSpan _wartefrist = wartefrist ?? Standardfrist;
    private int _wartende;
    private long _betretene;

    // Nur für Tests: wie oft der Platz angefordert wurde — eine Abweisung vor dem Platz (400, 403, 404) fordert ihn nie an (Angriffsmatrix I0109 Z66).
    internal long Betretene => Interlocked.Read(ref _betretene);

    public async Task<IDisposable?> BetretenAsync(CancellationToken ct)
    {
        Interlocked.Increment(ref _betretene);
        if (_platz.Wait(0))
        {
            return new Belegt(_platz);
        }

        if (Interlocked.Increment(ref _wartende) > hoechsteWartende)
        {
            Interlocked.Decrement(ref _wartende);
            return null;
        }

        try
        {
            using var frist = new CancellationTokenSource(_wartefrist, uhr);
            using var ende = CancellationTokenSource.CreateLinkedTokenSource(ct, frist.Token);
            try
            {
                await _platz.WaitAsync(ende.Token);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                return null;
            }

            return new Belegt(_platz);
        }
        finally
        {
            Interlocked.Decrement(ref _wartende);
        }
    }

    private sealed class Belegt(SemaphoreSlim platz) : IDisposable
    {
        private int _freigegeben;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _freigegeben, 1) == 0)
            {
                platz.Release();
            }
        }
    }
}
