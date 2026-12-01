namespace KanbanE.BL.Datenzugriff;

internal static class SqlEindeutigkeitsverletzung
{
    internal static bool NenntSchluessel(int fehlernummer, string meldung, string schluessel)
    {
        var istEindeutigkeitVerletzt = fehlernummer is 2601 or 2627;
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
