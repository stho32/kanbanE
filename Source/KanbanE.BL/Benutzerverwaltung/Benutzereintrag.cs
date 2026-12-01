namespace KanbanE.BL.Benutzerverwaltung;

public sealed record Benutzereintrag(string Kuerzel, string Name, string Anmeldename, string Zustand, DateTimeOffset AngelegtAm);
