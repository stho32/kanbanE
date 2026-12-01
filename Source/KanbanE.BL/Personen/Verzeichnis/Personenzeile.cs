namespace KanbanE.BL.Personen.Verzeichnis;

public sealed record Personenzeile(string Kuerzel, string Name, Personenart Art, bool MitBenutzer);
