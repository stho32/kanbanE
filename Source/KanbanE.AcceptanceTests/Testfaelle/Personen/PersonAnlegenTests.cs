using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

[TestFixture]
[Category("Akzeptanz")]
public sealed class PersonAnlegenTests
{
    [Test]
    public async Task Wenn_Mi_und_Jb_Personen_anlegen_dann_entstehen_ein_Agent_und_ein_Mensch_ohne_Benutzer()
    {
        await using var anlegen = await PersonAnlegen.GegebenEingerichtetMitMiUndJbAsync();
        Assert.That(await anlegen.ZaehleAsync(), Is.EqualTo((3, 3)));

        var agent = await anlegen.WennMiAnlegtAsync("entw", "Entwickler", "agent");
        var mensch = await anlegen.WennJbAnlegtAsync("pk", "  Petra Klein  ", "human");

        PersonenApi.PruefeAngelegt(agent, "entw", "Entwickler", "agent");
        PersonenApi.PruefeAngelegt(mensch, "pk", "Petra Klein", "human");
        Assert.That(await anlegen.ZaehleAsync(), Is.EqualTo((5, 3)));
        Assert.That((await anlegen.PersonenMitKuerzelAsync("entw")).Select(p => (p.Art, p.AngelegtVon)),
            Is.EqualTo(new[] { ((byte)2, "mi") }));
        Assert.That((await anlegen.PersonenMitKuerzelAsync("pk")).Select(p => (p.Art, p.AngelegtVon)),
            Is.EqualTo(new[] { ((byte)1, "jb") }));
        await anlegen.DannKannEinAbgebildeterMenschSichNichtAnmeldenAsync();
        await anlegen.DannBleibtDieArtUnveraendertAsync();
    }

    [Test]
    public async Task Wenn_ein_Kuerzel_vergeben_ist_dann_entsteht_keine_zweite_Person_oder_ein_Benutzer()
    {
        await using var anlegen = await PersonAnlegen.GegebenEingerichtetMitMiUndJbAsync();
        var angelegt = await anlegen.WennMiAnlegtAsync("entw", "Entwickler", "agent");
        PersonenApi.PruefeAngelegt(angelegt, "entw", "Entwickler", "agent");

        foreach (var kuerzel in new[] { "entw", "sa", "jb" })
        {
            var doppelt = await anlegen.WennMiAnlegtAsync(kuerzel, "Andere Person", "human");
            PersonenApi.PruefeAbgewiesen(doppelt, 409, "person.kuerzel-vergeben");
            Assert.That(await anlegen.ZaehleAsync(), Is.EqualTo((4, 3)));
        }

        var benutzer = await anlegen.WennSuperadminBenutzerAnlegtAsync("neuer", "entw");
        PersonenApi.PruefeAbgewiesen(benutzer, 409, "benutzer.kuerzel-vergeben");
        Assert.That(await anlegen.ZaehleAsync(), Is.EqualTo((4, 3)));
        var frei = await anlegen.WennSuperadminBenutzerAnlegtAsync("neuer", "frei");
        Assert.That(frei.Status, Is.EqualTo(201), frei.Inhalt);
    }

    [Test]
    public async Task Wenn_Angaben_ungueltig_sind_dann_zaehlt_der_erste_Fehler_und_nichts_entsteht()
    {
        await using var anlegen = await PersonAnlegen.GegebenEingerichtetMitMiUndJbAsync();
        var faelle = new[]
        {
            ("""{"kuerzel":"Entwickler1","name":"Probe","art":"agent"}""", "kuerzel.ungueltig"),
            ("""{"kuerzel":"X","name":"","art":"bot"}""", "kuerzel.ungueltig"),
            ("""{"kuerzel":"probe","name":"","art":"bot"}""", "name.ungueltig"),
            ("""{"kuerzel":"probe","name":"Probe","art":"bot"}""", "art.ungueltig"),
            ("""{"kuerzel":"probe","name":"Probe","art":"agent","aktiv":true}""", "anfrage.ungueltig"),
            ("""{"kuerzel":"probe","name":"Probe"}""", "anfrage.ungueltig"),
            ("""{"kuerzel":"probe","name":"Probe","art":2}""", "anfrage.ungueltig"),
            ("""{"kuerzel":"probe","name":"Probe","art":"agent","art":"human"}""", "anfrage.ungueltig")
        };
        foreach (var (angaben, fehler) in faelle)
        {
            var antwort = await anlegen.WennMiRohangabenSendetAsync(angaben);
            PersonenApi.PruefeAbgewiesen(antwort, 400, fehler);
            Assert.That(await anlegen.ZaehleAsync(), Is.EqualTo((3, 3)));
        }
        var name = new string('a', 198) + "𝄞";
        var grenzwert = await anlegen.WennMiAnlegtAsync("a1b2c3d4", name, "human");
        PersonenApi.PruefeAngelegt(grenzwert, "a1b2c3d4", name, "human");
    }

    [Test]
    public async Task Wenn_Sitzung_Inhaltstyp_oder_Koerpergroesse_nicht_stimmen_dann_wird_nichts_angelegt()
    {
        await using var anlegen = await PersonAnlegen.GegebenEingerichtetMitMiUndJbAsync();
        await anlegen.DannIstDieZugangsgrenzeWirksamAsync();
    }

    [Test]
    public async Task Wenn_die_tausendste_Person_angelegt_ist_dann_darf_nur_noch_ein_Benutzer_hinzu()
    {
        await using var anlegen = await PersonAnlegen.GegebenEingerichtetMitMiUndJbAsync();
        await anlegen.Gegeben999PersonenAsync();

        var letzte = await anlegen.WennMiAnlegtAsync("letzte", "Letzte Person", "human");
        PersonenApi.PruefeAngelegt(letzte, "letzte", "Letzte Person", "human");
        var zuViel = await anlegen.WennMiAnlegtAsync("weitere", "Weitere Person", "agent");
        PersonenApi.PruefeAbgewiesen(zuViel, 409, "person.zu-viele");
        Assert.That(await anlegen.ZaehleAsync(), Is.EqualTo((1000, 3)));
        var benutzer = await anlegen.WennSuperadminBenutzerAnlegtAsync("tk", "tk");
        Assert.That(benutzer.Status, Is.EqualTo(201), benutzer.Inhalt);
        Assert.That(await anlegen.ZaehleAsync(), Is.EqualTo((1001, 4)));
    }

    [Test]
    public async Task Wenn_derselbe_Name_bei_Erfolg_und_Abweisung_gesendet_wird_dann_steht_er_nicht_im_Protokoll()
    {
        await using var anlegen = await PersonAnlegen.GegebenEingerichtetMitMiUndJbAsync();
        const string marke = "Marke7Q";

        PersonenApi.PruefeAngelegt(await anlegen.WennMiAnlegtAsync("entw", marke, "agent"), "entw", marke, "agent");
        PersonenApi.PruefeAbgewiesen(await anlegen.WennMiAnlegtAsync("entw", marke, "agent"), 409, "person.kuerzel-vergeben");
        PersonenApi.PruefeAbgewiesen(await anlegen.WennMiAnlegtAsync("ENTW", marke, "agent"), 400, "kuerzel.ungueltig");
        await anlegen.DannStehenNurKennungenImProtokollAsync(marke);
    }

    [Test]
    public async Task Wenn_ein_Name_Fremdtext_enthaelt_dann_bleibt_er_ein_unveraenderter_Textwert()
    {
        await using var anlegen = await PersonAnlegen.GegebenEingerichtetMitMiUndJbAsync();
        const string name = "<b>Beschriftung</b>";
        var mensch = await anlegen.WennJbAnlegtAsync("text", name, "human");
        PersonenApi.PruefeAngelegt(mensch, "text", name, "human");
        Assert.That((await anlegen.PersonenMitKuerzelAsync("text")).Select(p => p.Name), Is.EqualTo(new[] { name }));
    }
}
