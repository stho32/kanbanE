using KanbanE.BL.Datenzugriff;
using KanbanE.BL.Personen;

namespace KanbanE.BL.Benutzer.Anlegen;

public static class Schluesselverletzung
{
    private const string SchluesselDesAnmeldenamens = "UQ_Benutzer_Anmeldename";

    public static Anlegeausgang? Zuordnen(int fehlernummer, string meldung)
    {
        var istKuerzelVergeben = Kuerzelverletzung.LiegtVor(fehlernummer, meldung);
        if (istKuerzelVergeben)
        {
            return Anlegeausgang.KuerzelVergeben;
        }

        var nenntAnmeldename = SqlEindeutigkeitsverletzung.NenntSchluessel(fehlernummer, meldung, SchluesselDesAnmeldenamens);
        if (nenntAnmeldename)
        {
            return Anlegeausgang.AnmeldenameVergeben;
        }

        return null;
    }

}
