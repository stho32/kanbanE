using System.Collections;

namespace KanbanE.BL.Anwendungsregister.Remotes;

public sealed class Remoteliste : IEnumerable<GitRemote>
{
    private readonly GitRemote[] _remotes;

    internal Remoteliste(IEnumerable<GitRemote> remotes) => _remotes = remotes.ToArray();

    public IEnumerator<GitRemote> GetEnumerator() => ((IEnumerable<GitRemote>)_remotes).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
