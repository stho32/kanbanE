namespace KanbanE.BL.Benutzerverwaltung.Loeschen;

// Die Schritte der einen Transaktion in ihrer Reihenfolge (ADR-0043): Sperrfolge Benutzer vor Board vor BoardRecht.
public enum Loeschschritt
{
    Sperre,
    Sitzungen,
    Keys,
    Rechte,
    Person,
    Zeile,
    Ereignis
}
