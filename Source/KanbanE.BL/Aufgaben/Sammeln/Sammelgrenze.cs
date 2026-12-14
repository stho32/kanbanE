namespace KanbanE.BL.Aufgaben.Sammeln;

// Der einzige Ort, der die Zahlen der Sammelwege nennt (ADR-0098 Entscheidung 4, A00152): höchstens 5000 Einträge, höchstens 8 MiB Körper.
// Die Scheibe ist die Zahl der Zeilen je Sperr- und Schreibanweisung; sie bleibt weit unter der Schwelle, ab der SQL Server Zeilensperren
// auf die Tabelle hebt (rund 5000 je Anweisung).
public static class Sammelgrenze
{
    public const int HoechstensEintraege = 5000;
    public const int HoechstensKoerperInByte = 8 * 1024 * 1024;
    public const int HoechstensZeilenJeAnweisung = 1000;
}
