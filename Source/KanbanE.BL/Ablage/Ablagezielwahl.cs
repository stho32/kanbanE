namespace KanbanE.BL.Ablage;

// Entscheidet nach dem Auflösen, vor der Schreibprobe: gleicher Ordner, ineinander oder Rückwechsel (R00041, ADR-0047).
internal static class Ablagezielwahl
{
    internal static Ablageziel Bestimme(string aufgeloesterPfad, Ablagezeilen zeilen, bool windows)
    {
        Ablagezeile? gleicherFrueherer = null;
        var liegtIneinander = false;
        foreach (var zeile in zeilen)
        {
            var lage = Ordnerbezug.Vergleiche(aufgeloesterPfad, zeile.Pfad, windows);
            var istDerAktuelle = lage == Ordnerlage.Gleich && zeile.IstAktuell;
            if (istDerAktuelle)
            {
                return new(Ablageausgang.Unveraendert, null);
            }
            if (lage == Ordnerlage.Ineinander)
            {
                liegtIneinander = true;
            }
            if (lage == Ordnerlage.Gleich)
            {
                gleicherFrueherer = zeile;
            }
        }

        if (liegtIneinander)
        {
            return new(Ablageausgang.Ineinander, null);
        }

        return new(null, gleicherFrueherer);
    }
}

internal sealed record Ablageziel(Ablageausgang? Abweisung, Ablagezeile? FruehereZeile);
