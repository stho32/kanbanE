namespace KanbanE.BL.Aufgaben.OhneBoard;

// Was der Weg ohne Board entgegennimmt (ADR-0108 Festlegung 2): nur Titel und Zuständige. Board, Spalte, Zeitpunkt und Schlüssel gibt es hier nicht — der Adapter weist
// sie ab, bevor eine Anfrage entsteht.
public sealed record OhneBoardAnfrage(string? Titel, IReadOnlyList<string>? Zustaendige);
