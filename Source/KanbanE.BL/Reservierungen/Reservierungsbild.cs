namespace KanbanE.BL.Reservierungen;

// Person mit heutigem Kürzel und Namen (ADR-0049), Beginn und Ablauf in UTC-Zeitpunkten; nie eine interne Kennung.
public sealed record Reservierungsbild(Reservierungsperson Person, string Instanz, DateTimeOffset Beginn, DateTimeOffset LaeuftAb);

public sealed record Reservierungsperson(string Kuerzel, string Name);
