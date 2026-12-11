namespace KanbanE.BL.Boards.Spalten;

// Ein Eintrag des Registers „Spaltenverweise“: eine Tabelle, die auf eine Spalte zeigt, und die Anweisung, die ihre Zeilen für eine Spalte zählt
// (Parameter @SpalteId, ein Wert: die Zahl). Karten zählen ihre Zahl in die Meldung, Einstellungen sind „in Verwendung“.
internal sealed record Spaltenverweis(string Tabelle, string Zaehlanweisung, Verweisart Art);

internal enum Verweisart
{
    Karten,
    Einstellung
}
