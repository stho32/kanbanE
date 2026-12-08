using KanbanE.BL.Benutzer;
using KanbanE.BL.IntegrationTests.Boards.Rechte;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Transkripterfassung;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace KanbanE.BL.IntegrationTests.Transkripterfassung;

// B0959 (R00098 K3, K5): Recht, lesen, bei Änderung ein UPDATE mit Setzer und Zeit, Protokollzeile; ohne Recht kein Zugriff auf die Datenbank.
[TestFixture]
public sealed class TranskriptvorgabeSetzenTests
{
    [Test]
    public async Task Wenn_der_Superadmin_auf_aus_stellt_dann_sind_Setzer_und_Zeitpunkt_vermerkt_und_genau_eine_Zeile_steht_im_Protokoll()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var protokoll = new Protokollprobe();
        using var logger = new LoggerConfiguration().WriteTo.Sink(protokoll).CreateLogger();
        var setzen = new TranskriptvorgabeSetzen(new TranskripterfassungRepository(welt.Verbindung), welt.Uhr, logger);

        var ausgang = await setzen.SetzeAsync(welt.Sa, false, default);

        Assert.That(ausgang, Is.EqualTo(Transkriptvorgabeausgang.Gesetzt));
        Assert.That(await new TranskripterfassungRepository(welt.Verbindung).LiesVorgabeAsync(default),
            Is.EqualTo(new Transkriptvorgabestand(false, Rechtewelt.Zehn, new Transkriptsetzer(welt.Sa.Id, "sa"))));
        Assert.That(protokoll.Zeilen, Is.EqualTo(new[] { $"transkripte.vorgabe-gesetzt von=\"an\" nach=\"aus\" benutzerId={welt.Sa.Id}" }));
    }

    [Test]
    public async Task Wenn_der_gleiche_Wert_noch_einmal_gesetzt_wird_dann_bleibt_der_erste_Zeitpunkt_und_es_entsteht_keine_weitere_Zeile()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var protokoll = new Protokollprobe();
        using var logger = new LoggerConfiguration().WriteTo.Sink(protokoll).CreateLogger();
        var setzen = new TranskriptvorgabeSetzen(new TranskripterfassungRepository(welt.Verbindung), welt.Uhr, logger);
        await setzen.SetzeAsync(welt.Sa, false, default);
        welt.Uhr.Jetzt = Rechtewelt.Zehn.AddMinutes(5);

        var ausgang = await setzen.SetzeAsync(welt.Sa, false, default);

        Assert.That(ausgang, Is.EqualTo(Transkriptvorgabeausgang.Unveraendert));
        var stand = await new TranskripterfassungRepository(welt.Verbindung).LiesVorgabeAsync(default);
        Assert.That(stand.GesetztAm, Is.EqualTo(Rechtewelt.Zehn));
        Assert.That(protokoll.Zeilen, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Wenn_mi_oder_ein_Key_des_Superadmins_setzen_will_dann_ist_es_KeinRecht_ohne_einen_Befehl_an_die_Datenbank()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var protokoll = new Protokollprobe();
        using var logger = new LoggerConfiguration().WriteTo.Sink(protokoll).CreateLogger();
        var setzen = new TranskriptvorgabeSetzen(new TranskripterfassungRepository(welt.Verbindung), welt.Uhr, logger);
        var keyDesSuperadmins = welt.Sa with { Zugang = Zugangsart.Key, KeyId = Guid.NewGuid() };
        using var befehle = new Befehlszaehler(welt.Verbindung);
        var vorher = befehle.Stand;

        var vonMi = await setzen.SetzeAsync(welt.Mi, false, default);
        var vomKey = await setzen.SetzeAsync(keyDesSuperadmins, false, default);

        Assert.That((vonMi, vomKey), Is.EqualTo((Transkriptvorgabeausgang.KeinRecht, Transkriptvorgabeausgang.KeinRecht)));
        Assert.That(befehle.Stand - vorher, Is.Zero, "weder lesen noch schreiben");
        Assert.That(protokoll.Zeilen, Is.Empty);
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Transkriptvorgabe WHERE Erfassen = 1 AND GesetztAm IS NULL;"), Is.EqualTo(1));
        Assert.That(await setzen.SetzeAsync(welt.Sa, false, default), Is.EqualTo(Transkriptvorgabeausgang.Gesetzt), "Positivkontrolle: der Superadmin mit Sitzung setzt");
    }

    private sealed class Protokollprobe : ILogEventSink
    {
        private readonly List<string> _zeilen = [];

        public IReadOnlyList<string> Zeilen => _zeilen;

        public void Emit(LogEvent logEvent) => _zeilen.Add(logEvent.RenderMessage());
    }
}
