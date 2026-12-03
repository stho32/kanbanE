namespace KanbanE.BL.Aufgaben.Kommentare;

// Frueher ist eine Schranke Id < Frueher innerhalb der Aufgabe im Pfad, kein Schlüssel: ein fremder Cursor ist nur eine Zahl
// (Angriffsmatrix I0105 E2, Empfehlung A). Ohne Frueher die neueste Seite.
public sealed record Kommentarseitenwahl(int Limit, long? Frueher)
{
    public const int VorgabeLimit = 50;
    public const int HoechstesLimit = 200;
}
