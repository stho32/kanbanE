namespace KanbanE.BL.Benutzer.Anmelden;

public sealed record Anmeldeergebnis(
    Anmeldeausgang Ausgang,
    NeueSitzung? Sitzung,
    string Anmeldename,
    TimeSpan? Wartezeit,
    BegonneneWartezeit? Begonnen)
{
    public bool IstAngemeldet => Ausgang == Anmeldeausgang.Angemeldet;

    public static Anmeldeergebnis Angemeldet(NeueSitzung sitzung, string anmeldename)
    {
        return new Anmeldeergebnis(Anmeldeausgang.Angemeldet, sitzung, anmeldename, null, null);
    }

    public static Anmeldeergebnis Fehlgeschlagen(BegonneneWartezeit? begonnen)
    {
        return new Anmeldeergebnis(Anmeldeausgang.Fehlgeschlagen, null, "", null, begonnen);
    }

    public static Anmeldeergebnis Gesperrt(TimeSpan wartezeit)
    {
        return new Anmeldeergebnis(Anmeldeausgang.Gesperrt, null, "", wartezeit, null);
    }

    public static Anmeldeergebnis Ueberlastet()
    {
        return new Anmeldeergebnis(Anmeldeausgang.Ueberlastet, null, "", null, null);
    }
}

public enum Anmeldeausgang
{
    Angemeldet,
    Fehlgeschlagen,
    Gesperrt,
    Ueberlastet
}

public sealed record BegonneneWartezeit(int Fehlversuche, TimeSpan Wartezeit);
