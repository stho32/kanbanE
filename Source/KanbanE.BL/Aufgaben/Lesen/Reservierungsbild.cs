namespace KanbanE.BL.Aufgaben.Lesen;

// Person mit heutigem Kürzel und Namen (ADR-0049), Beginn und Ablauf in UTC-Zeitpunkten.
public sealed record Reservierungsbild(Reservierungsbild.Person Von, string Instanz, DateTimeOffset Beginn, DateTimeOffset LaeuftAb)
{
    public sealed record Person(string Kuerzel, string Name);
}
