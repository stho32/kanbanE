namespace KanbanE.BL.Anwendungsregister.Remotes;

// Anwendungen nennt nur die Abweisung remote.verwendet: so viele Anwendungen haben den Remote zugeordnet.
public sealed record Remotepflegeergebnis(GitRemoteeingabe? Remote, string? Fehlercode, int? Anwendungen = null);
