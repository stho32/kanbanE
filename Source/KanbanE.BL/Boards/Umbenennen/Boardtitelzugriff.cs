namespace KanbanE.BL.Boards.Umbenennen;

public abstract record Boardtitelzugriff
{
    private Boardtitelzugriff() { }

    public sealed record Erlaubt : Boardtitelzugriff
    {
        internal Erlaubt(int boardId, string slug)
        {
            BoardId = boardId;
            Slug = slug;
        }

        public int BoardId { get; }
        internal string Slug { get; }
    }

    public sealed record KeinRecht(int BoardId) : Boardtitelzugriff;
    public sealed record BoardUnbekannt : Boardtitelzugriff;
}
