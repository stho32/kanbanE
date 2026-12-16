namespace KanbanE.BL.Aufgaben.Verlauf;

// Die Teile eines Eintrags, die ein Ort oder ein Verweis sind; sie stehen nur im Eintrag, wenn der Betrachter das Board sieht.
public sealed record Verlaufsboard(string Slug, string Titel);

// Eine gelöschte Spalte steht mit Name null.
public sealed record Verlaufsspalte(int Id, string? Name);

public sealed record Verlaufsklasse(string Schluessel);

public sealed record Verlaufssignal(string Schluessel, string Bezeichnung);

public sealed record Verlaufsreservierung(string? Instanz, Verlaufsperson? Person);
