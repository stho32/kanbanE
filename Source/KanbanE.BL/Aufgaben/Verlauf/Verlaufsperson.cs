namespace KanbanE.BL.Aufgaben.Verlauf;

// Eine Person, wie der Verlauf sie nennt: heutiges Kürzel und heutiger Name über den Primärschlüssel (ADR-0049), stillgelegt als eigenes Merkmal.
public sealed record Verlaufsperson(string Kuerzel, string Name, bool Stillgelegt);
