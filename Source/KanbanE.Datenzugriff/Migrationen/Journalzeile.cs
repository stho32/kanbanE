namespace KanbanE.Datenzugriff.Migrationen;

public sealed record Journalzeile(int Nummer, string Name, string Pruefsumme, DateTimeOffset EingespieltAm);
