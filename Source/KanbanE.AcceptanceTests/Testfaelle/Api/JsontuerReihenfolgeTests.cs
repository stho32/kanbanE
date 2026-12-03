using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Api;

// Angriffsmatrix I0207 D7, D9, D10: die Tür kommt nie vor Sitzungspflicht, Passwortpflicht und abgeschlossener Einrichtung.
[TestFixture]
[Category("Akzeptanz")]
public sealed class JsontuerReihenfolgeTests
{
    private const string Json = "application/json";

    [Test]
    public async Task Wenn_der_Superadmin_mit_Key_einen_kaputten_Key_anlegt_dann_403_Sitzung_erforderlich()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var angelegt = await fall.Instanz.SendeAsync(new Apianfrage(HttpMethod.Post, ApiKeyApi.Keys, """{"name":"Superadmin-Probe"}""", Json,
            fall.Superadmin));
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        using var key = JsonDocument.Parse(angelegt.Inhalt);
        var bearer = "Bearer " + key.RootElement.GetProperty("schluessel").GetString();

        var antwort = await fall.Instanz.SendeAsync(new Apianfrage(HttpMethod.Post, ApiKeyApi.Keys, """{"\ud83d":"a","name":"x"}""", Json,
            Autorisierung: bearer));

        AufgabeAnlegen.DannWurdeAbgewiesen(antwort, 403, "anmeldung.sitzung-erforderlich");
    }

    [Test]
    public async Task Wenn_nach_der_Einrichtung_jemand_anonym_ein_kaputtes_Superadmin_Passwort_sendet_dann_401()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();

        var antwort = await fall.Instanz.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/einrichtung/superadmin", """{"passwort":"\ud800"}""", Json));

        Assert.That(antwort.Status, Is.EqualTo(401), antwort.Inhalt);
    }

    [Test]
    public async Task Wenn_jb_unter_Passwortpflicht_eine_kaputte_Aufgabe_anlegt_dann_gewinnt_die_Passwortpflicht()
    {
        await using var welt = await VergebenesPasswort.GegebenEingerichtetMitMiUndBoardAsync();
        await welt.DerSuperadminLegtJbMitDemVergebenenPasswortAnAsync();
        await welt.GegebenJbHatAufEntwicklungDieStufeAsync(2);
        var jb = await welt.JbMeldetSichMitDemVergebenenPasswortAnAsync();

        var antwort = await welt.Instanz.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/aufgaben",
            """{"titel":"\ud800","board":"entwicklung","zustaendige":["\ud800"]}""", Json, jb));

        AufgabeAnlegen.DannWurdeAbgewiesen(antwort, 403, PasswortpflichtApi.Fehlercode);
    }
}
