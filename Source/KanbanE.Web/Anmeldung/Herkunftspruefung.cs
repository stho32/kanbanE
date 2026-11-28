namespace KanbanE.Web.Anmeldung;

internal static class Herkunftspruefung
{
    public static void Setze(IApplicationBuilder app)
    {
        app.Use(async (kontext, weiter) =>
        {
            var istSchreibendMitSitzungVonFremderHerkunft = IstSchreibendMitSitzungVonFremderHerkunft(kontext.Request);
            if (istSchreibendMitSitzungVonFremderHerkunft)
            {
                kontext.Response.StatusCode = StatusCodes.Status403Forbidden;
                await kontext.Response.WriteAsJsonAsync(new Fehlerantwort("herkunft.fremd"), kontext.RequestAborted);
                return;
            }

            await weiter(kontext);
        });
    }

    private static bool IstSchreibendMitSitzungVonFremderHerkunft(HttpRequest anfrage)
    {
        var istLesend = HttpMethods.IsGet(anfrage.Method) || HttpMethods.IsHead(anfrage.Method) || HttpMethods.IsOptions(anfrage.Method);
        var traegtSitzung = Sitzungscookie.Lies(anfrage) is not null;
        var herkunft = anfrage.Headers.Origin.ToString();
        var nenntHerkunft = herkunft.Length > 0;
        var eigeneHerkunft = $"{anfrage.Scheme}://{anfrage.Host}";
        var istFremd = nenntHerkunft && !string.Equals(herkunft, eigeneHerkunft, StringComparison.OrdinalIgnoreCase);
        return !istLesend && traegtSitzung && istFremd;
    }
}
