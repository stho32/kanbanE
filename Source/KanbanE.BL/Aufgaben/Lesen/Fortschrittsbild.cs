namespace KanbanE.BL.Aufgaben.Lesen;

public sealed record Fortschrittsbild(int? Prozent, string? Kurzstatus, DateTimeOffset GesetztAm, Fortschrittsbild.Person Von, Fortschrittsbild.Person? Ueber = null)
{
    public sealed record Person(string Kuerzel, string Name);
}
