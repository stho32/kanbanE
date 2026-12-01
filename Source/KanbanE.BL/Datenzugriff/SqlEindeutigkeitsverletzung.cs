namespace KanbanE.BL.Datenzugriff;

internal static class SqlEindeutigkeitsverletzung
{
    private const int EindeutigerIndexVerletzt = 2601;
    private const int EindeutigerSchluesselVerletzt = 2627;

    internal static bool NenntSchluessel(int fehlernummer, string meldung, string schluessel)
    {
        var istEindeutigkeitVerletzt = fehlernummer is EindeutigerIndexVerletzt or EindeutigerSchluesselVerletzt;
        if (!istEindeutigkeitVerletzt)
        {
            return false;
        }

        // Der doppelte Wert in Klammern ist Nutzereingabe, kein Schlüsselname.
        var beginnDesWerts = meldung.IndexOf('(', StringComparison.Ordinal);
        var meldungOhneWert = meldung.AsSpan();
        if (beginnDesWerts >= 0)
        {
            meldungOhneWert = meldungOhneWert[..beginnDesWerts];
        }

        return meldungOhneWert.Contains($"'{schluessel}'", StringComparison.Ordinal)
            || meldungOhneWert.Contains($"\"{schluessel}\"", StringComparison.Ordinal);
    }
}
