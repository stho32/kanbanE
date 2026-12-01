using KanbanE.AcceptanceTests.Testsprache.Personen;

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

        await anlegen.MiLegtPersonAnAsync("entw", "Entwickler", "agent");
        await anlegen.JbLegtMenschenAnAsync("pk", "  Petra Klein  ", "Petra Klein");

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
        await anlegen.MiLegtPersonAnAsync("entw", "Entwickler", "agent");

        foreach (var kuerzel in new[] { "entw", "sa", "jb" })
        {
            await anlegen.MiKannPersonWegenKonfliktNichtAnlegenAsync(kuerzel, "Andere Person", "human", "person.kuerzel-vergeben");
            Assert.That(await anlegen.ZaehleAsync(), Is.EqualTo((4, 3)));
        }

        await anlegen.SuperadminKannBenutzerMitVergebenemKuerzelNichtAnlegenAsync("neuer", "entw");
        Assert.That(await anlegen.ZaehleAsync(), Is.EqualTo((4, 3)));
        await anlegen.SuperadminLegtBenutzerAnAsync("neuer", "frei");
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
            ("""{"kuerzel":"probe","name":"Probe","art":"agent","art":"human"}""", "anfrage.ungueltig"),
            ("[]", "anfrage.ungueltig"),
            ("{", "anfrage.ungueltig")
        };
        foreach (var (angaben, fehler) in faelle)
        {
            await anlegen.MiWirdWegenDerAngabenAbgewiesenAsync(angaben, fehler);
            Assert.That(await anlegen.ZaehleAsync(), Is.EqualTo((3, 3)));
        }
        var name = new string('a', 198) + "𝄞";
        await anlegen.MiLegtPersonAnAsync("a1b2c3d4", name, "human");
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

        await anlegen.MiLegtPersonAnAsync("letzte", "Letzte Person", "human");
        await anlegen.MiKannPersonWegenKonfliktNichtAnlegenAsync("weitere", "Weitere Person", "agent", "person.zu-viele");
        Assert.That(await anlegen.ZaehleAsync(), Is.EqualTo((1000, 3)));
        await anlegen.SuperadminLegtBenutzerAnAsync("tk", "tk");
        Assert.That(await anlegen.ZaehleAsync(), Is.EqualTo((1001, 4)));
    }

    [Test]
    public async Task Wenn_derselbe_Name_bei_Erfolg_und_Abweisung_gesendet_wird_dann_steht_er_nicht_im_Protokoll()
    {
        await using var anlegen = await PersonAnlegen.GegebenEingerichtetMitMiUndJbAsync();
        const string marke = "Marke7Q";

        await anlegen.MiLegtPersonAnAsync("entw", marke, "agent");
        await anlegen.MiKannPersonWegenKonfliktNichtAnlegenAsync("entw", marke, "agent", "person.kuerzel-vergeben");
        await anlegen.MiWirdWegenDerAngabenAbgewiesenAsync("ENTW", marke, "agent", "kuerzel.ungueltig");
        await anlegen.DannStehenNurKennungenImProtokollAsync(marke);
    }

    [Test]
    public async Task Wenn_ein_Name_Fremdtext_enthaelt_dann_bleibt_er_ein_unveraenderter_Textwert()
    {
        await using var anlegen = await PersonAnlegen.GegebenEingerichtetMitMiUndJbAsync();
        const string name = "<b>Beschriftung</b>";
        await anlegen.JbLegtMenschenAnAsync("text", name, name);
        Assert.That((await anlegen.PersonenMitKuerzelAsync("text")).Select(p => p.Name), Is.EqualTo(new[] { name }));
    }
}
