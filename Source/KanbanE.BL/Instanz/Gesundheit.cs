using KanbanE.BL.Ablage;

namespace KanbanE.BL.Instanz;

// Einrichtung ist null, solange sie unbekannt ist (Datenbank tot, Abschluss nicht gemerkt).
public sealed record Gesundheit(Einrichtungsschritt? Einrichtung, Datenbankgesundheit Datenbank, Ablagegesundheit Ablage);

public enum Datenbankgesundheit
{
    Ok,
    Fehler
}
