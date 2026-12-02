namespace KanbanE.Web.Anmeldung;

// Freigabe eines Weges unter der Passwortpflicht (ADR-0045): zu, bis gekennzeichnet — wie die Key-Freigabe.
internal static class Passwortpflicht
{
    public const string Fehlercode = "passwort.wechsel-erforderlich";

    public static bool GiltFuer(Endpoint? endpunkt) => endpunkt?.Metadata.GetMetadata<Markierung>() is not null;

    public static bool GiltFuer(IEnumerable<object> metadaten) => metadaten.OfType<Markierung>().Any();

    public static TBuilder AuchBeiPasswortpflicht<TBuilder>(this TBuilder weg) where TBuilder : IEndpointConventionBuilder =>
        weg.WithMetadata(new Markierung());

    private sealed class Markierung;
}
