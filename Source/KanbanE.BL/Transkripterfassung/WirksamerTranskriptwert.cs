namespace KanbanE.BL.Transkripterfassung;

// Der für ein Board geltende Wert „Transkripte erfassen“ und woher er kommt (R00098).
public sealed record WirksamerTranskriptwert(bool Erfasst, Transkriptquelle Quelle);

public enum Transkriptquelle
{
    Vorgabe,
    Board
}
