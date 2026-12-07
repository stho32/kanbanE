namespace KanbanE.BL.Aufgaben.Ausgliedern;

// Zielboard als Slug (ein Board der Quelle), Stand der Teilaufgabe (Pflicht: der Weg ist nicht umkehrbar), Zielspalte oder null für die erste.
public sealed record Ausgliederungsanfrage(string Board, int Version, int? Spalte);
