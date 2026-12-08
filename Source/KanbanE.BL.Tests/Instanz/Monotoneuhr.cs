namespace KanbanE.BL.Tests.Instanz;

// Gestellte Uhr mit zwei Zeiten: die Wanduhr darf springen (NTP, Zeitumstellung), die monotone Zeit nur vorwärts laufen.
internal sealed class Monotoneuhr : TimeProvider
{
    private readonly List<Zeitgeber> _zeitgeber = [];
    private readonly Lock _sperre = new();
    private DateTimeOffset _wanduhr;
    private long _ticks;

    public Monotoneuhr(DateTimeOffset wanduhr)
    {
        _wanduhr = wanduhr;
    }

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public int AnzahlOffenerZeitgeber
    {
        get
        {
            lock (_sperre)
            {
                return _zeitgeber.Count;
            }
        }
    }

    public override DateTimeOffset GetUtcNow()
    {
        lock (_sperre)
        {
            return _wanduhr;
        }
    }

    public override long GetTimestamp()
    {
        lock (_sperre)
        {
            return _ticks;
        }
    }

    public void Vor(TimeSpan dauer)
    {
        lock (_sperre)
        {
            _wanduhr += dauer;
            _ticks += dauer.Ticks;
        }

        FeuereFaelligeZeitgeber();
    }

    // Nur die Wanduhr springt; die monotone Zeit und damit jeder Zeitgeber bleibt unberuehrt.
    public void WanduhrSpringt(TimeSpan sprung)
    {
        lock (_sperre)
        {
            _wanduhr += sprung;
        }
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var zeitgeber = new Zeitgeber(this, callback, state, dueTime);
        lock (_sperre)
        {
            _zeitgeber.Add(zeitgeber);
        }

        return zeitgeber;
    }

    private void Entferne(Zeitgeber zeitgeber)
    {
        lock (_sperre)
        {
            _zeitgeber.Remove(zeitgeber);
        }
    }

    private void FeuereFaelligeZeitgeber()
    {
        Zeitgeber[] offene;
        long jetzt;
        lock (_sperre)
        {
            offene = _zeitgeber.ToArray();
            jetzt = _ticks;
        }

        foreach (var zeitgeber in offene)
        {
            zeitgeber.FeuereWennFaellig(jetzt);
        }
    }

    private sealed class Zeitgeber : ITimer
    {
        private readonly Monotoneuhr _uhr;
        private readonly TimerCallback _aufruf;
        private readonly object? _zustand;
        private long? _faelligBeiTicks;

        public Zeitgeber(Monotoneuhr uhr, TimerCallback aufruf, object? zustand, TimeSpan frist)
        {
            _uhr = uhr;
            _aufruf = aufruf;
            _zustand = zustand;
            _faelligBeiTicks = FaelligBei(uhr.GetTimestamp(), frist);
        }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            _faelligBeiTicks = FaelligBei(_uhr.GetTimestamp(), dueTime);
            return true;
        }

        public void Dispose()
        {
            _faelligBeiTicks = null;
            _uhr.Entferne(this);
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }

        public void FeuereWennFaellig(long jetztTicks)
        {
            var istFaellig = _faelligBeiTicks is not null && jetztTicks >= _faelligBeiTicks;
            if (!istFaellig)
            {
                return;
            }

            _faelligBeiTicks = null;
            _uhr.Entferne(this);
            _aufruf(_zustand);
        }

        private static long? FaelligBei(long jetztTicks, TimeSpan frist)
        {
            if (frist == Timeout.InfiniteTimeSpan)
            {
                return null;
            }

            return jetztTicks + frist.Ticks;
        }
    }
}
