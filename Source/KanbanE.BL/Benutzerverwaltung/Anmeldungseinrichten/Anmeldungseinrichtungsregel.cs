using KanbanE.BL.Personen;
using KanbanE.BL.Personen.Zustand;

namespace KanbanE.BL.Benutzerverwaltung.Anmeldungseinrichten;

// Einrichten darf nur Zustand 1 der Tabelle in ADR-0051 (Mensch, aktiv, keine Benutzerzeile). Reihenfolge der Abweisungen: Art vor Benutzer
// vor Stillgelegt; „gelöscht“ geht vor „stillgelegt“, weil eine Person mit gelöschtem Benutzer immer stillgelegt ist und die Wiedereinrichtung
// ein eigener Weg ist (#200). Dieselbe Regel gilt in der Vorprüfung und unter der Sperre. Jeder Merkmalssatz außerhalb der Tabelle wird abgewiesen.
public static class Anmeldungseinrichtungsregel
{
    public static Anmeldungseinrichtungsentscheid Entscheide(Personenmerkmale person)
    {
        var istAgent = person.Art != Personenart.Mensch;
        if (istAgent)
        {
            return Anmeldungseinrichtungsentscheid.PersonIstAgent;
        }

        var abweisungWegenBenutzer = EntscheideNachBenutzer(person.Benutzer);
        if (abweisungWegenBenutzer is Anmeldungseinrichtungsentscheid abweisung)
        {
            return abweisung;
        }

        var istStillgelegt = person.Zustand != Personenzustand.Aktiv;
        if (istStillgelegt)
        {
            return Anmeldungseinrichtungsentscheid.PersonStillgelegt;
        }

        return Anmeldungseinrichtungsentscheid.Einrichten;
    }

    public static string Fehlercode(Anmeldungseinrichtungsentscheid abweisung) => abweisung switch
    {
        Anmeldungseinrichtungsentscheid.PersonIstAgent => "person.ist-agent",
        Anmeldungseinrichtungsentscheid.HatBenutzer => "person.hat-benutzer",
        Anmeldungseinrichtungsentscheid.BenutzerGeloescht => "benutzer.geloescht",
        Anmeldungseinrichtungsentscheid.PersonStillgelegt => "person.stillgelegt",
        _ => throw new ArgumentOutOfRangeException(nameof(abweisung), abweisung, "Nur eine Abweisung hat einen Fehlercode.")
    };

    private static Anmeldungseinrichtungsentscheid? EntscheideNachBenutzer(Benutzerstand benutzer) => benutzer switch
    {
        Benutzerstand.Keiner => null,
        Benutzerstand.Aktiv => Anmeldungseinrichtungsentscheid.HatBenutzer,
        Benutzerstand.Geloescht => Anmeldungseinrichtungsentscheid.BenutzerGeloescht,
        _ => throw new ArgumentOutOfRangeException(nameof(benutzer), benutzer, "Unbekannter Benutzerstand einer Person.")
    };
}
