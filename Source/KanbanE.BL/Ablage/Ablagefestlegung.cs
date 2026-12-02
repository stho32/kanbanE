namespace KanbanE.BL.Ablage;

public sealed record Ablagefestlegung(Ablageausgang Ausgang, string? Pfad = null, int? AblageId = null);

public enum Ablageausgang
{
    Festgelegt,
    RechtFehlt,
    Abgeschlossen,
    PfadUngueltig,
    NichtErlaubt,
    NichtVorhanden,
    KeinOrdner,
    NichtSchreibbar,
    Unveraendert,
    Ineinander,
    InzwischenGeaendert,
    ZuViele
}
