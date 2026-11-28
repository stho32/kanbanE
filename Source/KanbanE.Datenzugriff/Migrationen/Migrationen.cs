namespace KanbanE.Datenzugriff.Migrationen;

public sealed class Migrationen
{
    private readonly Migration[] _migrationen;

    public Migrationen(IEnumerable<Migration> migrationen)
    {
        _migrationen = migrationen.ToArray();
    }

    public int Anzahl => _migrationen.Length;

    public Migration this[int index] => _migrationen[index];

    public IEnumerator<Migration> GetEnumerator()
    {
        foreach (var migration in _migrationen)
        {
            yield return migration;
        }
    }
}
