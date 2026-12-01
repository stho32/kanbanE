using KanbanE.BL.Instanz;
using KanbanE.Web.Protokoll;
using KanbanE.Web.Zertifikate;

namespace KanbanE.Web.Einrichtung;

internal static class Einrichtungssperre
{
    private static readonly (string Methode, string Pfad)[] FreigegebeneWege =
    [
        ("GET", "/api/instanz"),
        ("GET", Stammzertifikatendpunkt.Pfad),
        ("GET", ApiBeschreibung.Seite),
        ("GET", ApiBeschreibung.Dokument),
        ("GET", ApiBeschreibung.Liste),
        ("POST", Einrichtungsendpunkt.Pfad)
    ];

    private static readonly (string Methode, string Pfad)[] FreigabenFuerAblage =
    [
        ("POST", "/api/sitzung"),
        ("DELETE", "/api/sitzung"),
        ("GET", "/api/wer"),
        ("POST", Ablageendpunkt.Pfad)
    ];

    public static void Setze(IApplicationBuilder app, Einrichtungsstand einrichtung)
    {
        app.Use(async (kontext, weiter) =>
        {
            var liegtUnterApi = kontext.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase);
            var istFreigegeben = IstFreigegeben(kontext.Request.Method, kontext.Request.Path);
            if (!liegtUnterApi || istFreigegeben)
            {
                await weiter(kontext);
                return;
            }

            var zustand = await einrichtung.LiesAsync(kontext.RequestAborted);
            if (zustand == Einrichtungsschritt.Abgeschlossen ||
                (zustand == Einrichtungsschritt.Ablage && InAblageschrittFreigegeben(kontext.Request.Method, kontext.Request.Path)))
            {
                await weiter(kontext);
                return;
            }

            kontext.Response.StatusCode = StatusCodes.Status409Conflict;
            var grund = zustand == Einrichtungsschritt.Offen ? "einrichtung.offen" : "einrichtung.ablage-fehlt";
            await kontext.Response.WriteAsJsonAsync(Abweisung.Merke(kontext, grund), kontext.RequestAborted);
        });
    }

    public static bool IstFreigegeben(string methode, PathString pfad) => Passt(FreigegebeneWege, methode, pfad);

    internal static bool InAblageschrittFreigegeben(string methode, PathString pfad) =>
        IstFreigegeben(methode, pfad) || Passt(FreigabenFuerAblage, methode, pfad);

    private static bool Passt(IEnumerable<(string Methode, string Pfad)> wege, string methode, PathString pfad)
    {
        return wege.Any(weg =>
            string.Equals(weg.Methode, methode, StringComparison.Ordinal)
            && pfad.Equals(new PathString(weg.Pfad), StringComparison.OrdinalIgnoreCase));
    }
}
