using KanbanE.BL.Boards.Rechte.Verwaltung;
using KanbanE.BL.Personen.Verzeichnis;

namespace KanbanE.BL.Benutzerverwaltung;

public sealed class VerwaisteBoardsJeBenutzer(IEnumerable<(int BenutzerId, VerwaistesBoard Board)> zuordnungen, Lesezaehlung lesezaehlung)
{
    private readonly ILookup<int, VerwaistesBoard> _boardsNachBenutzer = zuordnungen.ToLookup(zuordnung => zuordnung.BenutzerId, zuordnung => zuordnung.Board);

    public static VerwaisteBoardsJeBenutzer Keine { get; } = new([], new Lesezaehlung(0, 0));

    public Lesezaehlung Lesezaehlung { get; } = lesezaehlung;

    public VerwaisteBoards Von(int benutzerId) => new(_boardsNachBenutzer[benutzerId]);
}
