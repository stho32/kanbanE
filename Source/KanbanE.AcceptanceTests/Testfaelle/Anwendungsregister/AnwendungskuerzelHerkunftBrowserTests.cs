using KanbanE.AcceptanceTests.Testsprache.Aufgaben;

namespace KanbanE.AcceptanceTests.Testfaelle.Anwendungsregister;

[TestFixture, Category("Akzeptanz"), Category("Browser")]
public sealed class AnwendungskuerzelHerkunftBrowserTests
{
    [Test]
    public async Task O5_Wenn_das_offene_Fenster_mit_altem_Kuerzel_entfernt_dann_liest_es_nach_ohne_erneut_zu_entfernen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieAnwendungAsync("kd", "kanbanD");
        await fall.GegebenDieHerkunftAsync(fall.Login, "kd:I0007");
        await using var seite = await fall.GegebenMiImBrowserAsync(AufgabeLesen.Fensteradresse(fall.Login), "board");
        var herkunft = seite.Herkunft;
        await herkunft.SperreDenStromAsync();
        await seite.LadeNeuAsync();
        await herkunft.ZeigtAsync("kd:I0007");

        await fall.WennDerSuperadminDasAnwendungskuerzelWechseltAsync("kd", "kx");
        await herkunft.ZeigtAsync("kd:I0007");
        herkunft.VergissAnfragen();
        var status = await herkunft.WennEntferntWirdDannAntwortstatusAsync("kd:I0007");

        Assert.That(status, Is.EqualTo(400));
        await herkunft.MeldungAsync("Diese Herkunft konnte unter dem bisherigen Anwendungskürzel nicht entfernt werden.");
        await herkunft.ZeigtAsync("kx:I0007");
        herkunft.ErwarteNurDiesenEntfernversuch(fall.Login, "kd:I0007");
        await seite.Aufgabenfenster.IstOffenAsync();
    }
}
