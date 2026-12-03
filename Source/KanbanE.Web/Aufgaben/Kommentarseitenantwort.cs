using System.Collections.ObjectModel;
using System.Text.Json.Serialization;
using KanbanE.BL.Aufgaben.Kommentare;

namespace KanbanE.Web.Aufgaben;

// frueher fehlt auf der ältesten Seite.
internal sealed record Kommentarseitenantwort(int Anzahl, ReadOnlyCollection<Kommentarantwort> Kommentare,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] long? Frueher)
{
    public static Kommentarseitenantwort Aus(Kommentarseite seite)
    {
        var kommentare = new List<Kommentarantwort>(seite.Kommentare.Kommentaranzahl);
        foreach (var kommentar in seite.Kommentare)
        {
            kommentare.Add(Kommentarantwort.Aus(kommentar));
        }

        return new Kommentarseitenantwort(seite.Anzahl, kommentare.AsReadOnly(), seite.Frueher);
    }
}
