namespace KanbanE.BL.Benutzerverwaltung.Verlauf;

// Durch ist null, wenn kein Benutzer handelte (Notweg am Server).
public sealed record Verlaufseintrag(DateTimeOffset Zeitpunkt, string Art, Handelnder? Durch, Verlaufszusatz Zusatz);
