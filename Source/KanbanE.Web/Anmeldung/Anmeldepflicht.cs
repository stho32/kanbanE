using KanbanE.BL.Benutzer;
using KanbanE.Web.Protokoll;

namespace KanbanE.Web.Anmeldung;

internal static class Anmeldepflicht
{
    private const string Schluessel = "kanbanE.angemeldeter-benutzer";

    public static void Setze(IApplicationBuilder app, BL.Benutzer.Einrichtung einrichtung, Sitzung sitzung)
    {
        app.Use(async (kontext, weiter) =>
        {
            var liegtUnterApi = kontext.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase);
            if (!liegtUnterApi)
            {
                await weiter(kontext);
                return;
            }

            kontext.Response.Headers.CacheControl = "no-store";
            var istAnonym = await IstAnonymAsync(Anonymitaet.Des(kontext.GetEndpoint()), einrichtung, kontext.RequestAborted);
            if (istAnonym)
            {
                await weiter(kontext);
                return;
            }

            var benutzer = await LoeseSitzungAufAsync(kontext.Request, sitzung, kontext.RequestAborted);
            if (benutzer is null)
            {
                kontext.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await kontext.Response.WriteAsJsonAsync(Abweisung.Merke(kontext, "anmeldung.erforderlich"), kontext.RequestAborted);
                return;
            }

            kontext.Items[Schluessel] = benutzer;
            await weiter(kontext);
        });
    }

    public static AngemeldeterBenutzer BenutzerAus(HttpContext kontext)
    {
        var istAngemeldet = kontext.Items.TryGetValue(Schluessel, out var benutzer) && benutzer is AngemeldeterBenutzer;
        if (!istAngemeldet)
        {
            throw new InvalidOperationException("Der Weg ist anonym gekennzeichnet und hat keinen angemeldeten Benutzer.");
        }

        return (AngemeldeterBenutzer)benutzer!;
    }

    private static async Task<bool> IstAnonymAsync(Anonymitaet anonymitaet, BL.Benutzer.Einrichtung einrichtung, CancellationToken ct)
    {
        var istImmerAnonym = anonymitaet == Anonymitaet.Immer;
        if (istImmerAnonym)
        {
            return true;
        }

        var istNurWaehrendDerEinrichtungAnonym = anonymitaet == Anonymitaet.WaehrendDerEinrichtung;
        if (!istNurWaehrendDerEinrichtungAnonym)
        {
            return false;
        }

        return await einrichtung.ZustandAsync(ct) == Einrichtungszustand.Offen;
    }

    private static async Task<AngemeldeterBenutzer?> LoeseSitzungAufAsync(HttpRequest anfrage, Sitzung sitzung, CancellationToken ct)
    {
        var wert = Sitzungscookie.Lies(anfrage);
        if (wert is null)
        {
            return null;
        }

        return await sitzung.AufloesenAsync(wert, ct);
    }
}
