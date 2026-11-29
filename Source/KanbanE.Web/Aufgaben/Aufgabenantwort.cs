using System.Collections.ObjectModel;
using KanbanE.BL.Aufgaben;

namespace KanbanE.Web.Aufgaben;

internal sealed record Aufgabenantwort(Guid Id, Nummernantwort Nummer, string Titel, string Board, Aufgabenantwort.Spaltenangabe Spalte,
    ReadOnlyCollection<string> Zustaendige)
{
    public static Aufgabenantwort Aus(AngelegteAufgabe aufgabe)
    {
        var zustaendige = new List<string>(aufgabe.Zustaendige.Kuerzelanzahl);
        foreach (var kuerzel in aufgabe.Zustaendige)
        {
            zustaendige.Add(kuerzel);
        }

        return new Aufgabenantwort(aufgabe.Id, Nummernantwort.Aus(aufgabe.Kreis, aufgabe.Nummer), aufgabe.Titel, aufgabe.Board,
            new Spaltenangabe(aufgabe.SpalteId, aufgabe.Spaltenname), zustaendige.AsReadOnly());
    }

    public sealed record Spaltenangabe(int Id, string Name);
}
