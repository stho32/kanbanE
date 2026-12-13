namespace KanbanE.BL.Boards.Fever;

// Die Vorgaben der Fever-Einstellungen an einer einzigen Stelle (ADR-0086 Entscheidung 1, Vorgaben wie kanbanD, PO #81 (3)): ein Wert, der in der Zeile fehlt (NULL), gilt als diese
// Vorgabe. Puffer und Zieltermin haben keine: leer heißt „kein Puffer“ und „nicht gesetzt“. Weder das Schema noch eine andere Stelle der Logik kennt diese Zahlen.
public static class Feverstandard
{
    public const int Perzentil = 95;
    public const int Wochentage = 5;
    public const int AufloesungInTagen = 1;
    public static readonly Feverzone Gelb = new(10, 70);
    public static readonly Feverzone Rot = new(30, 100);
}
