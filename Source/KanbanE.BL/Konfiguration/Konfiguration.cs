namespace KanbanE.BL.Konfiguration;

public sealed record Konfiguration(string Datenbank, string Adresse, int Port, Protokolleinstellungen Protokoll);
