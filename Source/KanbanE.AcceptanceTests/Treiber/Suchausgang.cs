namespace KanbanE.AcceptanceTests.Treiber;

public enum Suchausgang
{
    Treffer,
    KeineTreffer,
    Serverfehler,
    Netzabbruch,
    AeltereAntwort,
    AntwortNachSchliessen
}

internal static class Suchausgangsklasse
{
    public static Suchausgang Fuer(Suchausgang ausgang) => ausgang switch
    {
        Suchausgang.Serverfehler or Suchausgang.Netzabbruch => Suchausgang.Serverfehler,
        Suchausgang.Treffer or Suchausgang.KeineTreffer or Suchausgang.AeltereAntwort
            or Suchausgang.AntwortNachSchliessen => ausgang,
        _ => throw new ArgumentOutOfRangeException(nameof(ausgang), ausgang, "Suchausgang ohne Klasse.")
    };
}
