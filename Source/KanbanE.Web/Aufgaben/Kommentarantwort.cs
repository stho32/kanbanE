using KanbanE.BL.Aufgaben.Kommentare;

namespace KanbanE.Web.Aufgaben;

// Zeitpunkt ist der fachliche Zeitpunkt, GeschriebenAm die wahre Schreibzeit des Servers, Nachgetragen sagt, ob beide auseinanderliegen dürfen (ADR-0080
// Festlegung 9); ohne Nachtrag sind Zeitpunkt und GeschriebenAm gleich.
internal sealed record Kommentarantwort(long Id, string Text, Kommentarantwort.Personenangabe Person, DateTimeOffset Zeitpunkt, DateTimeOffset GeschriebenAm,
    bool Nachgetragen, Kommentarantwort.Personenangabe? Ueber)
{
    public static Kommentarantwort Aus(Kommentar kommentar)
    {
        Personenangabe? ueber = null;
        if (kommentar.Ueber is { } eigentuemer)
        {
            ueber = new Personenangabe(eigentuemer.Kuerzel, eigentuemer.Name);
        }

        return new Kommentarantwort(kommentar.Id, kommentar.Text, new Personenangabe(kommentar.Person.Kuerzel, kommentar.Person.Name),
            kommentar.Zeit.Zeitpunkt, kommentar.Zeit.GeschriebenAm, kommentar.Zeit.Nachgetragen, ueber);
    }

    public sealed record Personenangabe(string Kuerzel, string Name);
}
