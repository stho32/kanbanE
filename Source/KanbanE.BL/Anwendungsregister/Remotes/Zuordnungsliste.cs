namespace KanbanE.BL.Anwendungsregister.Remotes;

// Name und Basis des Remotes, wie der Absender sie beim Laden gesehen hat; ein Remote ist dasselbe, wenn beide noch stimmen (der Name ist eindeutig).
public sealed record Remotestand(string Name, string Basis);

// Ein Eintrag der Liste, die der Superadmin für eine Anwendung sendet: Kürzel des Remotes, Pfad, Klonquelle. Nennt er den gesehenen Stand des
// Remotes, bindet die Liste nur diesen Remote; wurde das Kürzel inzwischen umbenannt und neu vergeben, ist sie abgewiesen (M2 der Nacharbeit 1).
public sealed record Zuordnungseingabe(string Remote, string Pfad, bool KlonenVon, Remotestand? Gesehen = null);

// Die Regeln über die ganze Liste (ADR-0050, Entscheidung 2-A): sie kommt als Ganzes an, darum gibt es keinen Zwischenzustand.
internal static class Zuordnungsliste
{
    public const int HoechstzahlJeAnwendung = 20;
    public const string ZuViele = "anwendung.zuordnungen-zu-viele";
    public const string RemoteUnbekannt = "anwendung.remote-unbekannt";
    public const string RemoteGeaendert = "anwendung.remote-geaendert";
    public const string RemoteDoppelt = "anwendung.remote-doppelt";
    public const string KlonquelleUngueltig = "anwendung.klonquelle-ungueltig";

    // Null oder der Code der ersten Abweisung. Ein Kürzel, das keine Form eines Remote-Kürzels hat, ist nicht registriert (Angriffsmatrix E4).
    public static string? Pruefe(IReadOnlyList<Zuordnungseingabe> liste)
    {
        if (liste.Count > HoechstzahlJeAnwendung)
        {
            return ZuViele;
        }

        var hatFormfehler = liste.Any(eintrag => Remotekuerzel.Pruefe(eintrag.Remote) is not null);
        if (hatFormfehler)
        {
            return RemoteUnbekannt;
        }

        var hatDoppelte = liste.Select(eintrag => eintrag.Remote).Distinct(StringComparer.Ordinal).Count() != liste.Count;
        if (hatDoppelte)
        {
            return RemoteDoppelt;
        }

        var hatPfadfehler = liste.Any(eintrag => Remotepfad.Pruefe(eintrag.Pfad) is not null);
        if (hatPfadfehler)
        {
            return Remotepfad.Ungueltig;
        }

        var klonquellen = liste.Count(eintrag => eintrag.KlonenVon);
        var hatGenauEineKlonquelleOderKeineZeile = liste.Count == 0 || klonquellen == 1;
        if (hatGenauEineKlonquelleOderKeineZeile)
        {
            return null;
        }

        return KlonquelleUngueltig;
    }
}
