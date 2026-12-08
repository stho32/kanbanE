using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Boards.Ansicht;

public sealed record Boardsicht(int Id, string Slug, string Titel, Boardstufe Recht, Nummernkreissicht Nummernkreis, Spaltensichten Spalten);
