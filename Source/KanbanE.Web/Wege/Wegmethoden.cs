using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.AspNetCore.Routing.Template;

namespace KanbanE.Web.Wege;

// Die Methoden der Wege unter /api, deren Pfadmuster einen Pfad treffen. Der Treffer folgt dem Routing: derselbe Pfad
// (Request.Path, nie der Rohpfad), Groß-/Kleinschreibung und Einschränkungen wie {id:int} aus den Mustern der Routentabelle.
// Die Tabelle wird beim ersten Aufruf einmal gelesen; die Auskunft greift nie auf Daten zu.
internal sealed class Wegmethoden
{
    private readonly IEndpointRouteBuilder _app;
    private readonly Lazy<IReadOnlyList<Pfadmuster>> _muster;

    public Wegmethoden(IEndpointRouteBuilder app)
    {
        _app = app;
        _muster = new Lazy<IReadOnlyList<Pfadmuster>>(LiesDieRoutentabelle);
    }

    public IReadOnlyList<string> DesPfads(HttpContext kontext)
    {
        var pfad = kontext.Request.Path;
        var treffer = _muster.Value.Where(muster => muster.Trifft(pfad, kontext));
        return treffer.SelectMany(muster => muster.Methoden).ToList();
    }

    private IReadOnlyList<Pfadmuster> LiesDieRoutentabelle()
    {
        var richtlinien = _app.ServiceProvider.GetRequiredService<ParameterPolicyFactory>();
        var endpunkte = _app.DataSources.SelectMany(quelle => quelle.Endpoints).OfType<RouteEndpoint>();
        return endpunkte.Where(IstWegUnterApi).Select(endpunkt => Pfadmuster.Baue(endpunkt, richtlinien)).ToList();
    }

    private static bool IstWegUnterApi(RouteEndpoint endpunkt)
    {
        var pfad = "/" + endpunkt.RoutePattern.RawText?.TrimStart('/');
        var liegtUnterApi = pfad.StartsWith("/api", StringComparison.OrdinalIgnoreCase);
        var methoden = endpunkt.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods;
        var hatEigeneMethoden = methoden is { Count: > 0 };
        return liegtUnterApi && hatEigeneMethoden;
    }

    private sealed class Pfadmuster(TemplateMatcher vergleich, IReadOnlyList<Einschraenkung> einschraenkungen, IReadOnlyList<string> methoden)
    {
        public IReadOnlyList<string> Methoden { get; } = methoden;

        public static Pfadmuster Baue(RouteEndpoint endpunkt, ParameterPolicyFactory richtlinien)
        {
            var vergleich = new TemplateMatcher(new RouteTemplate(endpunkt.RoutePattern), new RouteValueDictionary());
            var einschraenkungen = new List<Einschraenkung>();
            foreach (var parameter in endpunkt.RoutePattern.Parameters)
            {
                foreach (var verweis in parameter.ParameterPolicies)
                {
                    var pruefung = richtlinien.Create(parameter, verweis) as IRouteConstraint;
                    if (pruefung is not null)
                    {
                        einschraenkungen.Add(new Einschraenkung(parameter.Name, pruefung));
                    }
                }
            }

            var methoden = endpunkt.Metadata.GetMetadata<IHttpMethodMetadata>()!.HttpMethods.ToList();
            return new Pfadmuster(vergleich, einschraenkungen, methoden);
        }

        public bool Trifft(PathString pfad, HttpContext kontext)
        {
            var werte = new RouteValueDictionary();
            var passt = vergleich.TryMatch(pfad, werte);
            if (!passt)
            {
                return false;
            }

            return einschraenkungen.All(einschraenkung => einschraenkung.Erfuellt(kontext, werte));
        }
    }

    private sealed record Einschraenkung(string Parametername, IRouteConstraint Pruefung)
    {
        public bool Erfuellt(HttpContext kontext, RouteValueDictionary werte) =>
            Pruefung.Match(kontext, null, Parametername, werte, RouteDirection.IncomingRequest);
    }
}
