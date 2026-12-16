using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Agenten;

namespace KanbanE.AcceptanceTests.Testfaelle.Spaltenwechsel;

// B1635 (R00157; Angriffsmatrix I0043 A4, F2): der Agent `entw` legt über den Key von mi eine Aufgabe an; die Wechsel nennen `person` entw und `ueber` mi. Der Kopf X-KanbanE-Wer
// ändert nur die handelnde Person, nie die Sichtbarkeit: dieselbe Antwort mit und ohne Kopf, und ein unbekanntes Board bleibt 404 mit dem Kopf wie ohne.
[TestFixture]
[Category("Akzeptanz")]
public sealed class SpaltenwechselAlsAgentTests
{
    private const string Weg = "/api/boards/entwicklung/spaltenwechsel";

    [Test]
    public async Task F2_Wenn_entw_ueber_den_Key_von_mi_eine_Aufgabe_anlegt_dann_nennt_der_Wechsel_person_entw_und_ueber_mi_und_der_Kopf_aendert_die_Sicht_nicht()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var angelegt = await fall.LegeAufgabeAnAsync("Agentenarbeit", "entw");
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);

        var ohneKopf = await fall.RufeAsync("GET", Weg, null);
        var mitKopf = await fall.RufeAsync("GET", Weg, null, "entw");
        var mitEigenemKuerzel = await fall.RufeAsync("GET", Weg, null, "mi");

        Assert.That(ohneKopf.Status, Is.EqualTo(200), ohneKopf.Inhalt);
        Assert.That(mitKopf.Inhalt, Is.EqualTo(ohneKopf.Inhalt), "der Kopf ändert die Sicht nicht");
        Assert.That(mitEigenemKuerzel.Inhalt, Is.EqualTo(ohneKopf.Inhalt));
        var wechsel = JsonDocument.Parse(ohneKopf.Inhalt).RootElement.GetProperty("wechsel").EnumerateArray()
            .Single(zeile => zeile.GetProperty("aufgabe").GetProperty("titel").GetString() == "Agentenarbeit");
        Assert.That(wechsel.GetProperty("person").GetProperty("kuerzel").GetString(), Is.EqualTo("entw"));
        Assert.That(wechsel.GetProperty("ueber").GetProperty("kuerzel").GetString(), Is.EqualTo("mi"));
        Assert.That(ohneKopf.Inhalt, Does.Not.Contain("anmeldename").And.Not.Contain("benutzerId"));
    }

    [Test]
    public async Task A4_Wenn_der_Kopf_eine_fremde_Person_nennt_oder_das_Board_unbekannt_ist_dann_sind_403_und_404_wie_an_jedem_Weg()
    {
        await using var fall = await AlsAgent.GegebenAsync();

        var fremd = await fall.RufeAsync("GET", Weg, null, "jb");
        var unbekannt = await fall.RufeAsync("GET", "/api/boards/gibt-es-nicht/spaltenwechsel", null, "entw");
        var unbekanntOhne = await fall.RufeAsync("GET", "/api/boards/gibt-es-nicht/spaltenwechsel", null);

        Assert.That((fremd.Status, fremd.Inhalt), Is.EqualTo((403, "{\"fehler\":\"wer.keine-vertretung\"}")), "Anmeldung und Kopf vor Form und Board");
        Assert.That(unbekannt.Status, Is.EqualTo(404), unbekannt.Inhalt);
        Assert.That(unbekannt.Inhalt, Is.EqualTo(unbekanntOhne.Inhalt));
    }
}
