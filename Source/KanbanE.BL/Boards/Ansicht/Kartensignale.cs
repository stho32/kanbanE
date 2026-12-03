namespace KanbanE.BL.Boards.Ansicht;

// Schlüssel der Signale einer Karte in der Reihenfolge der Leseantwort; Bezeichnung und Farbe nennt die Board-Antwort einmal (R00050).
public sealed class Kartensignale
{
    private readonly string[] _schluessel;

    internal Kartensignale(IEnumerable<string> schluessel)
    {
        _schluessel = schluessel.ToArray();
    }

    public int Signalanzahl => _schluessel.Length;

    public IEnumerator<string> GetEnumerator() => ((IEnumerable<string>)_schluessel).GetEnumerator();
}
