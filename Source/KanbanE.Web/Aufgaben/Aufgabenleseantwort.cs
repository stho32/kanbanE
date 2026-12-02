using System.Collections.ObjectModel;
using KanbanE.BL.Aufgaben.Lesen;

namespace KanbanE.Web.Aufgaben;

internal sealed record Aufgabenleseantwort(string Id, Nummernantwort? Nummer, string Titel, ReadOnlyCollection<Aufgabenleseantwort.Zustaendigenangabe> Zustaendige,
    ReadOnlyCollection<Aufgabenleseantwort.Boardangabe> Boards, ReadOnlyCollection<string> Ansichten, string Beschreibung, int Version, bool DarfBearbeiten)
{
    public static Aufgabenleseantwort Aus(Aufgabenbild bild)
    {
        var kopf = bild.Kopf;
        Nummernantwort? nummer = null;
        if (kopf is { Kreis: string kreis, Nummer: long zahl })
        {
            nummer = Nummernantwort.Aus(kreis, zahl);
        }

        return new Aufgabenleseantwort(kopf.Kennung.Text, nummer, kopf.Titel, ZustaendigeAus(bild.Zustaendige), BoardsAus(bild), AnsichtenAus(bild.Ansichten),
            kopf.Beschreibung, kopf.Version, bild.DarfBearbeiten);
    }

    private static ReadOnlyCollection<Zustaendigenangabe> ZustaendigeAus(Zustaendigenliste liste)
    {
        var zustaendige = new List<Zustaendigenangabe>(liste.Zustaendigenanzahl);
        foreach (var zustaendiger in liste)
        {
            zustaendige.Add(new Zustaendigenangabe(zustaendiger.Kuerzel, zustaendiger.Name));
        }

        return zustaendige.AsReadOnly();
    }

    private static ReadOnlyCollection<Boardangabe> BoardsAus(Aufgabenbild bild)
    {
        var boards = new List<Boardangabe>(bild.Boards.Platzanzahl);
        foreach (var platz in bild.Boards)
        {
            boards.Add(new Boardangabe(platz.Slug, platz.Boardtitel, new Spaltenangabe(platz.SpalteId, platz.Spaltenname)));
        }

        return boards.AsReadOnly();
    }

    private static ReadOnlyCollection<string> AnsichtenAus(Ansichtenliste liste)
    {
        var ansichten = new List<string>(liste.Ansichtenanzahl);
        foreach (var name in liste)
        {
            ansichten.Add(name);
        }

        return ansichten.AsReadOnly();
    }

    public sealed record Zustaendigenangabe(string Kuerzel, string Name);

    public sealed record Boardangabe(string Slug, string Titel, Spaltenangabe Spalte);

    public sealed record Spaltenangabe(int Id, string Name);
}
