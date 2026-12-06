namespace KanbanE.BL.Anwendungsregister.Remotes;

// Die eine Lesestelle der Remotes: nach Kürzel, mit der Zahl der zugeordneten Anwendungen; für jeden Angemeldeten, auch für einen Key.
public sealed class Remoteauskunft(GitRemoteRepository repository)
{
    public async Task<Remoteliste> LiesAsync(CancellationToken ct = default)
    {
        var remotes = await repository.LiesAsync(ct);
        return new Remoteliste(remotes);
    }
}
