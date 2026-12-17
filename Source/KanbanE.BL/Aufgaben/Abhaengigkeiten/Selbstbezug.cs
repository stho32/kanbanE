using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.BL.Aufgaben.Abhaengigkeiten;

// Eine Aufgabe braucht sich nicht selbst und ist nicht mit sich selbst verwandt (ADR-0120 N3, Angriffsmatrix I0109 Z04, Z05): verglichen als geparste Kennung, nie als Text — GROSS und
// die einmal dekodierte Schreibweise mit `%2D` sind dieselbe Aufgabe. Die Tür fragt es vor dem Körper und vor jedem Zugriff auf die Datenbank, beide Arten, beide Richtungen.
public static class Selbstbezug
{
    public static bool Ist(Aufgabenkennung wartend, Aufgabenkennung gegenstueck) => wartend.Wert == gegenstueck.Wert;
}
