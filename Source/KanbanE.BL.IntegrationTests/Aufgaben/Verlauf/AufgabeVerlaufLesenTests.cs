using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Verlauf;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Verlauf;

// B1810/B1808 (R00169 K1, K10; Angriffsmatrix I0113 C1, C2): der Interactor gegen eine echte Datenbank — Sicht der Aufgabe, Einträge mit Person und Verweisen, die Zahl der Abfragen unabhängig von der Zahl der Einträge.
[TestFixture]
public sealed class AufgabeVerlaufLesenTests
{
    private Verlaufswelt _w = null!;

    [SetUp]
    public async Task SetUp() => _w = await Verlaufswelt.AnlegenAsync();

    [TearDown]
    public async Task TearDown() => await _w.DisposeAsync();

    private async Task<Aufgabenverlaufsergebnis> LiesAsync(KanbanE.BL.Benutzer.AngemeldeterBenutzer benutzer, Guid aufgabe, int limit = 50, Verlaufsschranke? nach = null) =>
        await new AufgabeVerlaufLesen(_w.Verbindung).AusfuehrenAsync(benutzer, Aufgabenkennung.Aus(aufgabe.ToString("D"))!, new Verlaufswahl(limit, nach));

    [Test]
    public async Task B1810_Der_Grundfall_liefert_Eintraege_mit_Person_Zeit_Titel_alt_neu_und_aufgeloesten_Verweisen()
    {
        var aufgabe = await _w.LegeAnAsync(_w.Welt.E, "Login");
        var mi = _w.Welt.Ad;
        await _w.FuegeFeldAsync(aufgabe, "aufgabe.titel", "2026-11-28T11:00:00+00:00", "Login", "Login reparieren", mi, mi.EigenePersonId);
        await _w.FuegeBewegungAsync(aufgabe, _w.Welt.E, "In Arbeit", "Erledigt", "2026-11-28T12:00:00+00:00", mi, mi.EigenePersonId);

        var ergebnis = await LiesAsync(mi, aufgabe);

        var gelesen = (Aufgabenverlaufsergebnis.VerlaufGelesen)ergebnis;
        Assert.That(gelesen.Seite.Eintraege.Select(eintrag => eintrag.Art), Is.EqualTo(new[] { "aufgabe.bewegt", "aufgabe.titel", "aufgabe.angelegt" }));
        Assert.That(gelesen.Seite.Eintraege.Select(eintrag => eintrag.Wer.Kuerzel), Is.All.EqualTo(gelesen.Seite.Eintraege[0].Wer.Kuerzel));
        Assert.That(gelesen.Seite.Eintraege[1].Felder["alt"], Is.EqualTo("Login"));
        Assert.That(gelesen.Seite.Eintraege[1].Felder["neu"], Is.EqualTo("Login reparieren"));
        Assert.That(((Verlaufsspalte)gelesen.Seite.Eintraege[0].Felder["nach"]!).Name, Is.EqualTo("Erledigt"));
        Assert.That(((Verlaufsboard)gelesen.Seite.Eintraege[0].Felder["board"]!).Slug, Is.Not.Empty);
        Assert.That(gelesen.Seite.Anzahl, Is.EqualTo(3));
    }

    [Test]
    public async Task B1810_Eine_unbekannte_und_eine_nicht_sichtbare_Aufgabe_ergeben_dasselbe_Ergebnis()
    {
        var verborgen = await _w.LegeAnAsync(_w.Welt.P, "Gehalt");

        var fuerKe = await LiesAsync(_w.Welt.Ke, verborgen);
        var unbekannt = await LiesAsync(_w.Welt.Ke, Guid.NewGuid());

        Assert.That(fuerKe, Is.TypeOf<Aufgabenverlaufsergebnis.VerlaufOhneSichtbareAufgabe>());
        Assert.That(unbekannt, Is.TypeOf<Aufgabenverlaufsergebnis.VerlaufOhneSichtbareAufgabe>());
        Assert.That(fuerKe.Lesemass.Abfragen, Is.EqualTo(unbekannt.Lesemass.Abfragen));
    }

    [TestCase(1)]
    [TestCase(50)]
    [TestCase(100)]
    public async Task B1808_Die_Zahl_der_Abfragen_ist_hoechstens_acht_und_gleich_bei_1_50_und_100_Eintraegen(int eintraege)
    {
        var aufgabe = await _w.LegeAnAsync(_w.Welt.E, "Viele");
        var mi = _w.Welt.Ad;
        for (var i = 1; i < eintraege; i++)
        {
            await _w.FuegeFeldAsync(aufgabe, "aufgabe.zustaendige", "2026-11-28T11:00:00+00:00", null, $"{{\"personId\":{mi.EigenePersonId}}}", mi, mi.EigenePersonId);
        }

        var gelesen = (Aufgabenverlaufsergebnis.VerlaufGelesen)await LiesAsync(mi, aufgabe, 100);

        Assert.That(gelesen.Seite.Eintraege, Has.Count.EqualTo(eintraege));
        Assert.That(gelesen.Lesemass.Abfragen, Is.LessThanOrEqualTo(8));
        Assert.That(gelesen.Lesemass.Abfragen, Is.EqualTo(4), "Sicht, Zählung und Seite, Verweise");
    }
}
