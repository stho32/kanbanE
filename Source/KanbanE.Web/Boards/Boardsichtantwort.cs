using System.Collections.ObjectModel;
using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.Boards.Rechte;

namespace KanbanE.Web.Boards;

internal sealed class Boardsichtantwort
{
    private Boardsichtantwort(Boardsicht sicht, List<Spaltenantwort> spalten)
    {
        Slug = sicht.Slug;
        Titel = sicht.Titel;
        Recht = Rechtname(sicht.Recht);
        Spalten = spalten.AsReadOnly();
    }

    public string Slug { get; }
    public string Titel { get; }
    public string Recht { get; }
    public ReadOnlyCollection<Spaltenantwort> Spalten { get; }

    public static Boardsichtantwort Aus(Boardsicht sicht)
    {
        var spalten = new List<Spaltenantwort>(sicht.Spalten.Spaltenanzahl);
        foreach (var spalte in sicht.Spalten)
        {
            var seite = Kartenseitenantwort.Aus(spalte.Seite);
            spalten.Add(new Spaltenantwort(spalte.Id, spalte.Name, spalte.IstAbschluss, seite.Anzahl, seite.Karten, seite.Weiter));
        }

        return new Boardsichtantwort(sicht, spalten);
    }

    private static string Rechtname(Boardstufe stufe) => stufe switch
    {
        Boardstufe.Eingeladen => "eingeladen",
        Boardstufe.Bearbeiten => "bearbeiten",
        Boardstufe.Administrator => "administrator",
        _ => throw new ArgumentOutOfRangeException(nameof(stufe), stufe, "Unbekannte Stufe eines Board-Rechts.")
    };

    public sealed record Spaltenantwort(int Id, string Name, bool Abschluss, int Anzahl,
        ReadOnlyCollection<Kartenseitenantwort.Kartenantwort> Karten, string? Weiter);
}
