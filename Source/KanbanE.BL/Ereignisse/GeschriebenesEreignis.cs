namespace KanbanE.BL.Ereignisse;

// Zahl: bei Sammelmeldungen (aufgaben.geaendert) die Zahl der Aufgaben des Boards, nie eine Kennung. Der Strom meldet die Schreibzeit, nie den fachlichen Zeitpunkt eines Nachtrags (ADR-0074 Festlegung 11); ohne Angabe gilt der Zeitpunkt als Schreibzeit.
public sealed record GeschriebenesEreignis(long Nr, int BoardId, string Art, DateTimeOffset Zeitpunkt, Guid? AufgabeId = null,
    int? SpalteId = null, int? VonSpalteId = null, DateTimeOffset? GeschriebenAm = null, int? Zahl = null)
{
    public DateTimeOffset Schreibzeit
    {
        get
        {
            if (GeschriebenAm is DateTimeOffset geschrieben)
            {
                return geschrieben;
            }

            return Zeitpunkt;
        }
    }
}
