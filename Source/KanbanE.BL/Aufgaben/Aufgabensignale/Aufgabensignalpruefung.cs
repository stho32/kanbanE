using KanbanE.BL.Signale;

namespace KanbanE.BL.Aufgaben.Aufgabensignale;

// Form vor Datenbank, in beiden Richtungen (Angriffsmatrix I0110 P3): die Wertregel des Signalschlüssels aus I0022, ohne Trimmen,
// ohne Faltung; eingebaut ist nur das formgültige due — DUE ist ungültig, nicht eingebaut (P4).
internal static class Aufgabensignalpruefung
{
    public static Signalelementform Pruefe(string element)
    {
        var hatKeineSchluesselform = Signalschluessel.PruefeForm(element) is not null;
        if (hatKeineSchluesselform)
        {
            return Signalelementform.Ungueltig;
        }

        if (element == Signalschluessel.Faellig)
        {
            return Signalelementform.Eingebaut;
        }

        return Signalelementform.Schluessel;
    }
}
