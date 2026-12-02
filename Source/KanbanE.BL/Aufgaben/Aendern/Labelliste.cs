namespace KanbanE.BL.Aufgaben.Aendern;

public sealed class Labelliste
{
    private readonly Aufgabenlabel[] _labels;

    internal Labelliste(IEnumerable<Aufgabenlabel> labels)
    {
        _labels = labels.ToArray();
    }

    public int Labelanzahl => _labels.Length;

    public Aufgabenlabel this[int index] => _labels[index];

    public IEnumerator<Aufgabenlabel> GetEnumerator() => ((IEnumerable<Aufgabenlabel>)_labels).GetEnumerator();
}
