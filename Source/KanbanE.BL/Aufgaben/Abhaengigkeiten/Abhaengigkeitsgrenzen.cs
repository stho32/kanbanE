namespace KanbanE.BL.Aufgaben.Abhaengigkeiten;

// Die Zahlen der Abhängigkeiten als Konstanten (PO #109 (5), ADR-0120 Entscheidungen 2 und 4): keine Einstellung, nicht in der Beschreibung; eine Anhebung wäre eine neue Entscheidung.
// Die Deckel der Kreisprüfung gehen als Parameter in den Stapel — ein Quelltext für Stapel und Testorakel.
internal static class Abhaengigkeitsgrenzen
{
    public const int HoechstensVorgaenger = 20;
    public const int HoechstensNachfolger = 200;
    public const int HoechstensVerwandte = 50;
    public const int HoechsteBesuchte = 2000;
    public const int HoechsteEbenen = 100;
}
