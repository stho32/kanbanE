namespace KanbanE.BL.Boards.Berichtsbasis;

// Was für die Berichte eines Boards gilt (ADR-0085 Entscheidung 4): ab welchem Tag gerechnet wird (leer = von Anfang an) und welche Spalte als erledigt zählt. ErledigtSpalteId ist die
// wirksame Spalte — die gesetzte oder, ohne Wahl, die Abschlussspalte; Gesetzt sagt, welche von beiden es ist. Abschlussspalte ist immer die abgeleitete (aktive Spalte mit der höchsten
// Position), für die Berichte, die ihr weiter folgen. Der Name der wirksamen Spalte wird beim Lesen aufgelöst und nie gespeichert.
public sealed record Berichtsbasisstand(DateOnly? RechnenAb, int ErledigtSpalteId, string ErledigtSpalteName, bool Gesetzt, int Abschlussspalte);
