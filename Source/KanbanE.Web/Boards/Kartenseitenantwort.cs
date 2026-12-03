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
            karten.Add(Kartenantwort.Aus(karte));
        }

        string? weiter = null;
        if (seite.Weiter is not null)
        {
            weiter = seite.Weiter.AlsText();
        }

        return new Kartenseitenantwort(seite.Anzahl, karten.AsReadOnly(), weiter);
    }

    public sealed record Kartenantwort(Guid Aufgabe, Nummernantwort? Nummer, string Titel, ReadOnlyCollection<string> Zustaendige,
        ReadOnlyCollection<string> Signale)
    {
        public static Kartenantwort Aus(Karte karte)
        {
            Nummernantwort? nummer = null;
            if (karte.Nummer is not null)
            {
                nummer = Nummernantwort.Aus(karte.Nummer.Kreis, karte.Nummer.Nummer);
            }

            var zustaendige = new List<string>(karte.Zustaendige.Kuerzelanzahl);
            foreach (var kuerzel in karte.Zustaendige)
            {
                zustaendige.Add(kuerzel);
            }

            var signale = new List<string>(karte.Signale.Signalanzahl);
            foreach (var schluessel in karte.Signale)
            {
                signale.Add(schluessel);
            }

            return new Kartenantwort(karte.Aufgabe, nummer, karte.Titel, zustaendige.AsReadOnly(), signale.AsReadOnly());
        }
    }
}
