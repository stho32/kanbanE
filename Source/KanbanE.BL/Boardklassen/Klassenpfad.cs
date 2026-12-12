using KanbanE.BL.Klassenvorgabe;

namespace KanbanE.BL.Boardklassen;

// Der Schlüssel aus der Adresse eines Wegs: seine Form wird vor jeder Abfrage und vor dem Lesen des Boards geprüft (ADR-0082 Entscheidung 5), mit denselben Regeln wie in der Vorgabe.
public static class Klassenpfad
{
    // null heißt gültig; sonst der Fehlercode (`klasse.schluessel-ungueltig` oder `klasse.schluessel-reserviert`).
    public static string? Pruefe(string schluessel) => Klassenschluessel.Pruefe(schluessel);
}
