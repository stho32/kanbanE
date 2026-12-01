namespace KanbanE.BL.Datenzugriff;

internal static class SqlEindeutigkeitsverletzung
{
    private const int EindeutigerIndexVerletzt = 2601;
    private const int EindeutigerSchluesselVerletzt = 2627;

    // Englisch setzt den Namen in Anführungszeichen ('UX_x' bzw. "UX_x"), Deutsch schreibt den Index ohne
    // ("mit dem eindeutigen UX_x-Index"). Darum zählt der Name als eigenes Wort, nicht als Teil eines längeren.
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

        return KommtAlsWortVor(meldungOhneWert, schluessel);
    }

    private static bool KommtAlsWortVor(ReadOnlySpan<char> text, string wort)
    {
        var suchbeginn = 0;
        while (suchbeginn <= text.Length - wort.Length)
        {
            var treffer = text[suchbeginn..].IndexOf(wort, StringComparison.Ordinal);
            if (treffer < 0)
            {
                return false;
            }

            var beginn = suchbeginn + treffer;
            var ende = beginn + wort.Length;
            var beginntAmWortanfang = beginn == 0 || !IstTeilEinesNamens(text[beginn - 1]);
            var endetAmWortende = ende == text.Length || !IstTeilEinesNamens(text[ende]);
            if (beginntAmWortanfang && endetAmWortende)
            {
                return true;
            }

            suchbeginn = beginn + 1;
        }

        return false;
    }

    private static bool IstTeilEinesNamens(char zeichen) => char.IsLetterOrDigit(zeichen) || zeichen is '_' or '.';
}
