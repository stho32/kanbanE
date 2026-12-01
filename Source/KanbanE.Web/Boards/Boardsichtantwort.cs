using System.Collections.ObjectModel;
using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Klassenvorgabe;

namespace KanbanE.Web.Boards;

internal sealed class Boardsichtantwort
{
    private Boardsichtantwort(Boardsicht sicht, List<Spaltenantwort> spalten, Klasse[] klassen)
    {
        Slug = sicht.Slug;
        Titel = sicht.Titel;
        Recht = Rechtname(sicht.Recht);
        Spalten = spalten.AsReadOnly();
        Klassen = Array.AsReadOnly(klassen);
    }

    public string Slug { get; }
    public string Titel { get; }
    public string Recht { get; }
    public ReadOnlyCollection<Spaltenantwort> Spalten { get; }
    public ReadOnlyCollection<Klasse> Klassen { get; }

    public static Boardsichtantwort Aus(Boardsicht sicht, Klassenliste klassen)
    {
        var spalten = new List<Spaltenantwort>(sicht.Spalten.Spaltenanzahl);
        foreach (var spalte in sicht.Spalten)
        {
            var seite = Kartenseitenantwort.Aus(spalte.Seite);
            spalten.Add(new Spaltenantwort(spalte.Id, spalte.Name, spalte.IstAbschluss, seite.Anzahl, seite.Karten, seite.Weiter));
        }

        return new Boardsichtantwort(sicht, spalten, [.. klassen]);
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
