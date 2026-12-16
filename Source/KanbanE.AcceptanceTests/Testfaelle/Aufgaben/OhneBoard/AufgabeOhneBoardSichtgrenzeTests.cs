using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben.OhneBoard;

// B1603 (R00154, ADR-0108 Festlegung 6, ADR-0112; Angriffsmatrix I0098 S1–S4): eine Aufgabe ohne Board sieht nur der Superadmin. Der Anleger selbst, jeder andere und
// jeder Weg mit der GUID bekommen dieselbe Antwort wie für eine unbekannte GUID, Byte für Byte; erst der erste Platz öffnet die Aufgabe für die Leser des Boards (I0129).
[TestFixture]
[Category("Akzeptanz")]
public sealed class AufgabeOhneBoardSichtgrenzeTests
{
    [Test]
    public async Task Wenn_mi_eine_Aufgabe_ohne_Board_anlegt_dann_sieht_sie_nur_der_Superadmin_und_jeder_andere_bekommt_die_Antwort_der_unbekannten_GUID()
    {
        await using var fall = await AufgabeOhneBoard.GegebenMiAsync();
        var angelegt = await fall.WennMiOhneBoardAnlegtAsync("""{"titel":"Gedanke","zustaendige":["mi"]}""");
        var id = AufgabeOhneBoard.IdAus(angelegt);
        var unbekannt = Guid.NewGuid();
        var api = new AufgabeApi(fall.Fall.Instanz);
        var mi = await fall.Fall.MiAsync();
        var jb = await fall.Fall.JbAsync();

        var alsMi = await api.LiesAsync(mi, id.ToString());
        var alsJb = await api.LiesAsync(jb, id.ToString());
        var unbekanntAlsMi = await api.LiesAsync(mi, unbekannt.ToString());
        var alsSuperadmin = await api.LiesAsync(fall.Fall.Superadmin, id.ToString());

        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        Assert.That(alsMi.Status, Is.EqualTo(404), "auch der Anleger sieht die Aufgabe nicht, bis sie auf einem Board liegt");
        Assert.That(alsMi.Inhalt, Is.EqualTo(unbekanntAlsMi.Inhalt), "byte-gleich zur unbekannten GUID");
        Assert.That(alsJb.Status, Is.EqualTo(404));
        Assert.That(alsJb.Inhalt, Is.EqualTo(unbekanntAlsMi.Inhalt));
        Assert.That(alsSuperadmin.Status, Is.EqualTo(200), alsSuperadmin.Inhalt);
        using var json = JsonDocument.Parse(alsSuperadmin.Inhalt);
        Assert.That(json.RootElement.GetProperty("titel").GetString(), Is.EqualTo("Gedanke"));
        Assert.That(json.RootElement.GetProperty("boards").GetArrayLength(), Is.EqualTo(0), "kein Board, kein Platz");
    }

    [Test]
    public async Task Wenn_eine_Aufgabe_ohne_Board_existiert_dann_steht_sie_nicht_in_der_Liste_des_Anlegers_und_wer_aendern_will_bekommt_404_und_nichts_aendert_sich()
    {
        await using var fall = await AufgabeOhneBoard.GegebenMiAsync();
        var id = AufgabeOhneBoard.IdAus(await fall.WennMiOhneBoardAnlegtAsync("""{"titel":"Gedanke","zustaendige":["mi"]}"""));
        var api = new AufgabeApi(fall.Fall.Instanz);
        var mi = await fall.Fall.MiAsync();
        var vorher = await fall.BestandAsync();

        var liste = await api.LiesListeAsync(mi, "");
        var aendern = await api.RufeKennungMitMethodeAsync(HttpMethod.Patch, mi, id.ToString(), """{"titel":"Anders"}""");
        var kommentar = await api.RufeKennungMitMethodeAsync(HttpMethod.Post, mi, id + "/kommentare", """{"text":"Hallo"}""");

        Assert.That(liste.Status, Is.EqualTo(200), liste.Inhalt);
        Assert.That(liste.Inhalt, Does.Not.Contain(id.ToString()), "die Liste des Anlegers zeigt die Aufgabe ohne Board nicht");
        Assert.That(aendern.Status, Is.EqualTo(404), aendern.Inhalt);
        Assert.That(kommentar.Status, Is.EqualTo(404), kommentar.Inhalt);
        Assert.That(await fall.ZustandAsync(id), Is.EqualTo("Gedanke|ohne|0|mi"), "unverändert");
        Assert.That(await fall.BestandAsync(), Is.EqualTo(vorher));
    }
}
