using KanbanE.AcceptanceTests.Testsprache.Eingeladener;

namespace KanbanE.AcceptanceTests.Testfaelle.Eingeladener;

// I0089 F0101 (R00133 US-1, US-2, ADR-0088, Angriffsmatrix I0089 Teil 2): Allquantor über die Wege der Beschreibung, Testebene API gegen das echte Programm.
[TestFixture]
[Category("Akzeptanz")]
public class EingeladenerSiehtNurTests
{
    [Test]
    public async Task Wenn_jb_nur_eingeladen_ist_dann_bekommt_er_auf_jedem_Board_und_Aufgabenweg_mit_Sitzung_und_Key_403_und_der_Stand_bleibt_und_mi_gelingt_derselbe_Aufruf()
    {
        await using var welt = await Eingeladenenwelt.GegebenAsync();
        await new EingeladenerSchreibtNie(welt).PruefeJedenBoardUndAufgabenwegAsync();
    }

    [Test]
    public async Task Wenn_jb_nur_eingeladen_ist_dann_bekommt_er_auf_jedem_Instanzweg_mit_Sitzung_und_Key_403()
    {
        await using var welt = await Eingeladenenwelt.GegebenAsync();
        await new EingeladenerSchreibtNie(welt).PruefeJedenInstanzwegAsync();
    }

    [Test]
    public async Task Wenn_eine_Aufgabe_auf_zwei_Boards_liegt_und_jb_nur_auf_einem_bearbeiten_darf_dann_aendert_er_die_Aufgabe_aber_nicht_das_Board_auf_dem_er_eingeladen_ist()
    {
        await using var welt = await Eingeladenenwelt.GegebenAsync();
        await new Kontrollfaelle(welt).PruefeGemischtAsync();
    }

    [Test]
    public async Task Wenn_jb_von_bearbeiten_auf_eingeladen_herabgestuft_wird_dann_bekommt_er_mit_Sitzung_und_Key_sofort_403()
    {
        await using var welt = await Eingeladenenwelt.GegebenAsync();
        await new Kontrollfaelle(welt).PruefeHerabstufungWirktSofortAsync();
    }

    [Test]
    public async Task Wenn_jb_nur_eingeladen_ist_dann_bietet_keine_der_zehn_Sichten_eine_Aktion_zum_Aendern_und_der_Server_sieht_keinen_schreibenden_Aufruf()
    {
        await using var welt = await Eingeladenenwelt.GegebenAsync();
        await new Sichtabtastung(welt).PruefeEingeladenenAufAllenSichtenAsync();
    }

    [Test]
    public async Task Wenn_mi_Administratorin_ist_dann_loest_dieselbe_Abtastung_auf_jeder_der_zehn_Sichten_einen_schreibenden_Aufruf_aus()
    {
        await using var welt = await Eingeladenenwelt.GegebenAsync();
        await new Sichtabtastung(welt).PruefePositivkontrolleAlsAdministratorinAsync();
    }

    [Test]
    public async Task Wenn_die_Probesicht_einen_sichtbaren_schreibenden_Knopf_hat_dann_zaehlt_die_Abtastung_einen_Aufruf_und_beim_versteckten_Knopf_keinen()
    {
        await using var welt = await Eingeladenenwelt.GegebenAsync();
        await new Sichtabtastung(welt).PruefeAbtasterAnDerProbesichtAsync();
    }

    [Test]
    public async Task Wenn_jb_nur_bearbeiten_darf_dann_bekommt_er_auf_den_drei_Nachtragswegen_403_und_der_Stand_bleibt_und_mi_gelingt_der_Nachtrag()
    {
        await using var welt = await Eingeladenenwelt.GegebenAsync();
        await new Kontrollfaelle(welt).PruefeNachtragBrauchtAdministratorAsync();
    }

    [Test]
    public async Task Wenn_jb_und_mi_Fenstertasten_druecken_dann_schreibt_nur_mi_einmal()
    {
        await using var welt = await Eingeladenenwelt.GegebenAsync();
        await new Sichtabtastung(welt).PruefeFenstertastenAsync();
    }
}
