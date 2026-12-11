namespace KanbanE.BL.Ereignisse.Nachtragen;

// Was die Historie schreibt: der fachliche Zeitpunkt, die wahre Schreibzeit und ob er nachgetragen ist (ADR-0074).
public sealed record Zeitangabe(DateTimeOffset Zeitpunkt, DateTimeOffset GeschriebenAm, bool Nachgetragen)
{
    public static Zeitangabe Jetzt(DateTimeOffset geschriebenAm) => new(geschriebenAm, geschriebenAm, false);
}
