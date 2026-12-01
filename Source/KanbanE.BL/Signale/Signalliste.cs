namespace KanbanE.BL.Signale;

public sealed class Signalliste
{
    private readonly Signal[] _signale;

    internal Signalliste(Signal[] signale)
    {
        _signale = signale;
    }

    public IEnumerator<Signal> GetEnumerator() => ((IEnumerable<Signal>)_signale).GetEnumerator();
}
