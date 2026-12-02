namespace KanbanE.BL.Anwendungsregister;

// Aufgaben nennt nur die Abweisung anwendung.verwendet: so viele Aufgaben haben die Anwendung als Herkunft (PO #108).
public sealed record AnwendungspflegeErgebnis(Anwendung? Anwendung, string? Fehlercode, int? Aufgaben = null);
