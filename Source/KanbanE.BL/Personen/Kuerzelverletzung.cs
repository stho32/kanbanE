using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Personen;

internal static class Kuerzelverletzung
{
    internal static bool LiegtVor(int fehlernummer, string meldung) =>
        SqlEindeutigkeitsverletzung.NenntSchluessel(fehlernummer, meldung, "UQ_Person_Kuerzel");
}
