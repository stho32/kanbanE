namespace KanbanE.BL.Transkripterfassung;

// Die Vorgabe liest jeder Angemeldete und jeder Key; der Stand nennt keine Board-Namen.
public sealed class TranskriptvorgabeLesen
{
    private readonly TranskripterfassungRepository _repository;

    public TranskriptvorgabeLesen(string verbindung) : this(new TranskripterfassungRepository(verbindung)) { }

    internal TranskriptvorgabeLesen(TranskripterfassungRepository repository)
    {
        _repository = repository;
    }

    public Task<Transkriptvorgabestand> LiesAsync(CancellationToken ct = default) => _repository.LiesVorgabeAsync(ct);
}
