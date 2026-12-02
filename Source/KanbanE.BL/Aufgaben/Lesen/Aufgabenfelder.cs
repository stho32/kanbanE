using KanbanE.BL.Klassenvorgabe;

namespace KanbanE.BL.Aufgaben.Lesen;

// Klasse, Labels in der Reihenfolge der Eingabe, Fälligkeit und die Klassen, die der Benutzer wählen kann (R00045).
public sealed record Aufgabenfelder(Aufgabenklasse? Klasse, Labeltexte Labels, DateOnly? Faellig, Klassenliste Waehlbar);
