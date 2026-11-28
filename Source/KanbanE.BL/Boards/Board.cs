using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Boards;

public sealed record Board(int Id, string Slug, string Titel, Boardspalten Spalten, EigenerNummernkreis Nummernkreis);
