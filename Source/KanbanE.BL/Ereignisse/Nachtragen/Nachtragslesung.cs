namespace KanbanE.BL.Ereignisse.Nachtragen;

public abstract record Nachtragslesung
{
    public sealed record KeinWunsch : Nachtragslesung;
    public sealed record Gelesen(Nachtragswunsch Wunsch) : Nachtragslesung;
    public sealed record Ungueltig : Nachtragslesung;
}
