using KanbanE.BL.Ablage;
using KanbanE.BL.IntegrationTests.Benutzer;

namespace KanbanE.BL.IntegrationTests.Ablage;

public sealed class AblagepruefungTests
{
    [TestCase("aufloesen")]
    [TestCase("attribute")]
    [TestCase("probe")]
    public async Task FristBegrenztDieAntwortAberNichtDieBelegungDesArbeitsplatzes(string stufe)
    {
        var uhr = new MeldendeUhr();
        using var freigabe = new ManualResetEventSlim();
        var betreten = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var verlassen = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var betretungen = 0;
        var pruefung = new Ablagepruefung(KeineSonderorte(), new GestelltesSystem(aktuell =>
        {
            if (aktuell != stufe)
            {
                return;
            }
            Interlocked.Increment(ref betretungen);
            betreten.TrySetResult();
            freigabe.Wait(TimeSpan.FromSeconds(15));
            verlassen.TrySetResult();
        }), uhr);
        var pfad = Beispielpfad();
        var antwort = pruefung.PruefeAsync(pfad, default);
        try
        {
            await Task.WhenAll(betreten.Task, uhr.ZeitgeberIstGestellt).WaitAsync(TimeSpan.FromSeconds(5));
            uhr.SpringeUmSekunden(9);
            Assert.That(antwort.IsCompleted, Is.False);
            uhr.SpringeUmSekunden(1);
            Assert.That((await antwort.WaitAsync(TimeSpan.FromSeconds(3))).Ausgang, Is.EqualTo(Ablageausgang.NichtSchreibbar));
            Assert.That((await pruefung.PruefeAsync(pfad, default)).Ausgang, Is.EqualTo(Ablageausgang.NichtSchreibbar));
            Assert.That(betretungen, Is.EqualTo(1));
        }
        finally
        {
            freigabe.Set();
            await verlassen.Task.WaitAsync(TimeSpan.FromSeconds(5));
        }
    }

    [TestCase("aufloesen")]
    [TestCase("attribute")]
    [TestCase("probe")]
    public async Task BetriebssystemfehlerWerdenZuFestemAusgang(string stufe)
    {
        foreach (var fehler in new Exception[] { new IOException("Marke"), new UnauthorizedAccessException("Marke"), new PathTooLongException("Marke") })
        {
            var pruefung = new Ablagepruefung(KeineSonderorte(), new GestelltesSystem(aktuell =>
            {
                if (aktuell == stufe)
                {
                    throw fehler;
                }
            }), TimeProvider.System);

            var ergebnis = await pruefung.PruefeAsync(Beispielpfad(), default);

            Assert.That(ergebnis, Is.EqualTo(new Ablagefestlegung(Ablageausgang.NichtSchreibbar)));
        }
    }

    private static GeschuetzteOrte KeineSonderorte() => new(OperatingSystem.IsWindows(), [], [], []);

    private static string Beispielpfad() => Path.Combine(Path.GetTempPath(), "probe");

    private sealed class MeldendeUhr : TimeProvider
    {
        private readonly GestellteUhr _uhr = new(DateTimeOffset.UnixEpoch);
        private readonly TaskCompletionSource _gestellt = new(TaskCreationOptions.RunContinuationsAsynchronously);
        internal Task ZeitgeberIstGestellt => _gestellt.Task;
        internal void SpringeUmSekunden(int sekunden) => _uhr.Jetzt = _uhr.Jetzt.AddSeconds(sekunden);
        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = _uhr.CreateTimer(callback, state, dueTime, period);
            _gestellt.TrySetResult();
            return timer;
        }
    }

    private sealed class GestelltesSystem(Action<string> betrete) : IAblagedateisystem
    {
        public string LoeseVerweiseAuf(string pfad)
        {
            betrete("aufloesen");
            return pfad;
        }
        public Ablageort Art(string pfad)
        {
            betrete("attribute");
            return Ablageort.Ordner;
        }
        public bool Schreibprobe(string ordner, CancellationToken frist)
        {
            betrete("probe");
            return true;
        }
    }
}
