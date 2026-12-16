namespace KanbanE.BL.Personen;

// Eine Person, wie die Historie sie nennt: heutiges Kürzel und heutiger Name, nie der Anmeldename (ADR-0049: gelesen über den Primärschlüssel).
public sealed record Historienperson(string Kuerzel, string Name);
