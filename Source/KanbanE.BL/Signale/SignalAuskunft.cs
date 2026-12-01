using System.Collections.ObjectModel;

namespace KanbanE.BL.Signale;

public sealed class SignalAuskunft(SignalRepository repository)
{
    private static readonly Signal Faellig = new(Signalschluessel.Faellig, Signalbezeichnung.Faellig, "amber", Eingebaut: true);

    public async Task<Signalliste> LiesAsync(CancellationToken ct = default)
    {
        var eingerichtet = await repository.LiesAsync(ct);
        return new Signalliste([.. eingerichtet, Faellig]);
    }
}

public sealed class Signalliste : ReadOnlyCollection<Signal>
{
    internal Signalliste(IList<Signal> signale) : base(signale) { }
}
