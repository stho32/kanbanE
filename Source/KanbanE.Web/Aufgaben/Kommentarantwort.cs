using KanbanE.BL.Aufgaben.Kommentare;

namespace KanbanE.Web.Aufgaben;

internal sealed record Kommentarantwort(long Id, string Text, Kommentarantwort.Personenangabe Person, DateTimeOffset Zeitpunkt)
{
    public static Kommentarantwort Aus(Kommentar kommentar) =>
        new(kommentar.Id, kommentar.Text, new Personenangabe(kommentar.Person.Kuerzel, kommentar.Person.Name), kommentar.Zeitpunkt);

    public sealed record Personenangabe(string Kuerzel, string Name);
}
