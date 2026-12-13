using KanbanE.BL.IntegrationTests.Boards.Rechte;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Transkripterfassung;
using Serilog.Core;

namespace KanbanE.BL.IntegrationTests.Transkripterfassung;

// B0960 (R00098 K2): der geltende Wert je Board aus Vorgabe und Board-Wert, in zwei Lesezugriffen für alle Boards.
[TestFixture]
public sealed class TranskriptAuskunftTests
{
    [Test]
    public async Task Wenn_die_Vorgabe_auf_aus_steht_dann_gilt_aus_aus_der_Vorgabe_und_der_eigene_Wert_bleibt_und_nach_dem_Zurueckstellen_gilt_an()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var entwicklung = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        var personal = await welt.LegeBoardAnAsync(welt.Mi, "Personal");
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            INSERT INTO dbo.BoardTranskriptwert (BoardId, Erfassen, GesetztAm, GesetztVonBenutzerId)
                 VALUES ({personal.Id}, 1, SYSDATETIMEOFFSET(), {welt.Mi.Id});
            """);
        var repository = new TranskripterfassungRepository(welt.Verbindung);
        var setzen = new TranskriptvorgabeSetzen(repository, welt.Uhr, Logger.None);
        var auskunft = new TranskriptAuskunft(repository);

        Assert.That(await auskunft.WirksamFuerBoardsAsync([entwicklung.Id, personal.Id], default),
            Is.EqualTo(Werte((entwicklung.Id, true, Transkriptquelle.Vorgabe, true), (personal.Id, true, Transkriptquelle.Board, true))), "Vorgabe an");

        await setzen.SetzeAsync(welt.Sa, false, default);
        Assert.That(await auskunft.WirksamFuerBoardsAsync([entwicklung.Id, personal.Id], default),
            Is.EqualTo(Werte((entwicklung.Id, false, Transkriptquelle.Vorgabe, false), (personal.Id, true, Transkriptquelle.Board, false))), "Vorgabe aus: der eigene Wert bleibt, die Vorgabe wird mitgenannt");

        using var befehle = new Befehlszaehler(welt.Verbindung);
        var vorher = befehle.Stand;
        await setzen.SetzeAsync(welt.Sa, true, default);
        var vorLesen = befehle.Stand;
        var danach = await auskunft.WirksamFuerBoardsAsync([entwicklung.Id, personal.Id], default);
        Assert.That(danach, Is.EqualTo(Werte((entwicklung.Id, true, Transkriptquelle.Vorgabe, true), (personal.Id, true, Transkriptquelle.Board, true))), "wieder an");
        Assert.That(befehle.Stand - vorLesen, Is.EqualTo(2), "zwei Lesezugriffe für beliebig viele Boards");
        Assert.That(vorLesen - vorher, Is.EqualTo(1), "Positivkontrolle: das Setzen ist ein Befehl, das Lesen zählt davon getrennt");
    }

    [Test]
    public async Task Wenn_keine_Boards_gefragt_werden_dann_ist_das_Ergebnis_leer_ohne_Zugriff_auf_die_Datenbank()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var auskunft = new TranskriptAuskunft(new TranskripterfassungRepository(welt.Verbindung));
        using var befehle = new Befehlszaehler(welt.Verbindung);
        var vorher = befehle.Stand;

        var ergebnis = await auskunft.WirksamFuerBoardsAsync([], default);

        Assert.That(ergebnis, Is.EqualTo(Werte()));
        Assert.That(befehle.Stand - vorher, Is.Zero);
    }

    private static WirksameTranskriptwerte Werte(params (int BoardId, bool Erfasst, Transkriptquelle Quelle, bool Vorgabe)[] werte) =>
        new(werte.ToDictionary(wert => wert.BoardId, wert => new WirksamerTranskriptwert(wert.Erfasst, wert.Quelle, wert.Vorgabe)));
}
