namespace KanbanE.BL.Benutzerverwaltung;

public interface IVerwaisteBoardsLeser
{
    Task<VerwaisteBoardsJeBenutzer> LiesAsync(IReadOnlyCollection<int> geloeschteBenutzerIds, CancellationToken ct);
}
