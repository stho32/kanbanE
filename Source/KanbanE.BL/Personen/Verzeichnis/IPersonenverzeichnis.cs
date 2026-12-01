namespace KanbanE.BL.Personen.Verzeichnis;

public interface IPersonenverzeichnis
{
    Task<Personenseite> LiesSeiteAsync(Personenlistenform form, CancellationToken ct);
}
