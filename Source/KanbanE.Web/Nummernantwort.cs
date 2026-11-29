namespace KanbanE.Web;

internal sealed record Nummernantwort(string Kreis, long Nummer, string Anzeige)
{
    public static Nummernantwort Aus(string kreis, long nummer) => new(kreis, nummer, $"{kreis}#{nummer}");
}
