namespace KanbanE.BL.Aufgaben.Lesen;

// Bezeichnung und Farbe fehlen, wenn das Signal nicht mehr eingerichtet ist (PO #22).
public sealed record Aufgabensignal(string Schluessel, string? Bezeichnung, string? Farbe);
