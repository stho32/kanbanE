using KanbanE.BL.Boards.Rechte.Verwaltung;

namespace KanbanE.BL.Benutzerverwaltung;

public sealed class VerwaisteBoardsJeBenutzer(IEnumerable<(int BenutzerId, VerwaistesBoard Board)> zuordnungen)
{
    private readonly ILookup<int, VerwaistesBoard> _boardsNachBenutzer = zuordnungen.ToLookup(zuordnung => zuordnung.BenutzerId, zuordnung => zuordnung.Board);

    public static VerwaisteBoardsJeBenutzer Keine { get; } = new([]);

    public VerwaisteBoards Von(int benutzerId) => new(_boardsNachBenutzer[benutzerId]);
}
