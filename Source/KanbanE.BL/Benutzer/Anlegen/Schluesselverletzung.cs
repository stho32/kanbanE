namespace KanbanE.BL.Benutzer.Anlegen;

public static class Schluesselverletzung
{
    private const int EindeutigerIndexVerletzt = 2601;
    private const int EindeutigerSchluesselVerletzt = 2627;
    private const string SchluesselDesKuerzels = "UQ_Person_Kuerzel";
    private const string SchluesselDesAnmeldenamens = "UQ_Benutzer_Anmeldename";

    public static Anlegeausgang? Zuordnen(int fehlernummer, string meldung)
    {
        var istEindeutigkeitVerletzt = fehlernummer is EindeutigerIndexVerletzt or EindeutigerSchluesselVerletzt;
        if (!istEindeutigkeitVerletzt)
        {
            return null;
        }

        var meldungOhneWert = MeldungVorDemDoppeltenWert(meldung);
        var nenntKuerzel = meldungOhneWert.Contains(SchluesselDesKuerzels, StringComparison.Ordinal);
        if (nenntKuerzel)
        {
            return Anlegeausgang.KuerzelVergeben;
        }

        var nenntAnmeldename = meldungOhneWert.Contains(SchluesselDesAnmeldenamens, StringComparison.Ordinal);
        if (nenntAnmeldename)
        {
            return Anlegeausgang.AnmeldenameVergeben;
        }

        return null;
    }

    // Der doppelte Wert steht in Klammern am Ende der Meldung (jede Sprache der Instanz) und darf nie als Schlüsselname gelesen werden.
    private static string MeldungVorDemDoppeltenWert(string meldung)
    {
        var beginnDesWerts = meldung.IndexOf('(', StringComparison.Ordinal);
        var nenntKeinenWert = beginnDesWerts < 0;
        if (nenntKeinenWert)
        {
            return meldung;
        }

        return meldung[..beginnDesWerts];
    }
}
