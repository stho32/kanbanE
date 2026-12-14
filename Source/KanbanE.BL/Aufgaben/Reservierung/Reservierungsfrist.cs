namespace KanbanE.BL.Aufgaben.Reservierung;

// Lebend ist eine Reservierung, solange seit ihrem Beginn weniger als 24 Stunden vergangen sind; genau 24 Stunden sind frei (ADR-0099 Festlegung 2).
// Die zweite Ausdrucksform für Mengen steht in Reservierungssicht.Lebend; ein Äquivalenztest hält beide zusammen.
internal static class Reservierungsfrist
{
    public const int Stunden = 24;

    public static readonly TimeSpan Dauer = TimeSpan.FromHours(Stunden);

    public static bool Gilt(DateTimeOffset beginn, DateTimeOffset jetzt)
    {
        var vergangen = jetzt - beginn;
        return vergangen < Dauer;
    }

    public static DateTimeOffset LaeuftAb(DateTimeOffset beginn) => beginn + Dauer;
}
