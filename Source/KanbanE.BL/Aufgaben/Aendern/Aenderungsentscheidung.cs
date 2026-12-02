using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;

namespace KanbanE.BL.Aufgaben.Aendern;

// Reihenfolge nach E1 der Angriffsmatrix I0102: Sichtbarkeit vor Recht vor Stand vor Gleichheit — keine Antwort verrät an einer
// unsichtbaren Aufgabe Stand oder Inhalt.
internal static class Aenderungsentscheidung
{
    public static Schreibausgang Entscheide(AngemeldeterBenutzer benutzer, GesperrterAufgabenstand? gespeichert, SichtbarePlaetze plaetze,
        Aufgabenbeschreibung? beschreibung, int? version)
    {
        var siehtKeinBoardDerAufgabe = plaetze.Platzanzahl == 0 && !benutzer.IstSuperadmin;
        if (gespeichert is null || siehtKeinBoardDerAufgabe)
        {
            return Schreibausgang.NichtGefunden;
        }

        var darfBearbeiten = Bearbeitungsrecht.Gilt(benutzer, plaetze);
        if (!darfBearbeiten)
        {
            return Schreibausgang.OhneBearbeitungsrecht;
        }

        var istVeraltet = version is int gelesen && gelesen != gespeichert.Version;
        if (istVeraltet)
        {
            return Schreibausgang.Veraltet;
        }

        var bleibtGleich = beschreibung is null || string.Equals(beschreibung.Text, gespeichert.Text, StringComparison.Ordinal);
        if (bleibtGleich)
        {
            return Schreibausgang.Unveraendert;
        }

        return Schreibausgang.Geschrieben;
    }
}
