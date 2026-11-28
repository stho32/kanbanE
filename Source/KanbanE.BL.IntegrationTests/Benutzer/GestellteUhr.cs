namespace KanbanE.BL.IntegrationTests.Benutzer;

internal sealed class GestellteUhr : TimeProvider
{
    private readonly List<GestellterZeitgeber> _zeitgeber = [];
    private readonly Lock _sperre = new();
    private DateTimeOffset _jetzt;

    public GestellteUhr(DateTimeOffset jetzt)
    {
        _jetzt = jetzt;
    }

    public DateTimeOffset Jetzt
    {
        get
        {
            lock (_sperre)
            {
                return _jetzt;
            }
        }
        set
        {
            lock (_sperre)
            {
                _jetzt = value;
            }

            FeuereFaelligeZeitgeber();
        }
    }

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
        return Jetzt;
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var zeitgeber = new GestellterZeitgeber(this, callback, state, dueTime);
        lock (_sperre)
        {
            _zeitgeber.Add(zeitgeber);
        }

        return zeitgeber;
    }

    internal void Entferne(GestellterZeitgeber zeitgeber)
    {
        lock (_sperre)
        {
            _zeitgeber.Remove(zeitgeber);
        }
    }

    private void FeuereFaelligeZeitgeber()
    {
        GestellterZeitgeber[] offene;
        lock (_sperre)
        {
            offene = _zeitgeber.ToArray();
        }

        foreach (var zeitgeber in offene)
        {
            zeitgeber.FeuereWennFaellig(Jetzt);
        }
    }

    internal sealed class GestellterZeitgeber : ITimer
    {
        private readonly GestellteUhr _uhr;
        private readonly TimerCallback _aufruf;
        private readonly object? _zustand;
        private DateTimeOffset? _faelligAm;

        public GestellterZeitgeber(GestellteUhr uhr, TimerCallback aufruf, object? zustand, TimeSpan frist)
        {
            _uhr = uhr;
            _aufruf = aufruf;
            _zustand = zustand;
            _faelligAm = FaelligAm(uhr.Jetzt, frist);
        }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            _faelligAm = FaelligAm(_uhr.Jetzt, dueTime);
            return true;
        }

        public void Dispose()
        {
            _faelligAm = null;
            _uhr.Entferne(this);
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }

        public void FeuereWennFaellig(DateTimeOffset jetzt)
        {
            var istFaellig = _faelligAm is not null && jetzt >= _faelligAm;
            if (!istFaellig)
            {
                return;
            }

            _faelligAm = null;
            _uhr.Entferne(this);
            _aufruf(_zustand);
        }

        private static DateTimeOffset? FaelligAm(DateTimeOffset jetzt, TimeSpan frist)
        {
            if (frist == Timeout.InfiniteTimeSpan)
            {
                return null;
            }

            return jetzt + frist;
        }
    }
}
