using KanbanE.BL.Boards.Archivierung;
using KanbanE.BL.Boards.Ansicht;

namespace KanbanE.BL.Boards.Uebersicht;

public abstract record Boarduebersichtergebnis
{
    public sealed record Gefunden(IReadOnlyList<Boarduebersichtszeile> Boards, bool Weiter, int Archivierte, Boarduebersichtsform Form) : Boarduebersichtergebnis;
    public sealed record FalscheLeseform(Leseformgrund Grund) : Boarduebersichtergebnis;
    public sealed record SitzungErforderlich : Boarduebersichtergebnis;
}

public sealed record Boarduebersichtszeile(string Slug, string Titel, string Rolle, bool UeberSuperadmin,
    int Karten, string Kennung, DateTimeOffset? ZuletztBenutztAm, DateTimeOffset? ArchiviertAm, ArchivierendePerson? ArchiviertVon);
