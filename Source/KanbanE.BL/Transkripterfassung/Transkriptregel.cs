namespace KanbanE.BL.Transkripterfassung;

// Die einzige Stelle der Regel „Board-Wert vor Vorgabe“ (ADR-0059): wer wissen will, ob für ein Board erfasst wird, fragt hier und nirgends sonst.
public static class Transkriptregel
{
    public static WirksamerTranskriptwert Wirksam(bool vorgabe, bool? boardwert)
    {
        if (boardwert is { } eigener)
        {
            return new WirksamerTranskriptwert(eigener, Transkriptquelle.Board, vorgabe);
        }

        return new WirksamerTranskriptwert(vorgabe, Transkriptquelle.Vorgabe, vorgabe);
    }
}
