using KanbanE.BL.Boards.Platzierung;

namespace KanbanE.BL.Aufgaben.Abhaengigkeiten;

// Das Fragment „Vorgänger offen“ (ADR-0120 Entscheidung 5, Invariante 4): genau eine Stelle sagt, wann ein Vorgänger noch offen ist. Fenster und Karte (und später der Filter `wartet` und
// das Ziehen) rufen dieses Fragment; ein Architekturtest hält es auf einem Text. Ab I0111 steht hier zusätzlich „archiviert beendet das Warten“.
internal static class Wartesicht
{
    public static string Offen(string vorgaengerId) => Erledigtsicht.Offen(vorgaengerId);
}
