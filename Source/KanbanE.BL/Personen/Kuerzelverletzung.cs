using KanbanE.BL.Datenzugriff;

namespace KanbanE.BL.Personen;

// Ein Kürzel ist vergeben, wenn eine Person es trägt oder je trug (Register, R00052); beide Bedingungen melden dasselbe.
internal static class Kuerzelverletzung
{
    internal static bool LiegtVor(int fehlernummer, string meldung) =>
        SqlEindeutigkeitsverletzung.NenntSchluessel(fehlernummer, meldung, "UQ_Person_Kuerzel") ||
        SqlEindeutigkeitsverletzung.NenntSchluessel(fehlernummer, meldung, "UQ_Kuerzelregister_Kuerzel");
}
