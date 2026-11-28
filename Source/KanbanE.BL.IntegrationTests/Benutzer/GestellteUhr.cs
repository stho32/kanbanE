namespace KanbanE.BL.IntegrationTests.Benutzer;

internal sealed class GestellteUhr : TimeProvider
{
    public GestellteUhr(DateTimeOffset jetzt)
    {
        Jetzt = jetzt;
    }

    public DateTimeOffset Jetzt { get; set; }

    public override DateTimeOffset GetUtcNow()
    {
        return Jetzt;
    }
}
