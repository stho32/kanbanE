namespace KanbanE.BL.Ereignisse;

// Kürzel und Name des Handelnden sind null, wenn kein Benutzer handelte (Notweg am Server); altes und neues Kürzel stehen nur
// beim Kürzelwechsel und kommen aus dem Register über die Ids im Ereignis (R00052, ADR-0049).
public sealed record Benutzerverlaufszeile(DateTimeOffset Zeitpunkt, string Art, string? HandelnderKuerzel, string? HandelnderName, string? NeuerWert,
    string? AltesKuerzel, string? NeuesKuerzel);
