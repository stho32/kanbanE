using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Boards.Rechte;

internal sealed record SichtbaresBoard(int Id, string Slug, string Titel, Boardstufe Recht, Nummernkreissicht Nummernkreis);
