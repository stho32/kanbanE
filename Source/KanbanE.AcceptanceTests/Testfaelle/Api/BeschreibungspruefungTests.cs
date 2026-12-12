using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Api;

[TestFixture]
[Category("Akzeptanz")]
public class BeschreibungspruefungTests
{
    [TestCase(59, 60)]
    [TestCase(60, 60)]
    [TestCase(61, 61)]
    public void Wenn_die_Ablageprobe_an_der_Cachegrenze_wechselt_dann_bleibt_die_Ablage_in_der_Lesesicht(int ersterAbruf, int zweiterAbruf)
    {
        var vergleich = new Lesesichtvergleich();
        var vorher = Ablagesicht(vergleich, 0, 0);
        var nachher = Ablagesicht(vergleich, ersterAbruf, zweiterAbruf);

        Assert.That(vorher, Has.Count.EqualTo(1));
        Assert.That(nachher, Is.EqualTo(vorher));
    }

    [Test]
    public void Wenn_die_Ablageprobe_an_der_Cachegrenze_wechselt_dann_faellt_ein_geaenderter_Pfad_weiter_auf()
    {
        var vergleich = new Lesesichtvergleich();
        var vorher = Ablagesicht(vergleich, 0, 0);
        var nachher = Ablagesicht(vergleich, 60, 60, "/b");

        Assert.That(nachher, Has.Count.EqualTo(1));
        Assert.That(nachher, Is.Not.EqualTo(vorher));
    }

    [TestCase(59, 59)]
    [TestCase(60, 61)]
    [TestCase(60, -1)]
    public void Wenn_die_Probe_zu_frueh_oder_ausserhalb_des_Vergleichs_wechselt_dann_scheitert_der_Vergleich(int abruf, int zeitstempel)
    {
        var vergleich = new Lesesichtvergleich();
        var vorher = Ablagesicht(vergleich, 0, 0);
        Assert.That(vorher, Has.Count.EqualTo(1));
        var zeit = DateTimeOffset.UnixEpoch.AddSeconds(abruf);
        var antwort = Probe(zeitstempel, "/a");

        Assert.Throws<AssertionException>(() => vergleich.Erfasse([], AblageApi.Pfad, antwort, antwort, zeit, zeit));
    }

    private static List<string> Ablagesicht(Lesesichtvergleich vergleich, int ersteSekunde, int zweiteSekunde, string pfad = "/a")
    {
        var start = DateTimeOffset.UnixEpoch;
        var sicht = new List<string>();
        vergleich.Erfasse(sicht, AblageApi.Pfad, Probe(ersteSekunde / 60 * 60, pfad), Probe(zweiteSekunde / 60 * 60, pfad),
            start.AddSeconds(ersteSekunde), start.AddSeconds(zweiteSekunde));
        return sicht;
    }

    private static Apiantwort Probe(int sekunde, string pfad)
    {
        var geprueftAm = DateTimeOffset.UnixEpoch.AddSeconds(sekunde);
        var inhalt = JsonSerializer.Serialize(new { id = 1, pfad, schreibbar = true, geprueftAm });
        return new(200, inhalt, [], []);
    }

    [Test]
    public async Task Wenn_jeder_beschriebene_Leseweg_seine_Abfrageparameter_liest_dann_gilt_die_gemeinsame_Leseform()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.RichteEinAsync();
        await instanz.PruefeLeseformUeberJedenWegAsync();
    }

    [Test]
    public async Task Wenn_ein_Agent_ohne_Anmeldung_liest_dann_sind_alle_Sichten_vor_und_nach_der_Einrichtung_frei()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeFreieSichtenBeiOffenerEinrichtungAsync();
        await instanz.RichteEinAsync();
        await instanz.PruefeFreieSichtenNachEinrichtungAsync();
    }

    [Test]
    public async Task Wenn_die_Instanz_ihre_Wege_beschreibt_dann_stimmt_jede_Sicht_mit_dem_Startprotokoll_ueberein()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeVollstaendigkeitAsync();
    }

    [Test]
    public async Task Wenn_ein_ziel_mit_punktsegment_abgewiesen_wird_dann_steht_pfad_ungueltig_als_randcode_an_keinem_weg()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefePfadUngueltigStehtAnKeinemWegAsync();
    }

    [Test]
    public async Task Wenn_ein_Agent_die_Wege_nachliest_dann_sind_alle_Operationen_beschrieben()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefePflichtangabenAsync();
    }

    [Test]
    public async Task Wenn_ein_Agent_Board_Anlegen_nachliest_dann_findet_er_Koerper_Antwort_und_Abweisungen()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.RichteEinAsync();
        await instanz.PruefeBoardanlageAsync();
    }

    [Test]
    public async Task Wenn_ein_Agent_den_Info_Bereich_nachliest_dann_findet_er_Lesen_und_Setzen_mit_allen_Abweisungen()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeInfowegeAsync();
    }

    [Test]
    public async Task Wenn_der_Titelweg_beschrieben_wird_dann_nennt_er_nur_das_Titelfeld_und_die_Abweisungen()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeBoardtitelwegAsync();
    }

    [Test]
    public async Task Wenn_ein_Agent_Person_Anlegen_nachliest_dann_findet_er_Weg_Pflichtfelder_Antwort_und_Abweisungen()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefePersonenanlageAsync();
    }

    [Test]
    public async Task Wenn_ein_Agent_den_Kopf_ausweis_liest_dann_nennt_er_Kopfzeile_Form_Beispiel_und_die_Zugangsgrenze_je_Weg()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeAusweisDerWeglisteAsync();
    }

    [Test]
    public async Task Wenn_die_Seite_gelesen_wird_dann_nennt_sie_je_Weg_den_Zugang_und_den_Abschnitt_Anmelden()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeZugangAufDerSeiteAsync();
    }

    [Test]
    public async Task Wenn_ein_Agent_den_Ereignisstrom_nachliest_dann_nennt_die_Beschreibung_board_und_Medientyp()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeStromwegAsync();
    }

    [Test]
    public async Task Wenn_ein_Agent_Pflichtfelder_weglaesst_dann_weist_der_Lesepfad_diese_Koerper_ab()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefePflichtfelderAsync();
    }

    [Test]
    public async Task Wenn_ein_Agent_die_Koerper_nachliest_dann_hat_jedes_Zeichenkettenfeld_eine_Feldart()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeFeldartenAsync();
    }

    [Test]
    public async Task Wenn_ein_Agent_an_irgendeinen_Weg_mit_Koerper_ungueltiges_Unicode_sendet_dann_400_anfrage_ungueltig_und_nichts_veraendert()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeTuerUeberJedenWegAsync();
    }

    [Test]
    public async Task Wenn_ein_Agent_an_irgendeinen_anderen_Weg_mit_Koerper_zeitpunkt_sendet_dann_400_anfrage_ungueltig_und_nichts_veraendert()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeNachtragUeberJedenWegAsync();
    }

    [Test]
    public async Task Wenn_ein_Agent_die_drei_Wege_mit_zeitpunkt_nachliest_dann_nennt_jeder_Koerperfeld_und_Codes_und_der_Kommentarweg_den_409()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeDieNachtragswegeNennenIhreCodesAsync();
    }

    [Test]
    public async Task Wenn_ein_Agent_in_irgendein_einzeiliges_Feld_Richtungs_Nullbreiten_Trenn_oder_Steuerzeichen_sendet_dann_400_mit_dem_Code_des_Felds()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeEinzeilerUeberJedesFeldAsync();
    }

    [Test]
    public async Task K2_Wenn_an_jeden_Weg_mit_Koerper_der_Koerper_mit_5_Bytes_je_Sekunde_kommt_dann_antwortet_jeder_Weg_408_und_keiner_5xx()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeTroepfelnUeberJedenWegAsync();
    }

    [Test]
    public async Task Wenn_ein_Agent_eine_Antwort_nach_der_Beschreibung_liest_dann_passt_ihr_Schema_zur_echten_Antwort()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.RichteEinAsync();
        await instanz.PruefeAntwortschemasAsync();
    }

    [Test]
    public async Task Wenn_ein_Agent_eine_Abweisung_erhaelt_dann_steht_ihr_Code_in_der_Beschreibung_des_Wegs()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.RichteEinAsync();
        await instanz.PruefeAbweisungenAsync();
    }

    [Test]
    public async Task Wenn_ein_Mensch_die_Beschreibung_liest_dann_sind_Statustexte_und_Ortsangaben_deutsch()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeDeutscheTexteAsync();
    }

    [Test]
    public async Task Wenn_ein_Agent_die_kurze_Liste_liest_dann_ist_sie_knapp_und_ordinal_geordnet()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeWeglisteAsync();
    }

    [Test]
    public async Task Wenn_ein_Mensch_die_Seite_liest_dann_uebertraegt_sie_nur_lokale_Inhalte_ohne_Skript()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.RichteEinAsync();
        await instanz.PruefeSeiteAsync();
    }

    [Test]
    public async Task Wenn_viele_Aufrufer_gleichzeitig_zum_ersten_Mal_lesen_dann_wird_die_Beschreibung_einmal_gebaut()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeGleichzeitigenErstenAufrufAsync();
    }

    [Test]
    public async Task Wenn_viele_Aufrufer_die_Beschreibung_lesen_dann_bleibt_sie_klein_und_wird_einmal_ohne_Host_gebaut()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefeEinmaligenBauAsync();
    }

    [Test]
    [Category("Browser")]
    public async Task Wenn_ein_Mensch_die_Seite_auf_dem_Handy_liest_dann_liegt_die_Pfadueberschrift_vollstaendig_im_sichtbaren_Bereich()
    {
        await using var instanz = await Beschreibungspruefung.StarteAsync();
        await instanz.PruefePfadueberschriftenAufSchmalenSeitenAsync();
    }
}
