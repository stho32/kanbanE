using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Superadmin;

// I0093 B1387 (R00137 US-1, ADR-0091 „Erster Test“): Das Kriterium nennt Umschalter und Board, deshalb ein Browser-Test gegen das echte Programm.
[TestFixture]
[Category("Akzeptanz")]
[Category("Browser")]
public sealed class SuperadminOeffnetFremdesBoardImBrowserTests
{
    [Test]
    public async Task Wenn_sa_ohne_Rechtezeile_Personal_im_Umschalter_sucht_waehlt_und_Probe_anlegt_dann_steht_Probe_in_der_ersten_Spalte_und_das_Ereignis_nennt_sa()
    {
        await using var fall = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var slug = await fall.GegebenMiHatBoardAngelegtAsync("Personal");
        var superadminId = await Datenbankleser.BenutzerIdAsync(fall.Testdatenbank, "superadmin");
        Assert.That(await Datenbankleser.LiesIntAsync(fall.Testdatenbank, $"SELECT COUNT(*) FROM dbo.BoardRecht WHERE BenutzerId = {superadminId};"), Is.Zero,
            "Vorbedingung: der Superadmin hat auf keinem Board eine Rechtezeile");
        await using var seite = await fall.GegebenDerSuperadminImBrowserAufEntwicklungAsync();

        await seite.Boardwechsel.OeffneAsync();
        await seite.Boardwechsel.SucheAsync("Personal");
        await seite.Boardwechsel.WaehleAsync("Personal");
        await seite.Boardsicht.ZeigtTitelAsync("Personal");
        await seite.Aufgabendialog.OeffneMitNAsync();
        await seite.Aufgabendialog.WennMiAnlegtAsync("Probe");

        await seite.Boardsicht.ZeigtKartenAsync(0, "Probe");
        var handelnde = await Datenbankleser.LiesTexteAsync(fall.Testdatenbank, """
            SELECT CAST(e.BenutzerId AS NVARCHAR(20))
              FROM dbo.AufgabeEreignis e
             WHERE e.AufgabeId = (SELECT a.Id FROM dbo.Aufgabe a WHERE a.Titel = N'Probe');
            """);
        Assert.That(handelnde, Is.Not.Empty, "die neue Aufgabe steht mit einem Ereignis in der Historie");
        Assert.That(handelnde, Is.All.EqualTo(superadminId.ToString()), "jedes Ereignis der neuen Aufgabe nennt den Superadmin als Handelnden");
        Assert.That(seite.Konsolenfehler, Is.Empty);
        await PruefeJbSiehtPersonalNichtAsync(fall, slug);
    }

    // Gegenprobe: jb hat kein Recht auf „Personal“ und bekommt dieselbe Antwort wie für ein Board, das es nicht gibt.
    private static async Task PruefeJbSiehtPersonalNichtAsync(AufgabeAnlegen fall, string slug)
    {
        var jb = await fall.JbAsync();
        var personal = await fall.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, $"/api/boards/{slug}", Cookie: jb, KoerperbytesLesen: true));
        var unbekannt = await fall.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/boards/gibt-es-nicht", Cookie: jb, KoerperbytesLesen: true));
        Assert.That(personal.Status, Is.EqualTo(404));
        Assert.That(personal.Status, Is.EqualTo(unbekannt.Status));
        Assert.That(personal.Inhalt, Is.EqualTo(unbekannt.Inhalt));
    }
}
