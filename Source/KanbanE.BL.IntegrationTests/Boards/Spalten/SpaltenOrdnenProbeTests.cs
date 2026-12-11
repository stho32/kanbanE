using KanbanE.BL.Boards.Spalten;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards.Spalten;

// Probe (a) aus ADR-0078 Entscheidung 3: verletzt eine einzige mengenorientierte UPDATE-Anweisung auf Position den Teilindex
// UX_Spalte_AktivePosition (eindeutig über BoardId, Position, nur aktive Spalten) innerhalb der Anweisung nicht?
// Scheitert sie mit 2601/2627, gilt der zweistufige Ersatz ohne neue Entscheidung.
[TestFixture]
public sealed class SpaltenOrdnenProbeTests
{
    [Test]
    public async Task Wenn_die_vierte_Spalte_an_Stelle_0_und_danach_die_erste_ans_Ende_geordnet_wird_dann_gelingt_jede_Anweisung_und_die_Positionen_sind_dicht()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var vierte = (Spaltenergebnis.Angelegt)await welt.LegeAnAsync("Blockiert");
        Assert.That(await welt.FolgeAsync(), Is.EqualTo("Zu erledigen|In Arbeit|Erledigt|Blockiert"));

        var ersteOrdnung = await welt.OrdneAsync(vierte.SpalteId, 0);

        Assert.That(ersteOrdnung, Is.TypeOf<Spaltenergebnis.Geordnet>());
        Assert.That(await welt.FolgeAsync(), Is.EqualTo("Blockiert|Zu erledigen|In Arbeit|Erledigt"));
        Assert.That(await welt.PositionenAsync(), Is.EqualTo("1,2,3,4"));

        var zweiteOrdnung = await welt.OrdneAsync(await welt.IdAsync("Blockiert"), int.MaxValue);

        Assert.That(zweiteOrdnung, Is.TypeOf<Spaltenergebnis.Geordnet>());
        Assert.That(await welt.FolgeAsync(), Is.EqualTo("Zu erledigen|In Arbeit|Erledigt|Blockiert"));
        Assert.That(await welt.PositionenAsync(), Is.EqualTo("1,2,3,4"));
    }

    [Test]
    public async Task Wenn_ein_Board_50_Spalten_hat_und_100_Zufallsfolgen_geordnet_werden_dann_ist_jede_Folge_danach_dicht_1_bis_50()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        for (var nummer = 4; nummer <= 50; nummer++)
        {
            Assert.That(await welt.LegeAnAsync($"Spalte {nummer}"), Is.TypeOf<Spaltenergebnis.Angelegt>());
        }

        var zufall = new Random(20261211);
        var erwartet = (await welt.FolgeAsync()).Split('|').ToList();
        for (var lauf = 0; lauf < 100; lauf++)
        {
            var name = erwartet[zufall.Next(erwartet.Count)];
            var index = zufall.Next(0, 50);
            var ergebnis = await welt.OrdneAsync(await welt.IdAsync(name), index);

            erwartet.Remove(name);
            erwartet.Insert(Math.Min(index, erwartet.Count), name);
            Assert.That(ergebnis, Is.TypeOf<Spaltenergebnis.Geordnet>().Or.TypeOf<Spaltenergebnis.StelleUnveraendert>(), $"Lauf {lauf}");
            Assert.That(await welt.FolgeAsync(), Is.EqualTo(string.Join('|', erwartet)), $"Lauf {lauf}");
            Assert.That(await welt.PositionenAsync(), Is.EqualTo(string.Join(',', Enumerable.Range(1, 50))), $"Lauf {lauf}");
        }
    }
}
