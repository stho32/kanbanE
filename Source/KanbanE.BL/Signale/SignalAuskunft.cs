namespace KanbanE.BL.Signale;

public sealed class SignalAuskunft(SignalRepository repository)
{
    private static readonly Signal Faellig = new(Signalschluessel.Faellig, Signalbezeichnung.Faellig, "amber", Eingebaut: true);

    public async Task<Signalliste> LiesAsync(CancellationToken ct = default)
    {
        var eingerichtet = await repository.LiesAsync(ct);
        return new Signalliste([.. eingerichtet, Faellig]);
    }

    // Nur für formgeprüfte Schlüssel (Aufgabensignalpruefung): die Datenbank setzte 'fragen ' und 'fragen' gleich.
    public Task<int?> EingerichteteIdAsync(string schluessel, CancellationToken ct = default) => repository.EingerichteteIdAsync(schluessel, ct);

    public Task<int?> IdAsync(string schluessel, CancellationToken ct = default) => repository.IdAsync(schluessel, ct);
}
