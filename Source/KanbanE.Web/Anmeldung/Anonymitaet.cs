namespace KanbanE.Web.Anmeldung;

internal sealed record Anonymitaet(string Art)
{
    public static readonly Anonymitaet Immer = new("immer");
    public static readonly Anonymitaet WaehrendDerEinrichtung = new("einrichtung");
    public static readonly Anonymitaet Keine = new("nein");

    public static Anonymitaet Des(Endpoint? endpunkt)
    {
        var gekennzeichnet = endpunkt?.Metadata.GetMetadata<Anonymitaet>();
        if (gekennzeichnet is null)
        {
            return Keine;
        }

        return gekennzeichnet;
    }
}

internal static class AnonymeWege
{
    public static TBuilder Anonym<TBuilder>(this TBuilder weg) where TBuilder : IEndpointConventionBuilder
    {
        return weg.WithMetadata(Anonymitaet.Immer);
    }

    public static TBuilder AnonymWaehrendDerEinrichtung<TBuilder>(this TBuilder weg) where TBuilder : IEndpointConventionBuilder
    {
        return weg.WithMetadata(Anonymitaet.WaehrendDerEinrichtung);
    }
}
