using KanbanE.BL.Boards.Info;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Boards.Rechte.Verwaltung;
using KanbanE.BL.Boards.Strom;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.IntegrationTests.Boards.Rechte;

[TestFixture]
public sealed class BoardstromAbonnierenTests
{
    [Test]
    public async Task Wenn_das_Recht_zwischen_Pruefung_und_Abonnieren_entzogen_wird_dann_beginnt_kein_Strom()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        await welt.GibAsync(board, welt.Tk, Boardstufe.Bearbeiten);
        var verteiler = new Ereignisverteiler();
        var entziehen = new RechtEntziehen(welt.Verbindung, welt.Uhr, verteiler);
        var abonnieren = new BoardstromAbonnieren(new BoardInfoLesen(welt.Verbindung), verteiler, async () =>
        {
            var entzogen = await entziehen.AusfuehrenAsync(welt.Mi, "entwicklung", "tk", default);
            Assert.That(entzogen, Is.TypeOf<Entzugsergebnis.Entzogen>());
        });

        using var abo = await abonnieren.AbonniereAsync(welt.Tk, "entwicklung", default);

        Assert.That(abo, Is.Null, "der Entzug im Fenster beendet den Strom, bevor er beginnt");
    }

    [Test]
    public async Task Wenn_das_Recht_bleibt_dann_beginnt_der_Strom_und_ein_spaeterer_Entzug_erreicht_ihn_als_Rechteereignis()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        await welt.GibAsync(board, welt.Tk, Boardstufe.Bearbeiten);
        var verteiler = new Ereignisverteiler();
        var abonnieren = new BoardstromAbonnieren(new BoardInfoLesen(welt.Verbindung), verteiler);

        using var abo = await abonnieren.AbonniereAsync(welt.Tk, "entwicklung", default);
        Assert.That(abo, Is.Not.Null, "Positivkontrolle: ohne Entzug beginnt der Strom");
        await new RechtEntziehen(welt.Verbindung, welt.Uhr, verteiler).AusfuehrenAsync(welt.Mi, "entwicklung", "tk", default);

        Assert.That(abo!.Meldungen.TryRead(out var ereignis), Is.True);
        Assert.That(BoardstromAbonnieren.VerlangtSichtbarkeitspruefung(ereignis!), Is.True);
        Assert.That(await abonnieren.AbonniereAsync(welt.Fr, "entwicklung", default), Is.Null, "ohne Recht kein Strom");
    }
}
