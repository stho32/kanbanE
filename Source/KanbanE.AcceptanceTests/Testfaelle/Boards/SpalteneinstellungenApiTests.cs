using KanbanE.AcceptanceTests.Testsprache.Boards;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

// R00149 (I0076, ADR-0103): die Einstellungen einer Spalte über die API setzen — Teilweg, Wertregeln, Abweisungsfolge, Körpergrenze, Key und Weckruf.
// Die Wettläufe stehen in den Integrationstests.
[TestFixture]
[Category("Akzeptanz")]
public sealed class SpalteneinstellungenApiTests
{
    [Test]
    public async Task Wenn_Mi_die_fuenf_Werte_setzt_dann_nennt_die_Antwort_den_Stand_und_alle_Lesenden_sehen_ihn()
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();

        await welt.DannSetztMiDieFuenfWerteUndAlleLesendenSehenSieAsync();
    }

    [Test]
    public async Task Wenn_ein_Wert_ungueltig_ist_dann_gilt_die_Feldreihenfolge_und_nichts_wird_geschrieben()
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();

        await welt.DannGeltenDieWertregelnInDerFeldreihenfolgeUndNichtsWirdGeschriebenAsync();
    }

    [Test]
    public async Task Wenn_Fremde_Bearbeiter_Keys_oder_unbekannte_Spalten_einstellen_wollen_dann_gilt_die_Folge_der_Abweisungen()
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();

        await welt.DannGiltAnDemWegDieFolgeDerAbweisungenAsync();
    }

    [Test]
    public async Task Wenn_der_Koerper_zu_gross_oder_kein_JSON_ist_dann_gelten_die_Grenzen()
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();

        await welt.DannGeltenKoerpergrenzeInhaltstypUndFormAsync();
    }

    [Test]
    public async Task Wenn_ein_Key_als_eigene_Person_einstellt_dann_gelingt_es()
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();

        await welt.DannBedientDerKeyDenWegAlsEigenePersonUndDerAgentNieAsync();
    }

    [Test]
    public async Task Wenn_eingestellt_wird_dann_traegt_der_Weckruf_nur_die_Id_und_das_Protokoll_keine_Werte()
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();

        await welt.DannTraegtDerWeckrufNurDieIdUndDasProtokollKeineWerteAsync();
    }

    [Test]
    public async Task Wenn_das_Board_50_Spalten_mit_vollen_Notizen_traegt_dann_wird_die_Groesse_der_Lesung_beobachtet()
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();

        await welt.DannMisstDieLesungBeiFuenfzigSpaltenMitVollenNotizenAsync();
    }

    [Test]
    public async Task Wenn_der_Weg_beschrieben_ist_dann_halten_Kurzform_und_Vollform_der_Endpunkte_ihre_Grenzen()
    {
        await using var welt = await Spalteneinstellen.GegebenEntwicklungAsync();

        await welt.DannHaeltDieEndpunktbeschreibungIhreGrenzenAsync();
    }
}
