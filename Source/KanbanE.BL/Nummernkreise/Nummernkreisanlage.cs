namespace KanbanE.BL.Nummernkreise;

public enum Nummernkreisanlageausgang
{
    Angelegt,
    PraefixUngueltig,
    PraefixVergeben,
    KeinRecht
}

public sealed record Nummernkreisanlage(Nummernkreisanlageausgang Ausgang, GlobalerNummernkreis? Kreis);
