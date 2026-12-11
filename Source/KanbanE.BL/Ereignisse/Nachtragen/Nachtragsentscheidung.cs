namespace KanbanE.BL.Ereignisse.Nachtragen;

// Reine Entscheidung (ADR-0074): Recht vor Zeitinhalt; Uhr und Recht kommen als Wert, nie aus der Anfrage.
public static class Nachtragsentscheidung
{
    private static readonly TimeSpan Toleranz = TimeSpan.FromSeconds(60);
    private static readonly DateTimeOffset Untergrenze = new(2000, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public static Nachtragsergebnis Treffe(Nachtragswunsch? wunsch, DateTimeOffset geschriebenAm, bool darfAdministrieren)
    {
        var gibtEsKeinenWunsch = wunsch is null;
        if (gibtEsKeinenWunsch)
        {
            return new Nachtragsergebnis.Entschieden(Zeitangabe.Jetzt(geschriebenAm));
        }

        if (!darfAdministrieren)
        {
            return new Nachtragsergebnis.OhneRecht();
        }

        var zeitpunkt = wunsch!.Zeitpunkt.ToUniversalTime();
        var liegtJenseitsDerToleranz = zeitpunkt - geschriebenAm > Toleranz;
        if (liegtJenseitsDerToleranz)
        {
            return new Nachtragsergebnis.Zukunft();
        }

        var liegtVorDerUntergrenze = zeitpunkt < Untergrenze;
        if (liegtVorDerUntergrenze)
        {
            return new Nachtragsergebnis.ZuFrueh();
        }

        var gilltAlsJetzt = zeitpunkt >= geschriebenAm;
        if (gilltAlsJetzt)
        {
            return new Nachtragsergebnis.Entschieden(Zeitangabe.Jetzt(geschriebenAm));
        }

        return new Nachtragsergebnis.Entschieden(new Zeitangabe(zeitpunkt, geschriebenAm, true));
    }
}
