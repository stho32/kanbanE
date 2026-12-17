using KanbanE.BL.Reservierungen;
using System.Collections.ObjectModel;
using System.Text.Json.Serialization;
using KanbanE.BL.Aufgaben.Lesen;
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
        ReadOnlyCollection<string> Signale, string? Klasse, ReadOnlyCollection<string> Labels, DateOnly? Faellig,
        ReadOnlyCollection<Herkunftsangabe> Herkunft, Kartenfortschritt? Fortschritt,
        Reservierungsbild? Reservierung,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Wartehinweis? Wartet = null)
    {
        public static Kartenantwort Aus(Karte karte)
        {
            Nummernantwort? nummer = null;
            if (karte.Nummer is not null)
            {
                nummer = Nummernantwort.Aus(karte.Nummer);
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

            var labels = new List<string>(karte.Labels.Labelanzahl);
            foreach (var label in karte.Labels)
            {
                labels.Add(label);
            }

            var herkunft = new List<Herkunftsangabe>(karte.Herkunft.Herkunftsanzahl);
            foreach (var eintrag in karte.Herkunft)
            {
                herkunft.Add(new Herkunftsangabe(eintrag.Kuerzel, eintrag.Verweis));
            }

            return new Kartenantwort(karte.Aufgabe, nummer, karte.Titel, zustaendige.AsReadOnly(), signale.AsReadOnly(),
                karte.Klasse, labels.AsReadOnly(), karte.Faellig, herkunft.AsReadOnly(), karte.Fortschritt, karte.Reservierung, karte.Wartet);
        }
    }

    public sealed record Herkunftsangabe(string Anwendung, string Verweis);
}
