using KanbanE.Web.Anmeldung;
using Serilog;

namespace KanbanE.Web;

internal static class ApiWege
{
    private const string JedeMethode = "*";

    public static void Protokolliere(IEndpointRouteBuilder app)
    {
        var endpunkte = app.DataSources.SelectMany(quelle => quelle.Endpoints).OfType<RouteEndpoint>();
        foreach (var endpunkt in endpunkte)
        {
            var pfad = "/" + endpunkt.RoutePattern.RawText?.TrimStart('/');
            var liegtUnterApi = pfad.StartsWith("/api", StringComparison.OrdinalIgnoreCase);
            if (!liegtUnterApi)
            {
                continue;
            }

            var anonymitaet = Anonymitaet.Des(endpunkt);
            var zugangsgrenze = Zugangsgrenze(endpunkt, anonymitaet);
            var passwortpflicht = PasswortpflichtDes(endpunkt, anonymitaet);
            foreach (var methode in MethodenDes(endpunkt))
            {
                Log.Information("api.endpunkt methode={Methode} pfad={Pfad} anonym={Anonym} zugangsgrenze={Zugangsgrenze} passwortpflicht={Passwortpflicht}",
                    methode, pfad, anonymitaet.Art, zugangsgrenze, passwortpflicht);
            }
        }
    }

    private static string Zugangsgrenze(RouteEndpoint endpunkt, Anonymitaet anonymitaet)
    {
        var istAnonym = anonymitaet != Anonymitaet.Keine;
        var erlaubtKey = Keyfreigabe.GiltFuer(endpunkt);
        if (istAnonym && erlaubtKey)
        {
            throw new InvalidOperationException($"Widersprüchliche Zugangsgrenze: {endpunkt.DisplayName}");
        }
        if (istAnonym)
        {
            return "anonym";
        }
        if (erlaubtKey)
        {
            return "auch-key";
        }
        return "sitzung";
    }

    // Ein anonymer Weg kennt keinen Ausweis und damit keine Pflicht; frei unter der Pflicht ist nur, was gekennzeichnet ist.
    private static string PasswortpflichtDes(RouteEndpoint endpunkt, Anonymitaet anonymitaet)
    {
        var istImmerAnonym = anonymitaet == Anonymitaet.Immer;
        var istFrei = Passwortpflicht.GiltFuer(endpunkt);
        if (istImmerAnonym && istFrei)
        {
            throw new InvalidOperationException($"Widersprüchliche Freigabe unter der Passwortpflicht: {endpunkt.DisplayName}");
        }
        if (istImmerAnonym)
        {
            return "anonym";
        }
        if (istFrei)
        {
            return "frei";
        }
        return "gesperrt";
    }

    private static IReadOnlyList<string> MethodenDes(RouteEndpoint endpunkt)
    {
        var methoden = endpunkt.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods;
        var giltFuerJedeMethode = methoden is null || methoden.Count == 0;
        if (giltFuerJedeMethode)
        {
            return [JedeMethode];
        }

        return methoden!.ToList();
    }
}
