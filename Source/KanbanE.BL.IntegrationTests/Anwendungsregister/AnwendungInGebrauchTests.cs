using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Aufgaben.Aufgabenherkunft;
using KanbanE.BL.IntegrationTests.Aufgaben.Aufgabenherkunft;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace KanbanE.BL.IntegrationTests.Anwendungsregister;

// B0539 (R00047 K3, PO #108; Angriffsmatrix I0108 R1, R3, B8): eine Anwendung, die Herkunft ist, bleibt — gezählt werden Aufgaben, unter der
// Sperre des Entfernens; Herkünfte werden nie mitgelöscht.
[TestFixture]
public sealed class AnwendungInGebrauchTests
{
    [Test]
    public async Task R1_Wenn_kd_Herkunft_von_zwei_Aufgaben_ist_dann_bleibt_kd_mit_der_Zahl_der_Aufgaben_und_ohne_Protokollzeile()
    {
        await using var welt = await Herkunftswelt.AnlegenAsync();
        var gehalt = await welt.Lese.LegeAnAsync(welt.Lese.Personal, "Gehalt prüfen", "Zu erledigen");
        Herkunftswelt.Geaendert(await welt.SetztAsync(welt.Mi, welt.Rechnung, "kd:I0007"));
        Herkunftswelt.Geaendert(await welt.SetztAsync(welt.Mi, welt.Rechnung, "kd:R00014"));
        Herkunftswelt.Geaendert(await welt.SetztAsync(welt.Superadmin, gehalt, "kd:I0007"));
        var protokoll = new Protokollprobe();
        using var logger = new LoggerConfiguration().WriteTo.Sink(protokoll).CreateLogger();
        var pflege = new AnwendungsregisterPflegen(new AnwendungRepository(welt.Verbindung), welt.Lese.Welt.Uhr, logger);

        var inGebrauch = await pflege.EntfernenAsync(welt.Superadmin, "kd");
        var vonMi = await pflege.EntfernenAsync(welt.Mi, "kd");
        var frei = await pflege.EntfernenAsync(welt.Superadmin, "kd2");

        Assert.That(inGebrauch, Is.EqualTo(new AnwendungspflegeErgebnis(null, "anwendung.verwendet", 2)), "Aufgaben, nicht Herkünfte");
        Assert.That(vonMi, Is.EqualTo(new AnwendungspflegeErgebnis(null, "recht.fehlt")), "Recht vor Zählen");
        Assert.That(frei.Fehlercode, Is.Null);
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Anwendung WHERE Kuerzel = 'kd';"), Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeHerkunft;"), Is.EqualTo(3), "nie mitgelöscht");
        Assert.That(protokoll.Zeilen.Select(zeile => zeile.RenderMessage()), Is.EqualTo(new[] { "anwendung.entfernt kuerzel=\"kd2\" benutzerId=" + welt.Superadmin.Id }));

        foreach (var (aufgabe, element) in new[] { (welt.Rechnung, "kd:I0007"), (welt.Rechnung, "kd:R00014"), (gehalt, "kd:I0007") })
        {
            Herkunftswelt.Geaendert(await welt.EntferntAsync(welt.Superadmin, aufgabe, element));
        }

        Assert.That((await pflege.EntfernenAsync(welt.Superadmin, "kd")).Fehlercode, Is.Null, "nach dem Entfernen aller Herkünfte");
    }

    [Test]
    public async Task R3_Wenn_zwischen_Zaehlen_und_Entfernen_der_Anwendung_eine_Herkunft_gesetzt_wird_dann_wartet_das_Setzen_und_findet_sie_nicht_mehr()
    {
        await using var welt = await Herkunftswelt.AnlegenAsync();
        Task<Aufgabenherkunftsergebnis>? setzen = null;
        var repository = new AnwendungRepository(welt.Verbindung, async _ =>
        {
            setzen = welt.SetztAsync(welt.Mi, welt.Rechnung, "gw:9");
            await welt.WarteBisBlockiertOderFertigAsync(setzen);
        });
        var pflege = new AnwendungsregisterPflegen(repository, welt.Lese.Welt.Uhr, Logger.None);

        var entfernt = await pflege.EntfernenAsync(welt.Superadmin, "gw");
        var gesetzt = await setzen!;

        Assert.That(entfernt.Fehlercode, Is.Null, "gezählt 0, entfernt");
        Assert.That(gesetzt, Is.TypeOf<Aufgabenherkunftsergebnis.AnwendungUnbekannt>(), "nie eine Herkunft ohne Anwendung, nie 547");
        Assert.That(await welt.GespeicherteHerkunftAsync(welt.Rechnung), Is.Empty);
        Assert.That(await welt.StandAsync(welt.Rechnung), Does.StartWith("1|"));
    }

    // Gegenrichtung (Security-Review #108): das Setzen hält die Zeile der Anwendung, das Entfernen wartet auf die Sperre und zählt danach die
    // neue Herkunft — 409 statt einer Herkunft ohne Anwendung oder eines Fremdschlüsselfehlers.
    [Test]
    public async Task R3_Wenn_das_Setzen_die_Anwendung_haelt_dann_wartet_das_Entfernen_und_meldet_sie_als_verwendet()
    {
        await using var welt = await Herkunftswelt.AnlegenAsync();
        var pflege = new AnwendungsregisterPflegen(new AnwendungRepository(welt.Verbindung), welt.Lese.Welt.Uhr, Logger.None);
        Task<AnwendungspflegeErgebnis>? entfernen = null;
        var haken = new Aufgabenherkunftshaken(VorDemSchreiben: async _ =>
        {
            entfernen = pflege.EntfernenAsync(welt.Superadmin, "gw");
            await welt.WarteBisBlockiertOderFertigAsync(entfernen);
            Assert.That(entfernen.IsCompleted, Is.False, "das Entfernen wartet auf die Zeile der Anwendung");
        });

        var gesetzt = await welt.SetztAsync(welt.Mi, welt.Rechnung, "gw:9", haken);
        var entfernt = await entfernen!;

        Herkunftswelt.Geaendert(gesetzt);
        Assert.That(entfernt, Is.EqualTo(new AnwendungspflegeErgebnis(null, "anwendung.verwendet", 1)));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Anwendung WHERE Kuerzel = 'gw';"), Is.EqualTo(1));
        Assert.That(await welt.GespeicherteHerkunftAsync(welt.Rechnung), Is.EqualTo(new[] { welt.Gw + ":9" }));
    }

    private sealed class Protokollprobe : ILogEventSink
    {
        public List<LogEvent> Zeilen { get; } = [];

        public void Emit(LogEvent logEvent) => Zeilen.Add(logEvent);
    }
}
