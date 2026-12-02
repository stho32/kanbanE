namespace KanbanE.BL.Aufgaben.Aendern;

// Die Form aller gesendeten Felder ist geprüft; null heißt „nicht gesendet“. Die Klasse prüft erst die Transaktion (sie hängt an den Boards).
internal sealed record GepruefteAenderung(Aufgabenbeschreibung? Beschreibung, string? Titel, Feldwert? Klasse, Labelliste? Labels,
    Faelligkeitsangabe? Faellig);

internal sealed record Faelligkeitsangabe(DateOnly? Tag);
