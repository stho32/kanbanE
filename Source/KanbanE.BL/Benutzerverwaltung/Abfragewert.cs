namespace KanbanE.BL.Benutzerverwaltung;

public sealed record Abfragewert(string? Text, bool KommtMehrfach)
{
    public static Abfragewert Aus(IReadOnlyList<string?> werte)
    {
        var kommtMehrfach = werte.Count > 1;
        if (kommtMehrfach)
        {
            return new Abfragewert(null, true);
        }

        var fehlt = werte.Count == 0;
        if (fehlt)
        {
            return new Abfragewert(null, false);
        }

        return new Abfragewert(werte[0], false);
    }
}
