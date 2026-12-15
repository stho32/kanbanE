using KanbanE.BL.Boards.Platzierung;
using KanbanE.BL.Boards.Spalten;

namespace KanbanE.BL.Aufgaben.Ziehen;

// Die Spalten des Zuges (B1617, ADR-0110 Festlegungen 2 und 4, PO #38 (c)): rein, ohne Datenbank. Namen gelten nach der einen Regel der Spalten (Spaltennamenpruefung.SindGleich),
// aufgelöst wird nur unter den aktiven Spalten des Boards des Slugs; entfernte Spalten zählen nie, auch nicht als „nächste“. Rückwärts ist erlaubt (Angriffsmatrix D6, E7).
internal static class Folgespalte
{
    public static Spaltenwahl Bestimme(IReadOnlyList<Spaltenzeile> spalten, string von, string? nach)
    {
        var aktive = spalten.Where(spalte => !spalte.Entfernt).OrderBy(spalte => spalte.Position).ToList();
        var vonSpalte = Finde(aktive, von);
        if (vonSpalte is null)
        {
            return new Spaltenwahl.Ungueltig();
        }

        if (nach is not null)
        {
            return BestimmeAusdruecklich(aktive, vonSpalte, nach);
        }

        var naechste = aktive.FirstOrDefault(spalte => spalte.Position > vonSpalte.Position);
        if (naechste is null)
        {
            return new Spaltenwahl.KeineFolge();
        }

        return Zug(vonSpalte, naechste);
    }

    private static Spaltenwahl BestimmeAusdruecklich(List<Spaltenzeile> aktive, Spaltenzeile vonSpalte, string nach)
    {
        var nachSpalte = Finde(aktive, nach);
        var istGleich = nachSpalte is not null && nachSpalte.Id == vonSpalte.Id;
        if (nachSpalte is null || istGleich)
        {
            return new Spaltenwahl.Ungueltig();
        }

        return Zug(vonSpalte, nachSpalte);
    }

    private static Spaltenzeile? Finde(List<Spaltenzeile> aktive, string name) =>
        aktive.FirstOrDefault(spalte => Spaltennamenpruefung.SindGleich(spalte.Name, name));

    private static Spaltenwahl.Gewaehlt Zug(Spaltenzeile von, Spaltenzeile nach) =>
        new(new Spaltenort(von.Id, von.Name), new Spaltenort(nach.Id, nach.Name));
}

internal abstract record Spaltenwahl
{
    private Spaltenwahl() { }

    public sealed record Gewaehlt(Spaltenort Von, Spaltenort Nach) : Spaltenwahl;
    public sealed record Ungueltig : Spaltenwahl;
    public sealed record KeineFolge : Spaltenwahl;
}
