namespace KanbanE.BL.Aufgaben.Verlauf;

// Eine gelesene Seite des Verlaufs: höchstens `limit` Zeilen neueste zuerst, die Gesamtzahl der gezählten Einträge (auf jeder Seite gleich) und der Cursor der nächsten Seite
// (null, wenn danach kein gezählter Eintrag folgt).
public sealed record Verlauflesung(IReadOnlyList<Verlaufszeile> Zeilen, long Anzahl, Verlaufsschranke? Weiter);
