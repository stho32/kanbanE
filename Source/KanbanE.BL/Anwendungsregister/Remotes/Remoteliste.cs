namespace KanbanE.BL.Anwendungsregister.Remotes;

public sealed class Remoteliste
{
    private readonly GitRemote[] _remotes;

    internal Remoteliste(IEnumerable<GitRemote> remotes) => _remotes = remotes.ToArray();

    public IEnumerator<GitRemote> GetEnumerator() => ((IEnumerable<GitRemote>)_remotes).GetEnumerator();
}
