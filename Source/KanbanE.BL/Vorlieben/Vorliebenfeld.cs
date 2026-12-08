namespace KanbanE.BL.Vorlieben;

// Ein gesendetes Feld, so wie es im Körper stand. `Text` ist null, wenn der Wert kein Text war (null, Zahl, Wahrheitswert, Liste, Objekt).
public sealed record Vorliebenfeld(string Name, string? Text);
