namespace KanbanE.BL.Aufgaben.Lesen;

// Der Rückverweis einer ausgegliederten Aufgabe: Kennung per Primärschlüssel, Nummer und Titel sind die jetzigen der Quelle (sie folgen ihrer Umbenennung).
public sealed record Aufgabenquelle(Aufgabenkennung Kennung, string? Kreis, long? Nummer, string Titel);
