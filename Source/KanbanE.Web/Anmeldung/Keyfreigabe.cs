namespace KanbanE.Web.Anmeldung;

internal static class Keyfreigabe
{
    public static bool GiltFuer(Endpoint? endpunkt) => endpunkt?.Metadata.GetMetadata<Markierung>() is not null;

    public static TBuilder AuchMitKey<TBuilder>(this TBuilder weg) where TBuilder : IEndpointConventionBuilder =>
        weg.WithMetadata(new Markierung());

    private sealed class Markierung;
}
