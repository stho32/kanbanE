namespace KanbanE.BL.Benutzer.Bremse;

public sealed record Bremsentscheid(TimeSpan? Wartezeit, Buchung? Buchung)
{
    public bool IstGesperrt => Wartezeit is not null;

    public static Bremsentscheid Gesperrt(TimeSpan rest)
    {
        return new Bremsentscheid(rest, null);
    }

    public static Bremsentscheid Gebucht(Buchung buchung)
    {
        return new Bremsentscheid(null, buchung);
    }
}
