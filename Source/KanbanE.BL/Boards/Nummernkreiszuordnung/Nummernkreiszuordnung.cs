using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Boards.Nummernkreiszuordnung;

public enum Kreiszuordnungsausgang
{
    Gesetzt,
    Unveraendert,
    BoardUnbekannt,
    KreisUnbekannt,
    KeinRecht
}

public sealed record Nummernkreiszuordnung(Kreiszuordnungsausgang Ausgang, Nummernkreissicht? Kreis);
