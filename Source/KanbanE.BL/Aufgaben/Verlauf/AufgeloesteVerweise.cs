namespace KanbanE.BL.Aufgaben.Verlauf;

// Die aufgelösten Verweise einer Seite (nur Sichtbares): ein Board oder eine Spalte eines Boards, das der Betrachter nicht sieht, fehlt hier und wird darum nie genannt.
// Eine gelöschte Spalte steht mit Name null; eine neue Aufgabe, die der Betrachter nicht sieht, fehlt in NeueAufgaben.
public sealed record AufgeloesteVerweise(
    IReadOnlyDictionary<int, Verlaufsperson> Personen,
    IReadOnlyDictionary<int, (int PersonId, Verlaufsperson Person)> Benutzer,
    IReadOnlyDictionary<int, (string Slug, string Titel)> Boards,
    IReadOnlyDictionary<int, string?> Spalten,
    IReadOnlyDictionary<int, string> Klassen,
    IReadOnlyDictionary<int, (string Schluessel, string Bezeichnung)> Signale,
    IReadOnlyDictionary<int, string> Anwendungen,
    IReadOnlyDictionary<string, Verlaufsperson> Kuerzel,
    IReadOnlyDictionary<Guid, string> Teilaufgaben,
    IReadOnlyDictionary<Guid, string> NeueAufgaben)
{
    public static AufgeloesteVerweise Leer { get; } = new(
        new Dictionary<int, Verlaufsperson>(), new Dictionary<int, (int, Verlaufsperson)>(), new Dictionary<int, (string, string)>(), new Dictionary<int, string?>(),
        new Dictionary<int, string>(), new Dictionary<int, (string, string)>(), new Dictionary<int, string>(), new Dictionary<string, Verlaufsperson>(),
        new Dictionary<Guid, string>(), new Dictionary<Guid, string>());
}
