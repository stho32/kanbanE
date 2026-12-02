namespace KanbanE.BL.Ereignisse;

// Kürzel und Name des Handelnden sind null, wenn kein Benutzer handelte (Notweg am Server).
public sealed record Benutzerverlaufszeile(DateTimeOffset Zeitpunkt, string Art, string? HandelnderKuerzel, string? HandelnderName, string? NeuerWert);
