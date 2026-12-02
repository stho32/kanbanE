namespace KanbanE.AcceptanceTests.Testsprache.Benutzer;

// Zeitpunkte auf der Uhr des Testfalls: der Server hat die Anfrage irgendwann zwischen Gesendet und Beantwortet bearbeitet.
internal sealed record Anfragefenster(TimeSpan Gesendet, TimeSpan Beantwortet);
