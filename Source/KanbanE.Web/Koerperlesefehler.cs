namespace KanbanE.Web;

internal enum Lesefehlerart
{
    ZuLangsam,
    Ungueltig,
    Abbruch
}

// Die eine Lesestelle des Körpers (Jsonanfrage.LiesBegrenztAsync) übersetzt, was Kestrel beim Lesen wirft; die Fehlerkette bildet es ab (R00075).
// Nur diese Ausnahme zählt als Transportfehler: eine IOException der Fachlogik nach dem Lesen bleibt ein Programmfehler.
internal sealed class Koerperlesefehler(Lesefehlerart art, Exception ursache) : Exception("Der Anfragekörper ließ sich nicht lesen.", ursache)
{
    public Lesefehlerart Art { get; } = art;
}
