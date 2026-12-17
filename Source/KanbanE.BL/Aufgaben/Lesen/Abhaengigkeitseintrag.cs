using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Aufgaben.Lesen;

// Ein sichtbares Gegenstück einer Kante, wie die Leseantwort es nennt (R00166): Kennung, Nummer (nur, wenn der Leser den Kreis sehen darf), Titel und der Zustand „wartet“.
// Bei „braucht“ heißt wartet: dieser Vorgänger ist noch offen. Bei „gebraucht von“: dieser Nachfolger wartet auf die gelesene Aufgabe, solange sie offen ist. Bei „verwandt“ ist es immer falsch.
public sealed record Abhaengigkeitseintrag(Aufgabenkennung Aufgabe, Aufgabennummer? Nummer, string Titel, bool Wartet);
