using KanbanE.AcceptanceTests.Testsprache.Oberflaeche;

namespace KanbanE.AcceptanceTests.Testfaelle.Oberflaeche;

[TestFixture]
[Category("Akzeptanz")]
public sealed class WeitererSendefokusBrowserTests
{
    public static IEnumerable<TestCaseData> Sendefaelle() => WeitererSendefokus.Sendefaelle();
    public static IEnumerable<TestCaseData> InfoTabfaelle() => WeitererSendefokus.InfoTabfaelle();
    public static IEnumerable<TestCaseData> ErfolgsfokusFaelle() => WeitererSendefokus.ErfolgsfokusFaelle();

    [TestCaseSource(nameof(Sendefaelle))]
    public Task Wenn_eine_weitere_Maske_sendet_dann_bleibt_der_Fokus_und_nur_eine_Anfrage_geht_hinaus(string weg, string ausloeser) =>
        WeitererSendefokus.PruefeSendenAsync(weg, ausloeser);

    [TestCaseSource(nameof(InfoTabfaelle))]
    public Task Wenn_der_Infoeditor_beim_Senden_mit_Tab_verlassen_wird_dann_bleibt_der_Fokus_draussen(string weg, string tabtaste) =>
        WeitererSendefokus.PruefeVerlassenDesInfoeditorsAsync(weg, tabtaste);

    [TestCaseSource(nameof(ErfolgsfokusFaelle))]
    public Task Wenn_die_echte_Antwort_die_Ansicht_wechselt_dann_liegt_der_Fokus_auf_dem_Ziel_ohne_Bildschirmtastatur(string weg, int breite) =>
        WeitererSendefokus.PruefeFokusNachErfolgAsync(weg, breite);
}
