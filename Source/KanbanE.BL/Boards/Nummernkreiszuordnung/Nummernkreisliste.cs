using KanbanE.BL.Nummernkreise;

namespace KanbanE.BL.Boards.Nummernkreiszuordnung;

public enum Nummernkreislesen
{
    Gelesen,
    KeinRecht
}

public sealed record Nummernkreisliste(Nummernkreislesen Ausgang, IReadOnlyList<Nummernkreiszeile> Kreise);

// Ein globaler Kreis mit der Zahl seiner Boards und der gewünschten Seite davon; Boards der Seite stehen nach Titel, nie alle auf einmal.
public sealed record Nummernkreiszeile(string Praefix, long Letzte, int BoardZahl, IReadOnlyList<Kreisboard> Boards)
{
    public long Naechste => Letzte + 1;
}

public sealed record Kreisboard(string Slug, string Titel);
