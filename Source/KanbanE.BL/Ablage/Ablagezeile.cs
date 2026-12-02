namespace KanbanE.BL.Ablage;

public sealed record Ablagezeile(int Id, string Pfad, DateTimeOffset FestgelegtAm, Ablagefestleger FestgelegtVon, DateTimeOffset? AbgeloestAm)
{
    public bool IstAktuell => AbgeloestAm is null;
}

public sealed record Ablagefestleger(int Id, string Kuerzel);
