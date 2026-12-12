using KanbanE.BL.Aufgaben.Aendern;

namespace KanbanE.BL.Aufgaben.Kommentare;

// Nachtragsabweisung: das fertige Ergebnis, wenn der Wunsch `zeitpunkt` abgewiesen wurde; der Ausgang ist dann Unveraendert (nichts geschrieben).
internal sealed record Kommentarschreibung(Schreibausgang Ausgang, Kommentar? Kommentar, Aenderungsmeldungen Meldungen, Kommentarergebnis? Nachtragsabweisung = null)
{
    public static Kommentarschreibung Ohne(Schreibausgang ausgang) => new(ausgang, null, new Aenderungsmeldungen([]));

    public static Kommentarschreibung Abgewiesen(Kommentarergebnis ergebnis) =>
        new(Schreibausgang.Unveraendert, null, new Aenderungsmeldungen([]), ergebnis);
}
