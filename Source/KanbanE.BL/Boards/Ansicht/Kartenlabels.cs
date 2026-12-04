namespace KanbanE.BL.Boards.Ansicht;

public sealed class Kartenlabels
{
    private readonly string[] _labels;

    internal Kartenlabels(IEnumerable<string> labels)
    {
        _labels = labels.ToArray();
    }

    public int Labelanzahl => _labels.Length;

    public IEnumerator<string> GetEnumerator() => ((IEnumerable<string>)_labels).GetEnumerator();
}
