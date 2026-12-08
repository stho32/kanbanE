using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Boards.Platzierung;

public sealed record Anlageort(int BoardId, string Slug, int KreisId, string Kreis, int SpalteId, string Spaltenname,
    Nummernkreisart KreisArt);
