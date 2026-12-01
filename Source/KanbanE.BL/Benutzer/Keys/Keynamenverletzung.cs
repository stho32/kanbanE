using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Benutzer.Keys;

internal static class Keynamenverletzung
{
    internal static bool LiegtVor(int fehlernummer, string meldung) =>
        SqlEindeutigkeitsverletzung.NenntSchluessel(fehlernummer, meldung, "UX_ApiKey_AktiverName");
}
