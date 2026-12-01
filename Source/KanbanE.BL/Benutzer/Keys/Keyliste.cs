namespace KanbanE.BL.Benutzer.Keys;

public sealed class Keyliste(IEnumerable<Keyeintrag> keys)
{
    private readonly Keyeintrag[] _keys = keys.ToArray();

    public int Anzahl => _keys.Length;

    public IEnumerator<Keyeintrag> GetEnumerator() => ((IEnumerable<Keyeintrag>)_keys).GetEnumerator();
}
