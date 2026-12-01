namespace KanbanE.BL.Personen.Verzeichnis;

public interface IPersonenverzeichnis
{
    Task<Personenseite> LiesSeiteAsync(Personenlistenform form, CancellationToken ct);

    Task<Personensuchzeilen> SucheAsync(string suchtext, int hoechstensZeilen, CancellationToken ct);
}
