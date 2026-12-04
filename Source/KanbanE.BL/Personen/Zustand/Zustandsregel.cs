namespace KanbanE.BL.Personen.Zustand;

// Reihenfolge der Antworten: Recht vor Benutzerstand vor Zustand (R00054). Wer nicht darf, erfährt am Ausgang nichts über Benutzer und Zustand.
// Eine Person mit Benutzer wird hier nie gesetzt, auch ein Agent mit Benutzer nicht (Angriffsmatrix I0134 E4, fail-closed).
public static class Zustandsregel
{
    private const string Stillgelegt = "stillgelegt";
    private const string Aktiv = "aktiv";

    public static Personenzustand? LiesZiel(string? text)
    {
        if (text == Stillgelegt)
        {
            return Personenzustand.Stillgelegt;
        }

        if (text == Aktiv)
        {
            return Personenzustand.Aktiv;
        }

        return null;
    }

    public static string AlsText(Personenzustand zustand) => zustand switch
    {
        Personenzustand.Stillgelegt => Stillgelegt,
        Personenzustand.Aktiv => Aktiv,
        _ => throw new ArgumentOutOfRangeException(nameof(zustand), zustand, "Unbekannter Zustand einer Person.")
    };

    public static Zustandsentscheid Entscheide(bool aufruferIstSuperadmin, Personenmerkmale person, Personenzustand ziel)
    {
        var istMensch = person.Art == Personenart.Mensch;
        var darfNichtStilllegen = istMensch && !aufruferIstSuperadmin;
        if (darfNichtStilllegen)
        {
            return Zustandsentscheid.KeinRecht;
        }

        var abweisungWegenBenutzer = EntscheideNachBenutzer(person.Benutzer);
        if (abweisungWegenBenutzer is Zustandsentscheid abweisung)
        {
            return abweisung;
        }

        var hatDenZielzustandSchon = person.Zustand == ziel;
        if (hatDenZielzustandSchon)
        {
            return Zustandsentscheid.Unveraendert;
        }

        return Zustandsentscheid.Setzen;
    }

    private static Zustandsentscheid? EntscheideNachBenutzer(Benutzerstand benutzer) => benutzer switch
    {
        Benutzerstand.Aktiv => Zustandsentscheid.HatBenutzer,
        Benutzerstand.Geloescht => Zustandsentscheid.BenutzerGeloescht,
        Benutzerstand.Keiner => null,
        _ => throw new ArgumentOutOfRangeException(nameof(benutzer), benutzer, "Unbekannter Benutzerstand einer Person.")
    };
}
