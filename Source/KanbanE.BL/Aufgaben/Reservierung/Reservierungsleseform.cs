using KanbanE.BL.Boards.Ansicht;

namespace KanbanE.BL.Aufgaben.Reservierung;

public sealed record Reservierungsleseform(Reservierungscursor? Nach, int Limit) : Leseformergebnis;
