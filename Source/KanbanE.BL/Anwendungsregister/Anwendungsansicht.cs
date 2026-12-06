using KanbanE.BL.Anwendungsregister.Remotes;

namespace KanbanE.BL.Anwendungsregister;

// Die Leseform einer Anwendung mit ihren Zuordnungen (R00057): Klon-Adresse und Zuordnungen entstehen beim Lesen aus Basis und Pfad.
// Keine Ids: nach außen zeigt nur das Kürzel (Angriffsmatrix I0202 L2). Ein Key bekommt die Notiz (Repository) nicht; das entscheidet der Weg.
public sealed record Anwendungsansicht(string Kuerzel, string Name, string? Repository, string? KlonAdresse, IReadOnlyList<Zuordnung> Remotes);

public sealed record Anwendungsansichtsergebnis(Anwendungsansicht? Anwendung, string? Fehlercode);
