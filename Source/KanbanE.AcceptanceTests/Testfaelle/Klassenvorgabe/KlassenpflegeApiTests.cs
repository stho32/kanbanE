using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Klassenvorgabe.Klassenpflege;

namespace KanbanE.AcceptanceTests.Testfaelle.Klassenvorgabe;

[TestFixture, Category("Akzeptanz")]
public sealed class KlassenpflegeApiTests
{
    [Test]
    public async Task Beide_Boards_zeigen_die_Vorgabe_in_Anlegereihenfolge_und_Aenderungen_sofort()
    {
        await using var pflege = await GegebenEingerichteteInstanzAsync();
        await pflege.LegeBoardsAnAsync();
        await pflege.PruefeVorgabeAufBeidenBoardsAsync();

        Assert.That((await pflege.LegeAnAsync(Bug)).Status, Is.EqualTo(201));
        Assert.That((await pflege.LegeAnAsync(Feature with { Farbe = "#B04A8C" })).Status, Is.EqualTo(201));
        await pflege.PruefeVorgabeAufBeidenBoardsAsync(Bug, Feature);

        var geaendert = Bug with { Bezeichnung = "Fehler im Betrieb", Farbe = "blue" };
        Assert.That((await pflege.AendereAsync(geaendert)).Status, Is.EqualTo(200));
        await pflege.PruefeVorgabeAufBeidenBoardsAsync(geaendert, Feature);
    }

    [Test]
    public async Task Entfernen_wirkt_sofort_und_protokolliert_nur_die_Kennung()
    {
        await using var pflege = await GegebenEingerichteteInstanzAsync();
        await pflege.LegeBoardsAnAsync();
        const string marke = "Markenbezeichnung-78e1";
        const string kontrollmarke = "kontrollklasse-78e1";
        var bug = Bug with { Bezeichnung = marke };
        var feature = Feature with { Schluessel = kontrollmarke };
        Assert.That((await pflege.LegeAnAsync(bug)).Status, Is.EqualTo(201));
        Assert.That((await pflege.LegeAnAsync(feature)).Status, Is.EqualTo(201));
        Assert.That((await pflege.AendereAsync(bug with { Farbe = "blue" })).Status, Is.EqualTo(200));
        Assert.That((await pflege.EntferneAsync(bug.Schluessel)).Status, Is.EqualTo(204));
        ErwarteAbweisung(await pflege.EntferneAsync(bug.Schluessel), 404, "klasse.unbekannt");
        await pflege.PruefeVorgabeAufBeidenBoardsAsync(feature);

        Assert.That(await pflege.WarteAufProtokollAsync("klasse.angelegt", "schluessel", kontrollmarke), Is.True);
        Assert.That(await pflege.WarteAufProtokollAsync("klasse.geaendert", "schluessel", bug.Schluessel), Is.True);
        Assert.That(await pflege.WarteAufProtokollAsync("klasse.entfernt", "schluessel", bug.Schluessel), Is.True);
        Assert.That(await pflege.WarteAufProtokollAsync("klasse.abgewiesen", "grund", "klasse.unbekannt"), Is.True);
        Assert.That(pflege.Protokolltext(), Has.Some.Contains(kontrollmarke));
        Assert.That(pflege.Protokolltext(), Has.None.Contains(marke));
    }

    [TestCase("#12345")]
    [TestCase("#ff0000;x")]
    [TestCase("lila")]
    [TestCase("red;background:url(x)")]
    [TestCase("blue;color:red")]
    [TestCase("red ")]
    public async Task Ungueltige_Farbe_wird_nicht_gespeichert(string farbe)
    {
        await using var pflege = await GegebenEingerichteteInstanzAsync();
        ErwarteAbweisung(await pflege.LegeAnAsync(Bug with { Farbe = farbe }), 400, "klasse.farbe-ungueltig");
        Assert.That(await pflege.LiesAsync(), Is.Empty);
    }

    [Test]
    public async Task Die_51_Klasse_wird_abgewiesen_und_beide_Boards_zeigen_weiter_50()
    {
        await using var pflege = await GegebenEingerichteteInstanzAsync();
        await pflege.LegeBoardsAnAsync();
        var klassen = new List<Klassenzeile>();
        for (var nummer = 0; nummer < 50; nummer++)
        {
            var klasse = new Klassenzeile($"klasse{nummer}", $"Klasse {nummer}", "amber");
            Assert.That((await pflege.LegeAnAsync(klasse)).Status, Is.EqualTo(201), klasse.Schluessel);
            klassen.Add(klasse);
        }

        ErwarteAbweisung(await pflege.LegeAnAsync(Feature), 409, "klasse.zu-viele");

        await pflege.PruefeVorgabeAufBeidenBoardsAsync(klassen.ToArray());
    }

    [Test]
    public async Task Mi_kann_lesen_aber_nicht_pflegen_und_ohne_Sitzung_ist_Lesen_gesperrt()
    {
        await using var pflege = await GegebenEingerichteteInstanzAsync();
        Assert.That((await pflege.LegeAnAsync(Bug)).Status, Is.EqualTo(201));
        var mi = await pflege.SitzungVonMiAsync();

        ErwarteAbweisung(await pflege.LegeAnAsync(Feature, mi), 403, "recht.fehlt");
        ErwarteAbweisung(await pflege.AendereAsync(Bug with { Farbe = "blue" }, mi), 403, "recht.fehlt");
        ErwarteAbweisung(await pflege.EntferneAsync(Bug.Schluessel, mi), 403, "recht.fehlt");
        ErwarteAbweisung(await pflege.LiesOhneSitzungAsync(), 401, "anmeldung.erforderlich");
        Assert.That(await pflege.LiesAsync(mi), Is.EqualTo(new[] { Bug }));
    }

    [Test]
    public async Task Konflikte_und_ungueltige_Schluessel_lassen_die_Vorgabe_unveraendert()
    {
        await using var pflege = await GegebenEingerichteteInstanzAsync();
        Assert.That((await pflege.LegeAnAsync(Bug)).Status, Is.EqualTo(201));
        ErwarteAbweisung(await pflege.LegeAnAsync(Bug with { Bezeichnung = "Andere" }), 409, "klasse.schluessel-vergeben");
        ErwarteAbweisung(await pflege.LegeAnAsync(Feature with { Bezeichnung = "fehler" }), 409, "klasse.bezeichnung-vergeben");
        ErwarteAbweisung(await pflege.LegeAnAsync(Bug with { Schluessel = "Bug" }), 400, "klasse.schluessel-ungueltig");
        ErwarteAbweisung(await pflege.LegeAnAsync(Bug with { Schluessel = "none" }), 400, "klasse.schluessel-reserviert");
        Assert.That(await pflege.LiesAsync(), Is.EqualTo(new[] { Bug }));
    }

    [Test]
    public async Task Zwei_gleichzeitige_Anlagen_liefern_einen_Erfolg_und_einen_Konflikt()
    {
        await using var pflege = await GegebenEingerichteteInstanzAsync();
        var neu = Bug with { Schluessel = "neu" };

        var antworten = await Task.WhenAll(pflege.LegeAnAsync(neu), pflege.LegeAnAsync(neu));

        Assert.That(antworten.Select(antwort => antwort.Status), Is.EquivalentTo(new[] { 201, 409 }));
        ErwarteAbweisung(antworten.Single(antwort => antwort.Status == 409), 409, "klasse.schluessel-vergeben");
        Assert.That(await pflege.LiesAsync(), Is.EqualTo(new[] { neu }));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Beide_Schreibwege_begrenzen_den_Koerper_und_fordern_genau_ihre_Jsonfelder(bool aendern)
    {
        await using var pflege = await GegebenEingerichteteInstanzAsync();
        Assert.That((await pflege.LegeAnAsync(Bug)).Status, Is.EqualTo(201));
        string? schluessel = null;
        if (aendern)
        {
            schluessel = Bug.Schluessel;
        }

        ErwarteAbweisung(await pflege.SendeKoerperAsync(schluessel, new string('x', 16385)), 413, "anfrage.zu-gross");
        ErwarteAbweisung(await pflege.SendeKoerperAsync(schluessel, new string('x', 1024 * 1024), gestueckelt: true), 413, "anfrage.zu-gross");
        ErwarteAbweisung(await pflege.SendeKoerperAsync(schluessel, "{}", "text/plain"), 415, "anfrage.kein-json");
        ErwarteAbweisung(await pflege.SendeKoerperAsync(schluessel, """{"fremd":true}"""), 400, "anfrage.ungueltig");
        if (aendern)
        {
            ErwarteAbweisung(await pflege.SendeKoerperAsync(schluessel, """{"schluessel":"neu","bezeichnung":"Neu","farbe":"red"}"""),
                400, "anfrage.ungueltig");
        }

        Assert.That(await pflege.LiesAsync(), Is.EqualTo(new[] { Bug }));
    }

    [Test]
    public async Task Leseantwort_ist_nicht_ungeprueft_wiederverwendbar_und_alle_Pflegewege_sind_beschrieben()
    {
        await using var pflege = await GegebenEingerichteteInstanzAsync();
        await pflege.PruefeVertragAsync();
    }
}
