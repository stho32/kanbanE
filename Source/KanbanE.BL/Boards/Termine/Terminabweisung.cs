namespace KanbanE.BL.Boards.Termine;

// Die Abbildung der Wertprüfung auf das Ergebnis der Handlung: ein fehlender Wert ist ein Fehler der Form, ein unzulässiger Wert trägt seinen Fehlercode.
internal static class Terminabweisung
{
    internal static Terminergebnis Von(int boardId, Termineingabeergebnis geprueft) => geprueft switch
    {
        Termineingabeergebnis.Fehlt => new Terminergebnis.AngabeFehlt(boardId),
        Termineingabeergebnis.Abgewiesen abgewiesen => new Terminergebnis.WertAbgewiesen(boardId, abgewiesen.Fehlercode),
        _ => throw new InvalidOperationException("Die Wertprüfung der Termine hat ein unbekanntes Ergebnis.")
    };
}
