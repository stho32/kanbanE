namespace KanbanE.BL.Aufgaben.Lesen;

// Signale einer Aufgabe: eingerichtete in Anlegereihenfolge, entfernte danach binär nach Schlüssel (R00050, B0588).
public sealed class Aufgabensignalliste
{
    private readonly Aufgabensignal[] _signale;

    internal Aufgabensignalliste(IEnumerable<Aufgabensignal> signale)
    {
        _signale = signale.ToArray();
    }

    public int Signalanzahl => _signale.Length;

    public IEnumerator<Aufgabensignal> GetEnumerator() => ((IEnumerable<Aufgabensignal>)_signale).GetEnumerator();
}
