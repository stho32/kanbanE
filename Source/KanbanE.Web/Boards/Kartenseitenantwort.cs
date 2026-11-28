using System.Collections.ObjectModel;
using KanbanE.BL.Boards.Ansicht;

namespace KanbanE.Web.Boards;

internal sealed record Kartenseitenantwort(int Anzahl, ReadOnlyCollection<Kartenseitenantwort.Kartenantwort> Karten, string? Weiter)
{
    public static Kartenseitenantwort Aus(Kartenseite seite)
    {
        var karten = new List<Kartenantwort>(seite.Karten.Kartenanzahl);
        foreach (var karte in seite.Karten)
        {
            karten.Add(new Kartenantwort(karte.Aufgabe));
        }

        string? weiter = null;
        if (seite.Weiter is not null)
        {
            weiter = seite.Weiter.AlsText();
        }

        return new Kartenseitenantwort(seite.Anzahl, karten.AsReadOnly(), weiter);
    }

    public sealed record Kartenantwort(Guid Aufgabe);
}
