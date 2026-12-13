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
}
