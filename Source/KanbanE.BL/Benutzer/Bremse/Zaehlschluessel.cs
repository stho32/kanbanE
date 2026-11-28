using KanbanE.BL.Benutzer.Anmelden;

namespace KanbanE.BL.Benutzer.Bremse;

public sealed record Zaehlschluessel(Zaehlraum Raum, string Wert)
{
    public static Zaehlschluessel Aus(Anmeldekandidat? kandidat, string getippterName)
    {
        if (kandidat is not null)
        {
            return new Zaehlschluessel(Zaehlraum.Benutzer, kandidat.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        var normalisiert = getippterName.TrimEnd(' ').ToUpperInvariant();
        return new Zaehlschluessel(Zaehlraum.UnbekannterName, normalisiert);
    }
}

public enum Zaehlraum
{
    Benutzer,
    UnbekannterName
}
