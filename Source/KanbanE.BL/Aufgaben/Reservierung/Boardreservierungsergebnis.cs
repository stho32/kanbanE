using KanbanE.BL.Boards.Ansicht;

namespace KanbanE.BL.Aufgaben.Reservierung;

public abstract record Boardreservierungsergebnis
{
    private Boardreservierungsergebnis() { }

    public sealed record Gefunden(int BoardId, Reservierungsleseform Form, int Anzahl, IReadOnlyList<Boardreservierung> Zeilen, Reservierungscursor? Weiter,
        long GelieferteZeilen) : Boardreservierungsergebnis;

    public sealed record NichtGefunden : Boardreservierungsergebnis;

    public sealed record FalscheLeseform(Leseformgrund Grund) : Boardreservierungsergebnis;
}
