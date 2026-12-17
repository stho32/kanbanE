using KanbanE.BL.Abfragen;
using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Aufgaben.Liste;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Verzeichnis;
using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.IntegrationTests.Aufgaben.Liste;
using KanbanE.BL.IntegrationTests.Boards;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Lesen;

// B1641 (R00158 Kosten, ADR-0112 Qualitätsszenario 4, Angriffsmatrix I0260 B11, E1; gemeinsames Gelerntes „Grenzen, die Arbeit begrenzen“): die Zahl der Datenbankabfragen eines Lesens
// hängt nicht davon ab, wie viele der gelesenen Aufgaben einen verborgenen Kreis tragen; an beiden Direktwegen kostet ein verborgener Kreis dasselbe wie ein unbekannter. Gezählt wird am
// einzigen Lesepunkt (SqlVerbindung.GelieferteAbfragen), nicht mit der Wanduhr. jb ist auf „Entwicklung“ eingeladen und hat auf „Personal“ kein Recht.
[TestFixture]
public sealed class KreisKostenTests
{
    private const int Seite = 30;

    // Kartenseite, Boardsicht, Aufgabenliste: bei 0, 1, 10 und 30 von 30 Aufgaben mit verborgenem Kreis (auf Personal angelegt, auf Entwicklung geteilt) dieselbe Zahl Abfragen wie bei 0.
    [TestCase(1)]
    [TestCase(10)]
    [TestCase(30)]
    public async Task Wenn_n_von_30_gelesenen_Aufgaben_einen_verborgenen_Kreis_tragen_dann_kosten_Kartenseite_Boardsicht_und_Liste_dieselben_Abfragen_wie_ohne(int verborgene)
    {
        var ohne = await MessungAsync(0);
        var mit = await MessungAsync(verborgene);

        Assert.That(ohne, Is.EqualTo((2L, 2L, 2L)), "Bestand: Kartenseite und Boardsicht zwei Abfragen (Karten und „wartet auf“, I0109), Liste Seite und Boards");
        Assert.That(mit, Is.EqualTo(ohne), $"{verborgene} von {Seite} Aufgaben mit verborgenem Kreis");
    }

    [Test]
    public async Task Wenn_ein_verborgener_Kreis_ueber_beide_Direktwege_gelesen_wird_dann_kostet_er_dieselben_Abfragen_wie_ein_unbekannter_Kreis_und_nennt_nichts()
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var jb = await GibJbDasRechtAufEntwicklungAsync(welt);
        var geteilt = await welt.LegeAnAsync(welt.Personal, "Urlaubsplan", "Zu erledigen");
        await welt.LegeAuchAufAsync(welt.Entwicklung, "In Arbeit", geteilt);
        var lesen = new AufgabeLesen(welt.Welt.Verbindung, TimeProvider.System);

        var kreisadresseVerborgen = await lesen.AusfuehrenAsync(jb, "personal", "1");
        var kreisadresseUnbekannt = await lesen.AusfuehrenAsync(jb, "gibt-es-nicht", "1");
        var rauteVerborgen = await lesen.AusfuehrenAsync(jb, "personal#1");
        var rauteUnbekannt = await lesen.AusfuehrenAsync(jb, "gibt-es-nicht#1");
        var ueberGuid = await lesen.AusfuehrenAsync(jb, geteilt.ToString("D"));

        Assert.That(kreisadresseVerborgen, Is.EqualTo(kreisadresseUnbekannt), "Kreisadresse: verborgen wie unbekannt (Ergebnis und Lesemaß)");
        Assert.That(rauteVerborgen, Is.EqualTo(rauteUnbekannt), "Rautenform: verborgen wie unbekannt (Ergebnis und Lesemaß)");
        Assert.That(Aufgabenlesewelt.Mass(rauteVerborgen).Abfragen, Is.EqualTo(1), "Auflösung und Sichtbarkeit stehen in einer Abfrage");
        Assert.That(Aufgabenlesewelt.Mass(kreisadresseVerborgen).Abfragen, Is.EqualTo(1));
        Assert.That(Aufgabenlesewelt.Gelesen(ueberGuid).Kopf.Nummer, Is.Null, "dieselbe Aufgabe über die Guid: sichtbar, ohne Nummer");
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(30)]
    public async Task Wenn_eine_Aufgabe_gelesen_wird_dann_kostet_sie_dieselben_Abfragen_ob_ihr_Kreis_sichtbar_ist_oder_nicht_und_unabhaengig_von_der_Zahl_der_Verborgenen(int verborgene)
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var jb = await GibJbDasRechtAufEntwicklungAsync(welt);
        var sichtbar = await welt.LegeAnAsync(welt.Entwicklung, "Login", "In Arbeit");
        var geteilt = await welt.LegeAnAsync(welt.Personal, "Urlaubsplan", "Zu erledigen");
        await welt.LegeAuchAufAsync(welt.Entwicklung, "In Arbeit", geteilt);
        await LegeVerborgeneAnAsync(welt, verborgene);

        var beiSichtbar = Aufgabenlesewelt.Mass(await welt.LiestAsync(jb, sichtbar.ToString("D")));
        var beiVerborgen = Aufgabenlesewelt.Mass(await welt.LiestAsync(jb, geteilt.ToString("D")));

        Assert.That(beiVerborgen.Abfragen, Is.EqualTo(beiSichtbar.Abfragen), "verborgener Kreis kostet wie sichtbarer");
    }

    private static async Task<(long Karten, long Sicht, long Liste)> MessungAsync(int verborgene)
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        var jb = await GibJbDasRechtAufEntwicklungAsync(welt);
        var sichtbare = Seite - verborgene;
        for (var i = 0; i < sichtbare; i++)
        {
            await welt.LegeAnAsync(welt.Entwicklung, $"Sichtbar {i}", "In Arbeit");
        }

        await LegeVerborgeneAnAsync(welt, verborgene);
        var spalte = Boardwelt.Spalte(welt.Entwicklung, "In Arbeit").Id;
        var leser = new BoardleseRepository(welt.Welt.Verbindung);
        var karten = await leser.LiesSeiteAsync(jb, welt.Entwicklung.Id, spalte, new Kartenseitenform(null, Seite), default);
        var sicht = await leser.LiesSpaltenAsync(jb, welt.Entwicklung.Id, new Boardleseform(Seite), default);
        var liste = await new AufgabenSeiteLesen(welt.Welt.Verbindung).AusfuehrenAsync(jb, Aufgabenlistenwelt.Werte(("limit", Seite.ToString())));
        var gelesen = (Aufgabenseitenergebnis.Gelesen)liste;
        Assert.That(karten.Seite!.Karten.Kartenanzahl, Is.EqualTo(Seite), "Positivkontrolle: die Seite trägt alle 30 Karten");
        Assert.That(gelesen.Seite.Aufgaben.Count, Is.EqualTo(Seite), "Positivkontrolle: die Liste trägt alle 30 Aufgaben");
        Assert.That(gelesen.Seite.Aufgaben.Count(element => element.Karte.Nummer is null), Is.EqualTo(verborgene), "genau die verborgenen Aufgaben tragen keine Nummer");
        return (karten.Abfragen, sicht.Abfragen, gelesen.Mass.Abfragen);
    }

    private static async Task LegeVerborgeneAnAsync(Aufgabenlesewelt welt, int anzahl)
    {
        for (var i = 0; i < anzahl; i++)
        {
            var id = await welt.LegeAnAsync(welt.Personal, $"Verborgen {i}", "Zu erledigen");
            await welt.Welt.PlatziereAsync(welt.Entwicklung, "In Arbeit", 8192L * (i + 1), id);
        }
    }

    private static async Task<AngemeldeterBenutzer> GibJbDasRechtAufEntwicklungAsync(Aufgabenlesewelt welt)
    {
        await welt.Welt.GewaehreAsync(welt.Entwicklung, welt.Welt.Jb, 1);
        return welt.Welt.Jb;
    }
}
