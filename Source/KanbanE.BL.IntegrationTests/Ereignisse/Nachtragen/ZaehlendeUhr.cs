namespace KanbanE.BL.IntegrationTests.Ereignisse.Nachtragen;

// Zählt, wie oft eine Aktion die Uhr fragt: ein Nachtrag braucht genau eine Schreibzeit je Aktion (Angriffsmatrix I0041 D5).
internal sealed class ZaehlendeUhr(DateTimeOffset jetzt) : TimeProvider
{
    private int _aufrufe;

    public int Aufrufe => _aufrufe;

    public override DateTimeOffset GetUtcNow()
    {
        Interlocked.Increment(ref _aufrufe);
        return jetzt;
    }
}
