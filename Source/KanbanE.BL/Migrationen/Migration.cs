namespace KanbanE.BL.Migrationen;

public sealed record Migration(int Nummer, string Name, string Sql, string Pruefsumme);
