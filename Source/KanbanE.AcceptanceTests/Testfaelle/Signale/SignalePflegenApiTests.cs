using static KanbanE.AcceptanceTests.Testsprache.Signale.Signalpflege;

namespace KanbanE.AcceptanceTests.Testfaelle.Signale;

[TestFixture]
[Category("Akzeptanz")]
public sealed class SignalePflegenApiTests
{
    [Test]
    public async Task Anlegen_und_umbenennen_erhaelt_die_Anlegereihenfolge()
    {
        await using var pflege = await GegebenEingerichteteInstanzAsync();
        Assert.That(await pflege.LiesAsync(), Is.EqualTo(new[] { Faellig }));
        Assert.That((await pflege.LegeAnAsync(Fragen)).Status, Is.EqualTo(201));
        Assert.That((await pflege.LegeAnAsync(Wartet)).Status, Is.EqualTo(201));
        Assert.That(await pflege.LiesAsync(), Is.EqualTo(new[] { Fragen, Wartet, Faellig }));

        var geaendert = Fragen with { Bezeichnung = "Fragen offen", Farbe = "blue" };
        Assert.That((await pflege.AendereAsync(geaendert)).Status, Is.EqualTo(200));
        var fremdesFeld = await pflege.SendeKoerperAsync(true, """{"schluessel":"neu","bezeichnung":"Neu","farbe":"red"}""");
        ErwarteAbweisung(fremdesFeld, 400, "anfrage.ungueltig");
        Assert.That(await pflege.LiesAsync(), Is.EqualTo(new[] { geaendert, Wartet, Faellig }));
    }

    [Test]
    public async Task Entfernen_wirkt_einmal_und_protokolliert_nur_die_Kennung()
    {
        await using var pflege = await GegebenEingerichteteInstanzAsync();
        const string marke = "Markenbezeichnung-78e1";
        const string kontrollmarke = "kontrollsignal-78e1";
        Assert.That((await pflege.LegeAnAsync(Fragen with { Bezeichnung = marke })).Status, Is.EqualTo(201));
        Assert.That((await pflege.LegeAnAsync(Wartet)).Status, Is.EqualTo(201));
        Assert.That((await pflege.LegeAnAsync(Fragen with { Schluessel = kontrollmarke })).Status, Is.EqualTo(201));
        Assert.That((await pflege.AendereAsync(Fragen with { Bezeichnung = marke, Farbe = "blue" })).Status, Is.EqualTo(200));

        Assert.That((await pflege.EntferneAsync(Fragen.Schluessel)).Status, Is.EqualTo(204));
        ErwarteAbweisung(await pflege.EntferneAsync(Fragen.Schluessel), 404, "signal.unbekannt");
        Assert.That(await pflege.LiesAsync(), Is.EqualTo(new[] { Wartet, Fragen with { Schluessel = kontrollmarke }, Faellig }));
        Assert.That(await pflege.WarteAufProtokollAsync("signal.entfernt", "schluessel", Fragen.Schluessel), Is.True);
        Assert.That(await pflege.WarteAufProtokollAsync("signal.geaendert", "schluessel", Fragen.Schluessel), Is.True);
        Assert.That(await pflege.WarteAufProtokollAsync("signal.abgewiesen", "grund", "signal.unbekannt"), Is.True);
        Assert.That(pflege.Protokolltext(), Has.Some.Contains(kontrollmarke));
        Assert.That(pflege.Protokolltext(), Has.None.Contains(marke));
    }

    [Test]
    public async Task Faellig_ist_unveraenderlich_und_reservierte_Schluessel_sind_nicht_anlegbar()
    {
        await using var pflege = await GegebenEingerichteteInstanzAsync();
        ErwarteAbweisung(await pflege.EntferneAsync("due"), 409, "signal.eingebaut");
        ErwarteAbweisung(await pflege.AendereAsync(Faellig with { Farbe = "blue" }), 409, "signal.eingebaut");
        ErwarteAbweisung(await pflege.LegeAnAsync(Faellig), 400, "signal.schluessel-reserviert");
        ErwarteAbweisung(await pflege.LegeAnAsync(Fragen with { Schluessel = "any" }), 400, "signal.schluessel-reserviert");
        Assert.That(await pflege.LiesAsync(), Is.EqualTo(new[] { Faellig }));
    }

    [Test]
    public async Task Mi_kann_lesen_aber_nicht_pflegen_und_ohne_Sitzung_ist_Lesen_gesperrt()
    {
        await using var pflege = await GegebenEingerichteteInstanzAsync();
        Assert.That((await pflege.LegeAnAsync(Fragen)).Status, Is.EqualTo(201));
        var mi = await pflege.SitzungVonMiAsync();

        ErwarteAbweisung(await pflege.LegeAnAsync(Wartet, mi), 403, "recht.fehlt");
        ErwarteAbweisung(await pflege.AendereAsync(Fragen with { Farbe = "blue" }, mi), 403, "recht.fehlt");
        ErwarteAbweisung(await pflege.EntferneAsync(Fragen.Schluessel, mi), 403, "recht.fehlt");
        ErwarteAbweisung(await pflege.LiesOhneSitzungAsync(), 401, "anmeldung.erforderlich");
        Assert.That(await pflege.LiesAsync(mi), Is.EqualTo(new[] { Fragen, Faellig }));
    }

    [Test]
    public async Task Ungueltige_oder_belegte_Angaben_und_zu_viele_Signale_werden_abgewiesen()
    {
        await using var pflege = await GegebenEingerichteteInstanzAsync();
        Assert.That((await pflege.LegeAnAsync(Fragen)).Status, Is.EqualTo(201));
        ErwarteAbweisung(await pflege.LegeAnAsync(Fragen), 409, "signal.schluessel-vergeben");
        ErwarteAbweisung(await pflege.LegeAnAsync(Wartet with { Bezeichnung = "ich habe fragen" }), 409, "signal.bezeichnung-vergeben");
        ErwarteAbweisung(await pflege.LegeAnAsync(Wartet with { Bezeichnung = "fällig" }), 409, "signal.bezeichnung-vergeben");
        ErwarteAbweisung(await pflege.LegeAnAsync(Fragen with { Schluessel = "Fragen" }), 400, "signal.schluessel-ungueltig");
        ErwarteAbweisung(await pflege.LegeAnAsync(Wartet with { Farbe = "lila" }), 400, "signal.farbe-ungueltig");
        var neu = Wartet with { Schluessel = "neu" };
        var gleichzeitig = await Task.WhenAll(pflege.LegeAnAsync(neu), pflege.LegeAnAsync(neu));
        Assert.That(gleichzeitig.Select(antwort => antwort.Status), Is.EquivalentTo(new[] { 201, 409 }));

        for (var nummer = 2; nummer < 50; nummer++)
        {
            Assert.That((await pflege.LegeAnAsync(Wartet with { Schluessel = $"signal{nummer}", Bezeichnung = $"Signal {nummer}" })).Status, Is.EqualTo(201));
        }

        ErwarteAbweisung(await pflege.LegeAnAsync(Wartet with { Bezeichnung = "Noch eins" }), 409, "signal.zu-viele");
        Assert.That(await pflege.LiesAsync(), Has.Length.EqualTo(51));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Koerpergrenze_und_Jsonform_an_beiden_Schreibwegen(bool aendern)
    {
        await using var pflege = await GegebenEingerichteteInstanzAsync();
        Assert.That((await pflege.LegeAnAsync(Fragen)).Status, Is.EqualTo(201));
        ErwarteAbweisung(await pflege.SendeKoerperAsync(aendern, new string('x', 16385)), 413, "anfrage.zu-gross");
        ErwarteAbweisung(await pflege.SendeKoerperAsync(aendern, new string('x', 1024 * 1024), gestueckelt: true), 413, "anfrage.zu-gross");
        ErwarteAbweisung(await pflege.SendeKoerperAsync(aendern, "{}", "text/plain"), 415, "anfrage.kein-json");
        ErwarteAbweisung(await pflege.SendeKoerperAsync(aendern, """{"fremd":true}"""), 400, "anfrage.ungueltig");
        Assert.That(await pflege.LiesAsync(), Is.EqualTo(new[] { Fragen, Faellig }));
    }

    [Test]
    public async Task Die_Auskunft_ist_nicht_ungeprueft_wiederverwendbar_und_alle_Pflegewege_sind_beschrieben()
    {
        await using var pflege = await GegebenEingerichteteInstanzAsync();
        await pflege.PruefeVertragAsync();
    }
}
