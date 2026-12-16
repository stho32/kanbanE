namespace KanbanE.BL.Aufgaben.Verlauf;

// Wie ein Betrachter eine Zeile des Verlaufs sieht (ADR-0121 Festlegung 4): Voll mit Ort, OhneOrt (Anlegen ohne Board und Spalte), Anonym (eine Bewegung ohne Ort) oder Verborgen (fehlt ganz).
public enum Verlaufssichtart
{
    Voll,
    OhneOrt,
    Anonym,
    Verborgen
}
