using KanbanE.BL.Aufgaben.Kommentare;

namespace KanbanE.Web.Aufgaben;

internal sealed record Kommentarantwort(long Id, string Text, Kommentarantwort.Personenangabe Person, DateTimeOffset Zeitpunkt,
    Kommentarantwort.Personenangabe? Ueber)
{
    public static Kommentarantwort Aus(Kommentar kommentar)
    {
        Personenangabe? ueber = null;
        if (kommentar.Ueber is { } eigentuemer)
        {
            ueber = new Personenangabe(eigentuemer.Kuerzel, eigentuemer.Name);
        }

        return new Kommentarantwort(kommentar.Id, kommentar.Text, new Personenangabe(kommentar.Person.Kuerzel, kommentar.Person.Name),
            kommentar.Zeitpunkt, ueber);
    }

    public sealed record Personenangabe(string Kuerzel, string Name);
}
