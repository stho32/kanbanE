namespace KanbanE.BL.Benutzer.Bremse;

public sealed record Zaehlschluessel(Zaehlraum Raum, string Wert)
{
    // Ein angemeldeter Benutzer (Passwort ändern) teilt den Zähler mit den Anmeldeversuchen unter seinem Namen.
    public static Zaehlschluessel AusBenutzer(int benutzerId)
    {
        return new Zaehlschluessel(Zaehlraum.Benutzer, benutzerId.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    // Der Wert ist fest und kurz: Die Bremse kennt keine Namen, wie er entsteht, weiß der Weg, der ihn bildet (Anmeldeschluessel).
    public static Zaehlschluessel AusUnbekanntemNamen(string wert)
    {
        return new Zaehlschluessel(Zaehlraum.UnbekannterName, wert);
    }
}

public enum Zaehlraum
{
    Benutzer,
    UnbekannterName
}
