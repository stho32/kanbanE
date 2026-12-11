namespace KanbanE.BL.Benutzer.Keys;

public sealed record Keyaufloesung(AngemeldeterBenutzer? Benutzer, string? Abweisungsgrund, Keynutzung? Nutzung = null);
