namespace KanbanE.BL.Boards.Ansicht;

// Hängt den Wartehinweis an die Karten einer gelesenen Seite oder eines Boards: die Kartenzeile selbst kennt ihn nicht, er kommt aus einer zweiten Anweisung je Seite.
internal static class Kartenwartemarken
{
    public static List<Guid> Karten(Spaltensichten spalten)
    {
        var karten = new List<Guid>();
        foreach (var spalte in spalten)
        {
            karten.AddRange(Karten(spalte.Seite));
        }

        return karten;
    }

    public static List<Guid> Karten(Kartenseite seite)
    {
        var karten = new List<Guid>(seite.Karten.Kartenanzahl);
        foreach (var karte in seite.Karten)
        {
            karten.Add(karte.Aufgabe);
        }

        return karten;
    }

    public static Spaltensichten Setze(Spaltensichten spalten, IReadOnlyDictionary<Guid, Wartehinweis> hinweise)
    {
        var gesetzte = new List<Spaltensicht>(spalten.Spaltenanzahl);
        foreach (var spalte in spalten)
        {
            gesetzte.Add(spalte with { Seite = Setze(spalte.Seite, hinweise) });
        }

        return new Spaltensichten(gesetzte);
    }

    public static Kartenseite Setze(Kartenseite seite, IReadOnlyDictionary<Guid, Wartehinweis> hinweise)
    {
        var karten = new List<Karte>(seite.Karten.Kartenanzahl);
        foreach (var karte in seite.Karten)
        {
            karten.Add(karte with { Wartet = hinweise.GetValueOrDefault(karte.Aufgabe) });
        }

        return seite with { Karten = new Karten(karten) };
    }
}
