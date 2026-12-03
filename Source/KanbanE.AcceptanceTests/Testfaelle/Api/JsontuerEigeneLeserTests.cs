using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;
using KanbanE.AcceptanceTests.Testsprache.Keys;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Api.Koerper;

namespace KanbanE.AcceptanceTests.Testfaelle.Api;

// R00060 K2, K3 und Angriffsmatrix I0207 F: Wege, die nicht über Jsonanfrage.Textfeld lesen, gehen trotzdem durch die Tür.
[TestFixture]
[Category("Akzeptanz")]
public sealed class JsontuerEigeneLeserTests
{
    private const string AnfrageUngueltig = "anfrage.ungueltig";

    [Test]
    public async Task Wenn_mi_einen_Key_mit_kaputtem_Feldnamen_vor_oder_hinter_name_anlegt_dann_400_und_mi_hat_weiter_2_Keys()
    {
        await using var keys = await EigeneKeys.GegebenEingerichtetMitMiUndJbAsync();
        await keys.MiLegtKeyAnAsync("factory");
        await keys.MiLegtKeyAnAsync("zweiter");

        await keys.DannWeistDieAnlageEinenFeldnamenMitErsatzzeichenAbAsync();
    }

    [Test]
    public async Task Wenn_mi_ein_Recht_mit_kaputter_Stufe_kaputtem_Feldnamen_oder_rohen_Bytes_setzt_dann_400_und_das_Recht_bleibt()
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await vergabe.GegebenHatAsync("jb", "eingeladen");
        var vorher = await vergabe.ZustandAsync();
        byte[][] koerper =
        [
            Text("""{"stufe":"\ud800"}"""),
            Text("""{"\ud83d":"eingeladen"}"""),
            MitRohenBytes("{\"stufe\":\"", "ED A0 80", "\"}")
        ];

        foreach (var inhalt in koerper)
        {
            var antwort = await vergabe.SendeAsync(new Apianfrage(HttpMethod.Put, RechteApi.Einzelweg(Rechtevergabe.Board, "jb"),
                Inhaltstyp: "application/json", Cookie: vergabe.Cookie("mi"), Inhaltsbytes: inhalt));
            Rechtevergabe.DannAbgewiesen(antwort, 400, AnfrageUngueltig);
        }

        Assert.That(await vergabe.ZustandAsync(), Is.EqualTo(vorher));
        Assert.That((await vergabe.WennGibtAsync("mi", "jb", "bearbeiten")).Status, Is.EqualTo(200), "Positivkontrolle");
    }

    [Test]
    public async Task Wenn_mi_eine_Aufgabe_mit_Ersatzzeichen_in_irgendeinem_Feld_oder_Feldnamen_aendert_dann_400_und_Stand_1_ohne_Historie()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        await fall.GegebenDieVorgabeBugUndFeatureAsync();
        var mi = await fall.MiAsync();
        var felder = await fall.FelderbestandVonAsync(fall.Login);
        var beschreibung = await fall.BestandVonAsync(fall.Login);
        string[] koerper =
        [
            """{"titel":"\ud83d"}""", """{"titel":"a\ude00"}""", """{"labels":["\ud83d"]}""", """{"klasse":"\ud83d"}""",
            """{"faellig":"2026-12-2\ud83d"}""", """{"beschreibung":"\ud83d","version":1}""", """{"beschreibung":"\ude00\ud83d","version":1}""",
            """{"\ud83d":"a"}""", """{"titel":"Neu","\ud83d":1}"""
        ];

        foreach (var inhalt in koerper)
        {
            var antwort = await fall.WennRohGesendetWirdAsync(mi, fall.Login, inhalt);
            Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((400, """{"fehler":"anfrage.ungueltig"}""")), inhalt);
        }

        Assert.That(await fall.FelderbestandVonAsync(fall.Login), Is.EqualTo(felder));
        Assert.That(await fall.BestandVonAsync(fall.Login), Is.EqualTo(beschreibung));
        var nullzeichen = await fall.WennRohGesendetWirdAsync(mi, fall.Login, """{"beschreibung":"a\u0000","version":1}""");
        Assert.That((nullzeichen.Status, nullzeichen.Inhalt), Is.EqualTo((400, """{"fehler":"beschreibung.ungueltig"}""")), "F4 U+0000 bleibt Feldcode");
    }

    [Test]
    public async Task Wenn_st_den_Info_Text_mit_einem_Ersatzzeichen_setzt_dann_400_und_der_Text_bleibt_Hallo()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var mi = await board.MiAsync();
        var hallo = await board.WennInfoGesetztWirdAsync(mi, """{"text":"Hallo"}""");
        Assert.That(hallo.Status, Is.EqualTo(200), hallo.Inhalt);
        var vorher = (await board.WennInfoGelesenWirdAsync(mi)).Inhalt;

        foreach (var inhalt in new[] { """{"text":"\ud83d"}""", """{"text":"\udc00"}""", """{"text":"\ude00\ud83d"}""", """{"\ud83d":1,"text":"x"}""" })
        {
            AufgabeAnlegen.DannWurdeAbgewiesen(await board.WennInfoGesetztWirdAsync(mi, inhalt), 400, AnfrageUngueltig);
        }

        var nullzeichen = await board.WennInfoGesetztWirdAsync(mi, """{"text":"a\u0000"}""");
        AufgabeAnlegen.DannWurdeAbgewiesen(nullzeichen, 400, "info.text-ungueltig");
        Assert.That((await board.WennInfoGelesenWirdAsync(mi)).Inhalt, Is.EqualTo(vorher));
    }
}
