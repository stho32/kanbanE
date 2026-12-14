namespace KanbanE.BL.Aufgaben.Reservierung;

internal sealed record Reservierungszeile(Reservierungshalter Halter, int PersonId, DateTimeOffset Beginn);
