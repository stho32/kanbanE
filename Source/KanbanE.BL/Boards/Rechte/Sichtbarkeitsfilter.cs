using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Rechte;

internal static class Sichtbarkeitsfilter
{
    public const string BoardBIstSichtbar = """
        (@IstSuperadmin = 1
            OR EXISTS
               (
                   SELECT 1
                     FROM dbo.BoardRecht sichtbar
                    WHERE sichtbar.BoardId = b.Id
                      AND sichtbar.BenutzerId = @BenutzerId
                      AND sichtbar.Stufe >= @Eingeladen
               ))
        """;

    public static Abfrageparameter[] Parameter(AngemeldeterBenutzer benutzer) =>
    [
        new("@BenutzerId", benutzer.Id),
        new("@IstSuperadmin", benutzer.IstSuperadmin),
        new("@Eingeladen", (byte)Boardstufe.Eingeladen)
    ];
}
