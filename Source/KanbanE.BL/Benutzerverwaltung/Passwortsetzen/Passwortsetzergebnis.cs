namespace KanbanE.BL.Benutzerverwaltung.Passwortsetzen;

public sealed record Passwortsetzergebnis(Passwortsetzausgang Ausgang, int BeendeteSitzungen = 0);
