using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Boards.Nummernkreiszuordnung;

internal sealed record Zuordnungsboard(int Id, string Slug, int KreisId);

internal sealed record Zuordnungsziel(int KreisId, Nummernkreissicht Sicht);
