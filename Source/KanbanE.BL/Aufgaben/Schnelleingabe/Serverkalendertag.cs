namespace KanbanE.BL.Aufgaben.Schnelleingabe;

// Der eine Ort für „heute“ der Schnelleingabe (PO #95 (1), ADR-0104 Entscheidung 4): der Kalendertag der lokalen Zone des Servers. Vorschau und Anlage fragen
// ihn je Anfrage genau einmal; I0141 (Tageszone der Instanz) tauscht nur diese Stelle. Der Name `Kalendertag` ist als strenger Parser vergeben.
internal sealed class Serverkalendertag(TimeProvider uhr)
{
    public DateOnly Heute() => DateOnly.FromDateTime(uhr.GetLocalNow().DateTime);
}
