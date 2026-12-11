namespace KanbanE.BL.Ereignisse.Nachtragen;

public abstract record Nachtragsergebnis
{
    public sealed record Entschieden(Zeitangabe Zeitangabe) : Nachtragsergebnis;
    public sealed record OhneRecht : Nachtragsergebnis;
    public sealed record Zukunft : Nachtragsergebnis;
    public sealed record ZuFrueh : Nachtragsergebnis;
}
