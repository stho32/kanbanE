using KanbanE.AcceptanceTests.Testsprache.Api;

namespace KanbanE.AcceptanceTests.Testfaelle.Api;

// R00134 (I0033, F0106 B1380 bis B1386, ADR-0090): GET /api/endpunkte als Kurzform, ?format=voll als bisherige Liste, ?weg=<Pfad> als Einzelheiten.
[TestFixture]
[Category("Akzeptanz")]
public class EndpunktkurzformTests
{
    [Test]
    public async Task Wenn_ein_Agent_ohne_Vorwissen_die_Endpunkte_liest_dann_bekommt_er_je_Weg_nur_Identitaet_und_Zugang_ohne_Freitext()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeKurzformAsync();
    }

    [Test]
    public async Task Wenn_ein_Agent_die_Vollform_verlangt_dann_ist_es_die_bisherige_Liste_und_je_Weg_die_Kurzform_plus_Zusammenfassung()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeVollformAsync();
    }

    [Test]
    public async Task Wenn_Kurz_und_Vollform_gelesen_werden_dann_halten_beide_ihre_Grenze_und_die_Kurzform_ist_hoechstens_halb_so_gross()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeGroessenAsync();
    }

    [Test]
    public async Task Wenn_ein_Agent_die_Einzelheiten_jedes_Pfads_holt_dann_stimmen_sie_mit_dem_Dokument_ueberein_und_bleiben_klein()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeEinzelheitenJeWegAsync();
    }

    [Test]
    public async Task Wenn_ein_Agent_die_Einzelheiten_von_Boards_und_eines_Platzhalterwegs_holt_dann_nennen_sie_Fehler_Koerper_und_gleiche_Bytes_je_Kodierung()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeBeispielBoardsUndPlatzhalterAsync();
    }

    [Test]
    public async Task Wenn_die_Abfrage_doppelt_leer_falsch_geschrieben_oder_ein_unbekannter_Pfad_ist_dann_antwortet_jede_Variante_400_bzw_404_byte_gleich()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeAbfragefehlerAsync();
    }

    [Test]
    public async Task Wenn_ein_Wert_Schadtext_oder_Steuerzeichen_traegt_dann_steht_er_weder_in_der_Antwort_noch_im_Protokoll()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeKeinEchoAsync();
    }

    [Test]
    public async Task Wenn_der_laengste_echte_Pfad_gefragt_wird_dann_liegt_er_unter_der_Grenze_und_wird_beantwortet()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeGrenzeDerWeglaengeAmEchtenWegAsync();
    }

    [Test]
    public async Task Wenn_die_Abfrage_ein_Megabyte_lang_ist_dann_antwortet_nie_ein_500_und_der_Dienst_laeuft_weiter()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeUebergrosseAbfrageAsync();
    }

    [Test]
    public async Task Wenn_Pfad_Verb_oder_Koerper_abweichen_dann_gibt_die_Abfrage_nie_eine_Antwort_her_die_der_Bestand_nicht_gibt()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeWegeAnDenPfadvariantenAsync();
    }

    [Test]
    public async Task Wenn_ein_Agent_den_Weg_selbst_nachliest_dann_stehen_weg_format_400_und_404_im_Dokument_und_in_den_Einzelheiten()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeDokumentNenntAbfragenUndFehlerAsync();
    }
}
