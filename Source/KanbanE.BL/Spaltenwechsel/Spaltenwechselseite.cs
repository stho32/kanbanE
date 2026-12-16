namespace KanbanE.BL.Spaltenwechsel;

// Eine Seite der Spaltenwechsel in zeitlicher Folge; Weiter ist der Cursor der letzten gelieferten Zeile, wenn noch ein passender Wechsel folgt.
public sealed record Spaltenwechselseite(IReadOnlyList<Spaltenwechselzeile> Wechsel, Wechselcursor? Weiter);
