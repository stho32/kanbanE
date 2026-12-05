using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.AcceptanceTests.Treiber;
using Welt = KanbanE.AcceptanceTests.Testsprache.Benutzerverwaltung.Benutzerverwaltung;

namespace KanbanE.AcceptanceTests.Testfaelle.Benutzerverwaltung;

// Code-Review #193, Anmerkung 3 und UX-Härtung: ein Altwert aus der Vorversion mit U+202E bleibt lesbar (R00061 US-4), aber seine
// Schreibrichtung darf Kürzel, Zähler und Nachbarspalten nicht umordnen — jeder angezeigte Name steht isoliert.
[TestFixture]
[Category("Akzeptanz")]
public sealed class AltwertDarstellungBrowserTests
{
    private const string Altwert = "Alt‮wert";

    [TestCase(false, 1120)]
    [TestCase(true, 360)]
    public async Task Wenn_Namen_aus_der_Vorversion_einen_Richtungsumschalter_tragen_dann_steht_jeder_Name_in_seiner_Liste_isoliert(bool dunkel, int breite)
    {
        await using var welt = await Welt.GegebenEineEingerichteteInstanzMitMiAsync();
        await welt.GegebenKeysVonMiUndDemSuperadminAsync();
        await LegeAnAsync(welt, "/api/klassen", """{"schluessel":"alt","bezeichnung":"Altwert","farbe":"amber"}""");
        await LegeAnAsync(welt, "/api/signale", """{"schluessel":"alt","bezeichnung":"Altwert","farbe":"amber"}""");
        await LegeAnAsync(welt, "/api/anwendungen", """{"kuerzel":"alt","name":"Altwert"}""");
        await GegebenDieNamenAusDerVorversionAsync(welt);
        await using var browser = await welt.MeldeImBrowserAnAsync(true, dunkel, breite);
        var maske = browser.Benutzer;

        var listen = new (string Route, string Selektor)[]
        {
            ("#/benutzer", ".personen-name"),
            ("#/instanz/benutzer", "#benutzer-zeilen .benutzer-name > span"),
            ("#/konto/keys", ".keys-name"),
            ("#/instanz/klassen", "#klassen-liste [data-klassename]"),
            ("#/instanz/signale", "[data-signalname]"),
            ("#/instanz/anwendungen", "#anwendung-zeilen .anwendung-beschreibung strong")
        };
        var urteile = new List<string>();
        foreach (var (route, selektor) in listen)
        {
            await maske.OeffneAdresseAsync(route);
            var werte = await browser.SchreibrichtungsgrenzenAsync(selektor);
            urteile.AddRange(werte.Select(wert => $"{route} {selektor}: {wert}"));
        }

        Assert.That(urteile, Is.All.EndsWith("isolate"));
    }

    private static async Task LegeAnAsync(Welt welt, string pfad, string koerper)
    {
        var antwort = await welt.SendeAsync(new Apianfrage(HttpMethod.Post, pfad, koerper, "application/json", welt.CookieDesSuperadmins));
        Assert.That(antwort.Status, Is.EqualTo(201), $"{pfad}: {antwort.Inhalt}");
    }

    private static async Task GegebenDieNamenAusDerVorversionAsync(Welt welt)
    {
        string[] befehle =
        [
            "UPDATE dbo.Person SET Name = @Name",
            "UPDATE dbo.ApiKey SET Name = @Name",
            "UPDATE v SET v.Bezeichnung = @Name FROM dbo.Klassenvorgabe v JOIN dbo.Klasse k ON k.Id = v.KlasseId WHERE k.Schluessel = 'alt'",
            "UPDATE e SET e.Bezeichnung = @Name FROM dbo.Signaleinrichtung e JOIN dbo.Signal s ON s.Id = e.SignalId WHERE s.Schluessel = 'alt'",
            "UPDATE dbo.Anwendung SET Name = @Name WHERE Kuerzel = 'alt'"
        ];
        foreach (var sql in befehle)
        {
            Assert.That(await welt.SetzeNamenDirektAsync(sql, Altwert), Is.GreaterThan(0), sql);
        }
    }
}
