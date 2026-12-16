namespace KanbanE.BL.Aufgaben.Verlauf;

// Ein Eintrag des Verlaufs, wie der Betrachter ihn sieht: die Grundfelder und genau die Felder der Positivliste seiner Art (A00180). GeschriebenAm ist gesetzt, wenn der Eintrag nachgetragen ist.
// Ein Eintrag hat keine Kennung und keine Ereignisnummer: der Cursor steht nur in der Antwort der Seite.
public sealed record Aufgabenverlaufseintrag(string Art, DateTimeOffset Zeitpunkt, DateTimeOffset? GeschriebenAm, Verlaufsperson Wer, Verlaufsperson? Ueber, IReadOnlyDictionary<string, object?> Felder);
