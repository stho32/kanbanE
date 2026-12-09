using KanbanE.BL.Benutzer;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Boards.Rechte;

internal static class Sichtbarkeitsfilter
{
    public static readonly string QuelleFuerSuperadmin = $$"""
          FROM dbo.Board b
         WHERE {{Boardzustand.Aktiv("b")}}
        """;

    public static readonly string QuelleMitBoardrecht = $$"""
          FROM dbo.BoardRecht r
          JOIN dbo.Board b ON b.Id = r.BoardId
         WHERE {{Boardzustand.Aktiv("b")}}
           AND r.BenutzerId = @BenutzerId
           AND r.Stufe >= @Eingeladen
        """;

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

    public static readonly string QuelleArchivierteVerwaltbar = $$"""
          FROM dbo.Board b
         WHERE {{Boardzustand.Archiviert("b")}}
           AND {{ArchiviertBIstVerwaltbar}}
        """;

    private const string ArchiviertBIstVerwaltbar = """
        (@IstSuperadmin = 1
            OR EXISTS
               (
                   SELECT 1
                     FROM dbo.BoardRecht verwaltbar
                    WHERE verwaltbar.BoardId = b.Id
                      AND verwaltbar.BenutzerId = @BenutzerId
                      AND verwaltbar.Stufe = @Administrator
               ))
        """;

    public static Abfrageparameter[] ArchivierteParameter(AngemeldeterBenutzer benutzer) =>
    [
        new("@BenutzerId", benutzer.Id),
        new("@IstSuperadmin", benutzer.IstSuperadmin),
        new("@Administrator", (byte)Boardstufe.Administrator)
    ];

    public static Abfrageparameter[] Parameter(AngemeldeterBenutzer benutzer) =>
    [
        new("@BenutzerId", benutzer.Id),
        new("@IstSuperadmin", benutzer.IstSuperadmin),
        new("@Eingeladen", (byte)Boardstufe.Eingeladen)
    ];
}
