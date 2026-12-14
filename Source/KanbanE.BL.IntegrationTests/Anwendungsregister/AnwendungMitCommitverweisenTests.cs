using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Aufgaben.Commits;
using KanbanE.BL.IntegrationTests.Aufgaben.Commits;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Serilog.Core;

namespace KanbanE.BL.IntegrationTests.Anwendungsregister;

// B1406 (R00138, Angriffsmatrix I0122 E1–E5): eine Anwendung hält Herkunft und Commit-Verweise fest; gezählt werden Aufgaben, nie Zeilen,
// unter derselben Sperre wie das Hinterlegen.
[TestFixture]
public sealed class AnwendungMitCommitverweisenTests
{
    [Test]
    public async Task E1_Wenn_kd_nur_Commit_Verweise_von_zwei_Aufgaben_hat_dann_bleibt_kd_mit_der_Zahl_der_Aufgaben()
    {
        await using var welt = await Commitswelt.AnlegenAsync();
        var gehalt = await welt.Welt.Lese.LegeAnAsync(welt.Welt.Lese.Entwicklung, "Gehalt prüfen", "Zu erledigen");
        Commitswelt.Hinterlegt(await welt.HinterlegtAsync(welt.Mi, welt.Rechnung, "kd:aaaaaaa", "kd:bbbbbbb", "kd:ccccccc"));
        Commitswelt.Hinterlegt(await welt.HinterlegtAsync(welt.Mi, gehalt, "kd:aaaaaaa"));
        var pflege = new AnwendungsregisterPflegen(new AnwendungRepository(welt.Verbindung), welt.Welt.Lese.Welt.Uhr, Logger.None);

        var inGebrauch = await pflege.EntfernenAsync(welt.Superadmin, "kd");
        var frei = await pflege.EntfernenAsync(welt.Superadmin, "kd2");

        Assert.That(inGebrauch, Is.EqualTo(new AnwendungspflegeErgebnis(null, "anwendung.verwendet", 2)), "Aufgaben, nicht Verweise");
        Assert.That(frei.Fehlercode, Is.Null);
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeCommit;"), Is.EqualTo(4), "nie mitgelöscht");
    }

    [Test]
    public async Task E2_Wenn_eine_Aufgabe_kd_als_Herkunft_und_als_Commit_Verweis_hat_dann_zaehlt_sie_einmal()
    {
        await using var welt = await Commitswelt.AnlegenAsync();
        var gehalt = await welt.Welt.Lese.LegeAnAsync(welt.Welt.Lese.Entwicklung, "Gehalt prüfen", "Zu erledigen");
        await welt.Welt.Lese.GibHerkunftAsync(welt.Rechnung, welt.Welt.Kd, "I0007");
        Commitswelt.Hinterlegt(await welt.HinterlegtAsync(welt.Mi, welt.Rechnung, "kd:aaaaaaa"));
        Commitswelt.Hinterlegt(await welt.HinterlegtAsync(welt.Mi, gehalt, "kd:aaaaaaa"));
        var pflege = new AnwendungsregisterPflegen(new AnwendungRepository(welt.Verbindung), welt.Welt.Lese.Welt.Uhr, Logger.None);

        var ergebnis = await pflege.EntfernenAsync(welt.Superadmin, "kd");

        Assert.That(ergebnis, Is.EqualTo(new AnwendungspflegeErgebnis(null, "anwendung.verwendet", 2)), "zwei Aufgaben, nicht drei Zeilen");
    }

    [Test]
    public async Task E3_Wenn_alle_Commit_Verweise_fehlen_dann_laesst_sich_die_Anwendung_entfernen()
    {
        await using var welt = await Commitswelt.AnlegenAsync();
        var pflege = new AnwendungsregisterPflegen(new AnwendungRepository(welt.Verbindung), welt.Welt.Lese.Welt.Uhr, Logger.None);

        var ergebnis = await pflege.EntfernenAsync(welt.Superadmin, "gw");

        Assert.That(ergebnis.Fehlercode, Is.Null);
    }

    [Test]
    public async Task E4_Wenn_zwischen_Zaehlen_und_Entfernen_ein_Verweis_hinterlegt_wird_dann_wartet_das_Hinterlegen_und_findet_die_Anwendung_nicht_mehr()
    {
        await using var welt = await Commitswelt.AnlegenAsync();
        Task<Commitsergebnis>? hinterlegen = null;
        var repository = new AnwendungRepository(welt.Verbindung, async _ =>
        {
            hinterlegen = welt.HinterlegtAsync(welt.Mi, welt.Rechnung, "gw:aaaaaaa");
            await welt.Welt.WarteBisBlockiertOderFertigAsync(hinterlegen);
        });
        var pflege = new AnwendungsregisterPflegen(repository, welt.Welt.Lese.Welt.Uhr, Logger.None);

        var entfernt = await pflege.EntfernenAsync(welt.Superadmin, "gw");
        var ergebnis = await hinterlegen!;

        Assert.That(entfernt.Fehlercode, Is.Null, "gezählt 0, entfernt");
        Assert.That(ergebnis, Is.TypeOf<Commitsergebnis.AnwendungUnbekannt>(), "nie ein Verweis ohne Anwendung, nie 547");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeCommit;"), Is.Zero);
    }

    [Test]
    public async Task E5_Wenn_das_Hinterlegen_die_Anwendung_haelt_dann_wartet_das_Entfernen_und_meldet_sie_als_verwendet()
    {
        await using var welt = await Commitswelt.AnlegenAsync();
        var pflege = new AnwendungsregisterPflegen(new AnwendungRepository(welt.Verbindung), welt.Welt.Lese.Welt.Uhr, Logger.None);
        Task<AnwendungspflegeErgebnis>? entfernen = null;
        var haken = new Commitshaken(NachDemLesenDesBestands: async _ =>
        {
            entfernen = pflege.EntfernenAsync(welt.Superadmin, "gw");
            await welt.Welt.WarteBisBlockiertOderFertigAsync(entfernen);
            Assert.That(entfernen.IsCompleted, Is.False, "das Entfernen wartet auf die Zeile der Anwendung");
        });

        var hinterlegt = await welt.HinterlegtRohAsync(welt.Mi, welt.Rechnung, Commitswelt.Koerper("gw:aaaaaaa"), haken);
        var entfernt = await entfernen!;

        Commitswelt.Hinterlegt(hinterlegt);
        Assert.That(entfernt, Is.EqualTo(new AnwendungspflegeErgebnis(null, "anwendung.verwendet", 1)));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Anwendung WHERE Kuerzel = 'gw';"), Is.EqualTo(1));
    }

    [Test]
    public async Task B1400_Wenn_Kuerzel_aufgeloest_werden_dann_kommen_nur_heutige_Kuerzel_mit_Id_und_der_Aufruf_ist_einer()
    {
        await using var welt = await Commitswelt.AnlegenAsync();
        await Datenbank.FuehreAusAsync(welt.Verbindung, "UPDATE dbo.Anwendung SET Kuerzel = 'kx' WHERE Kuerzel = 'kd';");
        var auskunft = new Anwendungsauskunft(new AnwendungRepository(welt.Verbindung));

        using var befehle = new Befehlszaehler(welt.Verbindung);
        var start = befehle.Stand;
        var ids = await auskunft.IdsFuerKuerzelAsync(["kx", "kd", "gw", "xx", "KX"]);
        var gebraucht = befehle.Stand - start;

        Assert.That(ids.Keys.Order(), Is.EqualTo(new[] { "gw", "kx" }), "kd abgelöst, xx unbekannt, KX nicht binär gleich");
        Assert.That(ids["kx"], Is.EqualTo(welt.Welt.Kd));
        Assert.That(ids["gw"], Is.EqualTo(welt.Welt.Gw));
        Assert.That(gebraucht, Is.EqualTo(1));
    }
}
