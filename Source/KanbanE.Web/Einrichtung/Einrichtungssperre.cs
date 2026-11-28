using KanbanE.BL.Benutzer;
using KanbanE.Web.Protokoll;

namespace KanbanE.Web.Einrichtung;

internal static class Einrichtungssperre
{
    private static readonly (string Methode, string Pfad)[] FreigegebeneWege =
    [
        ("GET", "/api/instanz"),
        ("GET", "/api"),
        ("GET", "/api/openapi.json"),
        ("GET", "/api/endpunkte"),
        ("POST", Einrichtungsendpunkt.Pfad)
    ];

    public static void Setze(IApplicationBuilder app, BL.Benutzer.Einrichtung einrichtung)
    {
        app.Use(async (kontext, weiter) =>
        {
            var liegtUnterApi = kontext.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase);
            var istFreigegeben = IstFreigegeben(kontext.Request);
            if (!liegtUnterApi || istFreigegeben)
            {
                await weiter(kontext);
                return;
            }

            var zustand = await einrichtung.ZustandAsync(kontext.RequestAborted);
            if (zustand == Einrichtungszustand.Abgeschlossen)
            {
                await weiter(kontext);
                return;
            }

            kontext.Response.StatusCode = StatusCodes.Status409Conflict;
            await kontext.Response.WriteAsJsonAsync(Abweisung.Merke(kontext, "einrichtung.offen"), kontext.RequestAborted);
        });
    }

    private static bool IstFreigegeben(HttpRequest anfrage)
    {
        return FreigegebeneWege.Any(weg =>
            string.Equals(weg.Methode, anfrage.Method, StringComparison.Ordinal)
            && anfrage.Path.Equals(new PathString(weg.Pfad), StringComparison.OrdinalIgnoreCase));
    }
}
