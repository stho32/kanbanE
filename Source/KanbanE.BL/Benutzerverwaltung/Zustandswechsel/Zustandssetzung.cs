using KanbanE.BL.Personen;
using KanbanE.BL.Personen.Zustand;

namespace KanbanE.BL.Benutzerverwaltung.Zustandswechsel;

// Gesetzt und Unveraendert tragen die Person im Zustand nach dem Aufruf; Unveraendert schreibt nichts und hängt kein Ereignis an.
public abstract record Zustandssetzung
{
    private Zustandssetzung() { }

    public sealed record Gesetzt(Personenmerkmale Person) : Zustandssetzung;
    public sealed record Unveraendert(Personenmerkmale Person) : Zustandssetzung;
    public sealed record KeinRecht : Zustandssetzung;
    public sealed record HatBenutzer : Zustandssetzung;
    public sealed record BenutzerGeloescht : Zustandssetzung;
    public sealed record Unbekannt : Zustandssetzung;
    public sealed record Ungueltig : Zustandssetzung;
}
