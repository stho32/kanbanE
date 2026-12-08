using System.Collections.ObjectModel;
using KanbanE.BL.Boards;
using KanbanE.BL.Nummernkreise;
using KanbanE.Web.Nummernkreise;

namespace KanbanE.Web.Boards;

internal sealed class Boardantwort
{
    private Boardantwort(string slug, string titel, List<Spaltenantwort> spalten, Kreisantwort nummernkreis)
    {
        Slug = slug;
        Titel = titel;
        Spalten = spalten.AsReadOnly();
        Nummernkreis = nummernkreis;
    }

    public string Slug { get; }
    public string Titel { get; }
    public ReadOnlyCollection<Spaltenantwort> Spalten { get; }
    public Kreisantwort Nummernkreis { get; }
    public string Recht => "administrator";

    public static Boardantwort Aus(Board board)
    {
        var spalten = new List<Spaltenantwort>(board.Spalten.Spaltenanzahl);
        int? abschlussId = null;
        var hatSpalten = board.Spalten.Spaltenanzahl > 0;
        if (hatSpalten)
        {
            abschlussId = board.Spalten.Abschlussspalte.Id;
        }
        foreach (var spalte in board.Spalten)
        {
            spalten.Add(new Spaltenantwort(spalte.Id, spalte.Name, spalte.Id == abschlussId));
        }

        var kreis = Kreisantwort.Aus(new Nummernkreissicht(Nummernkreisart.Eigen, board.Nummernkreis.Kennung, board.Nummernkreis.Naechste));
        return new Boardantwort(board.Slug, board.Titel, spalten, kreis);
    }

    public sealed record Spaltenantwort(int Id, string Name, bool Abschluss);
}
