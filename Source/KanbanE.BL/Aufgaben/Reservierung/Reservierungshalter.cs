namespace KanbanE.BL.Aufgaben.Reservierung;

// Besitzer einer Reservierung ist das Paar aus Benutzer des Keys oder der Sitzung und Kennung der Instanz (PO #37 Frage 2).
public sealed record Reservierungshalter(int BenutzerId, string Instanz);
