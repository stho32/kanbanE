namespace KanbanE.BL.Aufgaben.Abhaengigkeiten;

// Die zwei Arten der Beziehung: braucht (gerichtet, „gebraucht von“ ist dieselbe Zeile aus Sicht des Vorgängers) und verwandt (ungerichtet, ohne Wirkung).
public enum Abhaengigkeitsart
{
    Braucht,
    Verwandt
}

public enum Abhaengigkeitsrichtung
{
    Setzen,
    Entfernen
}
