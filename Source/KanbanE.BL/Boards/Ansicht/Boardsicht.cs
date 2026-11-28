using KanbanE.BL.Boards.Rechte;

namespace KanbanE.BL.Boards.Ansicht;

public sealed record Boardsicht(int Id, string Slug, string Titel, Boardstufe Recht, Spaltensichten Spalten);
