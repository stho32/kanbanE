using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.Boards.Rechte.Verwaltung;

// Meldungen erst nach dem Commit an den Verteiler: vorher sähe ein Strom ein Ereignis, das zurückgerollt werden kann.
internal sealed record Rechteentzug(int AnzahlEntzogen, VerwaisteBoards Verwaiste, IReadOnlyList<GeschriebenesEreignis> Meldungen);
