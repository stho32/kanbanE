namespace KanbanE.BL.Benutzer.Aendern;

public sealed record Passwortaenderungsergebnis(Passwortaenderungsausgang Ausgang, int BeendeteSitzungen = 0);
