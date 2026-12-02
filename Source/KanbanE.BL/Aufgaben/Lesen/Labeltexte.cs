namespace KanbanE.BL.Aufgaben.Lesen;

public sealed class Labeltexte
{
    private readonly string[] _labels;

    internal Labeltexte(IEnumerable<string> labels)
    {
        _labels = labels.ToArray();
    }

    public int Labelanzahl => _labels.Length;

    public IEnumerator<string> GetEnumerator() => ((IEnumerable<string>)_labels).GetEnumerator();
}
