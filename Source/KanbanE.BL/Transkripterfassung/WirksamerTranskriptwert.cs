namespace KanbanE.BL.Transkripterfassung;

// Der für ein Board geltende Wert „Transkripte erfassen“, woher er kommt (R00098) und welche Vorgabe der Instanz in derselben Lesung stand (R00135, ADR-0087 Entscheidung 3):
// ist die Quelle die Vorgabe, ist der Wert gleich der Vorgabe.
public sealed record WirksamerTranskriptwert(bool Erfasst, Transkriptquelle Quelle, bool Vorgabe);

public enum Transkriptquelle
{
    Vorgabe,
    Board
}
