using System.Collections.ObjectModel;
using System.Text.Json.Serialization;
using KanbanE.BL.Boards.Archivierung;
using KanbanE.BL.Boards.Uebersicht;

namespace KanbanE.Web.Boards;

internal sealed record Uebersichtsantwort(ReadOnlyCollection<Uebersichtsantwort.Eintrag> Boards, bool Weiter, int Archivierte)
{
    public sealed record Eintrag(string Slug, string Titel, string Rolle, bool UeberSuperadmin, int Karten, string Kennung,
        DateTimeOffset? ZuletztBenutztAm,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DateTimeOffset? ArchiviertAm = null,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ArchivierendePerson? ArchiviertVon = null);

    public static Uebersichtsantwort Aus(Boarduebersichtergebnis.Gefunden seite)
    {
        var boards = seite.Boards.Select(b => new Eintrag(b.Slug, b.Titel, b.Rolle, b.UeberSuperadmin, b.Karten,
            b.Kennung, b.ZuletztBenutztAm, b.ArchiviertAm, b.ArchiviertVon)).ToList();
        return new(boards.AsReadOnly(), seite.Weiter, seite.Archivierte);
    }
}
