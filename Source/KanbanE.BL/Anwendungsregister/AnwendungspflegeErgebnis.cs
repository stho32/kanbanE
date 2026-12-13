namespace KanbanE.BL.Anwendungsregister;

// Aufgaben nennt nur die Abweisung anwendung.verwendet: so viele Aufgaben haben die Anwendung als Herkunft (PO #108); Boards und Archiviert nennt nur die Abweisung anwendung.gebunden: so viele aktive und so viele archivierte Boards halten die Anwendung (PO #78).
public sealed record AnwendungspflegeErgebnis(Anwendung? Anwendung, string? Fehlercode, int? Aufgaben = null, int? Boards = null, int? Archiviert = null);
