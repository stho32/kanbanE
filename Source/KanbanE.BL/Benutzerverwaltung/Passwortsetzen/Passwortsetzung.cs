using KanbanE.BL.Benutzer;

namespace KanbanE.BL.Benutzerverwaltung.Passwortsetzen;

public sealed record Passwortsetzung(int BenutzerId, Passworthash Hash, int HandelnderBenutzerId, DateTimeOffset Zeitpunkt);
