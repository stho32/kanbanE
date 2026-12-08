namespace KanbanE.Web.Anmeldung;

// Sitzung ist die Vorgabe; ein Weg nimmt einen Key nur an, wenn alle drei Bedingungen gelten (ADR-0064, A00111):
// 1. Er arbeitet an Fachdaten, über die ein Boardrecht oder „jeder Angemeldete“ entscheidet (Boards, Aufgaben, Personen, Anwendungen, Transkripte)
//    — nicht an der Instanz, nicht am Ausweis.
// 2. Ein Agent braucht ihn für die Arbeit an Karten oder zum Nachschlagen von Personen und Anwendungen.
// 3. Der größte Schaden eines gestohlenen Keys bleibt, was der Meister dem Key mit seinen Boardrechten erlaubt hat: der Weg ändert weder Ausweis
//    noch Rechte noch Instanz.
// Nur Sitzung bleiben Ausweis, `benutzt`, Rechte, Instanzverwaltung und die Pflege der Menschen. Die feste Liste im Abtasttest ist die Durchsetzung.
internal static class Keyfreigabe
{
    public static bool GiltFuer(Endpoint? endpunkt) => GiltFuer(endpunkt?.Metadata ?? []);

    public static bool GiltFuer(IEnumerable<object> metadaten) => metadaten.OfType<Markierung>().Any();

    public static TBuilder AuchMitKey<TBuilder>(this TBuilder weg) where TBuilder : IEndpointConventionBuilder =>
        weg.WithMetadata(new Markierung());

    private sealed class Markierung;
}
