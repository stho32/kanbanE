namespace KanbanE.BL.Personen.Kuerzelwechsel;

// Ein formfalsches bisheriges Kürzel kann keine Person tragen: es ist unbekannt, bevor die Datenbank gefragt wird.
public static class Kuerzelwechselregel
{
    public static Kuerzelwechselpruefung Pruefe(string altesKuerzel, string neuesKuerzel)
    {
        var altesHatDieForm = Kuerzelregel.IstGueltig(altesKuerzel);
        if (!altesHatDieForm)
        {
            return Kuerzelwechselpruefung.AltesUnbekannt;
        }

        var neuesHatDieForm = Kuerzelregel.IstGueltig(neuesKuerzel);
        if (!neuesHatDieForm)
        {
            return Kuerzelwechselpruefung.NeuesUngueltig;
        }

        var istUnveraendert = string.Equals(altesKuerzel, neuesKuerzel, StringComparison.Ordinal);
        if (istUnveraendert)
        {
            return Kuerzelwechselpruefung.NeuesGleichAltes;
        }

        return Kuerzelwechselpruefung.Gueltig;
    }
}
