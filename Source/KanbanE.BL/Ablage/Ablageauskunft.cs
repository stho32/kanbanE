namespace KanbanE.BL.Ablage;

public sealed record Ablageauskunft(Ablagezeile Aktuelle, Ablagezustandsbild Zustand, Ablagezeilen Fruehere);

public sealed record Ablageabfrage(Ablageabfrageausgang Ausgang, Ablageauskunft? Auskunft = null);

public enum Ablageabfrageausgang
{
    Gelesen,
    RechtFehlt,
    NichtFestgelegt
}
