using KanbanE.AcceptanceTests.Testsprache.Oberflaeche;

namespace KanbanE.AcceptanceTests.Testfaelle.Oberflaeche;

[TestFixture]
[Category("Akzeptanz")]
public sealed class SendefokusBrowserTests
{
    public static IEnumerable<TestCaseData> Sendefaelle() => Sendefokus.Sendefaelle();

    [TestCaseSource(nameof(Sendefaelle))]
    public Task Wenn_eine_Maske_sendet_dann_bleibt_der_Fokus_am_Ausloeser_und_es_geht_nur_eine_Anfrage_hinaus(string weg, string ausloeser) =>
        Sendefokus.PruefeFehlerantwortAsync(weg, ausloeser);

    public static IEnumerable<TestCaseData> Tabfaelle() => Sendefokus.Tabfaelle();

    [TestCaseSource(nameof(Tabfaelle))]
    public Task Wenn_beim_Senden_Tab_gedrueckt_wird_dann_bleibt_der_Fokus_am_Ausloeser_in_jeder_Breite_und_jedem_Thema(string weg, string ausloeser, int breite, bool dunkel) =>
        Sendefokus.PruefeFehlerantwortAsync(weg, ausloeser, breite, dunkel);

    [TestCase("Klick")]
    [TestCase("Enter")]
    public Task Wenn_nach_einem_Fehler_erneut_versucht_wird_dann_bleibt_der_Fokus_am_Knopf_und_es_geht_nur_eine_weitere_Anfrage_hinaus(string ausloeser) =>
        Sendefokus.PruefeErneutVersuchenAsync(ausloeser);

    [TestCase(false)]
    [TestCase(true)]
    public Task Wenn_eine_Klasse_sendet_dann_bleibt_die_Farbe_und_die_Maske_offen_und_Knoepfe_sehen_gesperrt_aus(bool dunkel) =>
        Sendefokus.PruefeKlassensperreAsync(dunkel);

    [TestCase(false)]
    [TestCase(true)]
    public Task Wenn_das_Kuerzel_in_zwei_Schritten_wechselt_dann_bleibt_der_Fokus_waehrend_beider_Anfragen_am_Ausloeser(bool benutzerverwaltung) =>
        Sendefokus.PruefeKuerzelwechselAsync(benutzerverwaltung);

    [Test]
    public Task Wenn_Mi_einen_Key_mit_Enter_anlegt_dann_bleibt_das_Feld_fokussiert_und_danach_die_Schluesselwarnung() =>
        Sendefokus.PruefeKeyErfolgAsync();
}
