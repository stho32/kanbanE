namespace KanbanE.BL.Personen.Verzeichnis;

public sealed record Lesewert(string? Text, bool KommtMehrfach)
{
    public static Lesewert Aus(IReadOnlyList<string?> werte)
    {
        var kommtMehrfach = werte.Count > 1;
        if (kommtMehrfach)
        {
            return new Lesewert(null, true);
        }

        var fehlt = werte.Count == 0;
        if (fehlt)
        {
            return new Lesewert(null, false);
        }

        return new Lesewert(werte[0], false);
    }
}
