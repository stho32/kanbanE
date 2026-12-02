namespace KanbanE.BL.Benutzer.Neusetzen;

public sealed record Passwortziel(int BenutzerId, bool IstSuperadmin, bool IstGeloescht);
