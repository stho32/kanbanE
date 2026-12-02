namespace KanbanE.BL.Benutzer.Neusetzen;

public sealed record Passwortsetzung(int BenutzerId, Passworthash Hash, int HandelnderBenutzerId, DateTimeOffset Zeitpunkt);
