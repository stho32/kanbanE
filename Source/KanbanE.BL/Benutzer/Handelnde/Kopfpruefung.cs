using KanbanE.BL.Personen;

namespace KanbanE.BL.Benutzer.Handelnde;

// Nur die Form, keine Datenbank: ein leerer, doppelter oder falsch geschriebener Kopf ist ein Fehler und nie „kein Kopf“ (ADR-0072 Festlegung 2).
internal static class Kopfpruefung
{
    public static Kopfform Pruefe(IReadOnlyList<string> kopfwerte)
    {
        var hatKeinenKopf = kopfwerte.Count == 0;
        if (hatKeinenKopf)
        {
            return Kopfform.KeinKopf;
        }

        var kommtMehrfachVor = kopfwerte.Count > 1;
        if (kommtMehrfachVor)
        {
            return Kopfform.Ungueltig;
        }

        var wert = kopfwerte[0];
        var erfuelltDieKuerzelregel = Kuerzelregel.IstGueltig(wert);
        if (!erfuelltDieKuerzelregel)
        {
            return Kopfform.Ungueltig;
        }

        return Kopfform.VonKuerzel(wert);
    }
}
