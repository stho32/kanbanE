namespace KanbanE.BL.Ablage;

public sealed record Ablagefestlegung(Ablageausgang Ausgang, string? Pfad = null);

public enum Ablageausgang
{
    Festgelegt,
    RechtFehlt,
    Abgeschlossen,
    PfadUngueltig,
    NichtErlaubt,
    NichtVorhanden,
    KeinOrdner,
    NichtSchreibbar
}
