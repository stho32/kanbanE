using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben.OhneBoard;

// B1603 (R00154, R00172, ADR-0123 Nachtrag): Ohne Board bleibt die Aufgabe für Dritte wie eine unbekannte GUID.
[TestFixture]
[Category("Akzeptanz")]
public sealed class AufgabeOhneBoardSichtgrenzeTests
{
    [Test]
    public async Task Wenn_mi_eine_Aufgabe_ohne_Board_anlegt_dann_sehen_sie_mi_und_der_Superadmin_und_jb_erhaelt_404_wie_bei_unbekannter_GUID()
    {
        await using var fall = await AufgabeOhneBoard.GegebenMiAsync();
        var angelegt = await fall.WennMiOhneBoardAnlegtAsync("""{"titel":"Gedanke","zustaendige":["mi"]}""");
        var id = AufgabeOhneBoard.IdAus(angelegt);
        var api = new AufgabeApi(fall.Fall.Instanz);
        var mi = await fall.Fall.MiAsync();
        var jb = await fall.Fall.JbAsync();

        var alsMi = await api.LiesAsync(mi, id.ToString());
        var alsSuperadmin = await api.LiesAsync(fall.Fall.Superadmin, id.ToString());

        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        foreach (var antwort in new[] { alsMi, alsSuperadmin })
        {
            var aufgabe = AufgabeLesen.DannIstGelesen(antwort);
            Assert.That(aufgabe.GetProperty("id").GetGuid(), Is.EqualTo(id));
            Assert.That(aufgabe.GetProperty("titel").GetString(), Is.EqualTo("Gedanke"));
            Assert.That(aufgabe.GetProperty("boards").GetArrayLength(), Is.Zero);
        }

        var alsJb = await api.LiesAsync(jb, id.ToString());
        var unbekanntAlsJb = await api.LiesAsync(jb, Guid.NewGuid().ToString());
        DannIstWieUnbekannt(alsJb, unbekanntAlsJb);
    }

    [Test]
    public async Task Wenn_mi_eine_Aufgabe_ohne_Board_anlegt_dann_steht_sie_in_ihrer_Liste_und_jb_kann_sie_weder_aendern_noch_kommentieren()
    {
        await using var fall = await AufgabeOhneBoard.GegebenMiAsync();
        var id = AufgabeOhneBoard.IdAus(await fall.WennMiOhneBoardAnlegtAsync("""{"titel":"Gedanke","zustaendige":["mi"]}"""));
        var api = new AufgabeApi(fall.Fall.Instanz);
        var mi = await fall.Fall.MiAsync();
        var jb = await fall.Fall.JbAsync();

        foreach (var filter in new[] { "", "?ohneboard=ja" })
        {
            var liste = AufgabeLesen.DannIstGelesen(await api.LiesListeAsync(mi, filter));
            var kennungen = liste.GetProperty("aufgaben").EnumerateArray().Select(eintrag => eintrag.GetProperty("aufgabe").GetGuid()).ToArray();
            Assert.That(kennungen, Does.Contain(id));
            var fremdeListe = AufgabeLesen.DannIstGelesen(await api.LiesListeAsync(jb, filter));
            Assert.That(fremdeListe.GetProperty("aufgaben").GetArrayLength(), Is.Zero);
        }

        var vorher = await fall.BestandAsync();
        var unbekannt = Guid.NewGuid();
        const string aenderung = """{"titel":"Anders"}""";
        const string kommentar = """{"text":"Hallo"}""";
        DannIstWieUnbekannt(await api.RufeKennungMitMethodeAsync(HttpMethod.Patch, jb, id.ToString(), aenderung),
            await api.RufeKennungMitMethodeAsync(HttpMethod.Patch, jb, unbekannt.ToString(), aenderung));
        DannIstWieUnbekannt(await api.RufeKennungMitMethodeAsync(HttpMethod.Post, jb, id + "/kommentare", kommentar),
            await api.RufeKennungMitMethodeAsync(HttpMethod.Post, jb, unbekannt + "/kommentare", kommentar));
        Assert.That(await fall.ZustandAsync(id), Is.EqualTo("Gedanke|ohne|0|mi"), "unverändert");
        Assert.That(await fall.BestandAsync(), Is.EqualTo(vorher));
    }

    private static void DannIstWieUnbekannt(Apiantwort fremd, Apiantwort unbekannt)
    {
        Assert.That(fremd.Status, Is.EqualTo(404), fremd.Inhalt);
        Assert.That(unbekannt.Status, Is.EqualTo(404), unbekannt.Inhalt);
        Assert.That(fremd.Koerperbytes.ToArray(), Is.EqualTo(unbekannt.Koerperbytes.ToArray()));
    }
}
