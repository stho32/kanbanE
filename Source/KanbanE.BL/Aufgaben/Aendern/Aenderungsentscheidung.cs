using KanbanE.BL.Benutzer;
using KanbanE.BL.Boards.Platzierung;

namespace KanbanE.BL.Aufgaben.Aendern;

// Reihenfolge nach F1 der Angriffsmatrix I0101 (erweitert E1 aus I0102): Sichtbarkeit vor Recht vor Stand; Klasse und Gleichheit danach —
// keine Antwort verrät an einer unsichtbaren Aufgabe Stand, Klasse oder Inhalt. null heißt: weiter zur Klasse.
internal static class Aenderungsentscheidung
{
    public static Schreibausgang? Entscheide(AngemeldeterBenutzer benutzer, GesperrterAufgabenstand? gespeichert, SichtbarePlaetze plaetze, int? version)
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

        return null;
    }
}
