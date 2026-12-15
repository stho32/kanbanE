using KanbanE.BL.Boards.Ansicht;
using KanbanE.BL.Boards.Spalten;
using KanbanE.BL.Boards.Spalteneinstellungen;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards.Spalten;

// R00117 F0078 B1196: das Boardlesen kostet bei 3 und bei 50 aktiven Spalten gleich viele Anweisungen, und die Leser folgen den Schreibern der Spalten
// (Reihenfolge, Name, Abschlussspalte = höchste aktive Position).
[TestFixture]
public sealed class SpaltenImBoardlesenTests
{
    [Test]
    public async Task Wenn_das_Board_3_oder_50_Spalten_hat_dann_kostet_das_Boardlesen_gleich_viele_Anweisungen()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        using var befehle = new Befehlszaehler(welt.Verbindung);
        var lesen = new BoardAnsehen(welt.Verbindung);
        var vorDrei = befehle.Stand;
        var beiDrei = await lesen.AusfuehrenAsync(welt.Welt.Mi, "entwicklung", new(null, false));
        var anweisungenBeiDrei = befehle.Stand - vorDrei;
        for (var nummer = 4; nummer <= 50; nummer++)
        {
            await welt.LegeAnAsync($"Spalte {nummer}");
        }

        var vorFuenfzig = befehle.Stand;
        var beiFuenfzig = await lesen.AusfuehrenAsync(welt.Welt.Mi, "entwicklung", new(null, false));
        var anweisungenBeiFuenfzig = befehle.Stand - vorFuenfzig;

        Assert.That(anweisungenBeiFuenfzig, Is.EqualTo(anweisungenBeiDrei));
        Assert.That(((Boardleseergebnis.Gefunden)beiDrei).Sicht.Spalten.Spaltenanzahl, Is.EqualTo(3));
        Assert.That(((Boardleseergebnis.Gefunden)beiFuenfzig).Sicht.Spalten.Spaltenanzahl, Is.EqualTo(50));
    }

    [Test]
    public async Task Wenn_Spalten_angelegt_geordnet_und_entfernt_werden_dann_zeigt_das_Boardlesen_Reihenfolge_Namen_und_Abschlussspalte()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var lesen = new BoardAnsehen(welt.Verbindung);
        var blockiert = ((Spaltenergebnis.Angelegt)await welt.LegeAnAsync("Blockiert")).SpalteId;

        Assert.That(await NamenAsync(lesen, welt), Is.EqualTo(new[] { "Zu erledigen", "In Arbeit", "Erledigt", "Blockiert" }));
        Assert.That(await AbschlussAsync(lesen, welt), Is.EqualTo("Blockiert"), "angelegt am Ende ist die neue Spalte die Abschlussspalte");

        await welt.OrdneAsync(blockiert, 0);
        Assert.That(await NamenAsync(lesen, welt), Is.EqualTo(new[] { "Blockiert", "Zu erledigen", "In Arbeit", "Erledigt" }));
        Assert.That(await AbschlussAsync(lesen, welt), Is.EqualTo("Erledigt"));

        await welt.BenenneUmAsync(await welt.IdAsync("Erledigt"), "Fertig");
        await welt.EntferneAsync(await welt.IdAsync("In Arbeit"));
        Assert.That(await NamenAsync(lesen, welt), Is.EqualTo(new[] { "Blockiert", "Zu erledigen", "Fertig" }));
        Assert.That(await AbschlussAsync(lesen, welt), Is.EqualTo("Fertig"));
    }

    // R00149 F0120 B1531 (ADR-0103 Entscheidung 5): die fünf Einstellungen stehen je Spalte in derselben einen Abfrage; ohne gesetzten Wert die Vorgabe.
    [Test]
    public async Task Wenn_Einstellungen_gesetzt_sind_dann_traegt_jede_Spalte_ihre_fuenf_Werte_in_derselben_einen_Abfrage()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        await welt.StelleEinAsync(await welt.IdAsync("In Arbeit"), """{"wipGrenze":3,"notiz":"nur Fertiges","farbe":"green","eigentuemer":"human","datumstrenner":true}""");
        var lesen = new BoardAnsehen(welt.Verbindung);

        var sicht = ((Boardleseergebnis.Gefunden)await lesen.AusfuehrenAsync(welt.Welt.Mi, "entwicklung", new(null, false))).Sicht;

        var werte = Alle(sicht).ToDictionary(spalte => spalte.Name, spalte => spalte.Einstellung);
        Assert.That(werte["In Arbeit"], Is.EqualTo(new Spalteneinstellung(3, "nur Fertiges", "green", "human", true)));
        Assert.That(werte["Zu erledigen"], Is.EqualTo(Spalteneinstellung.Vorgabe));
        Assert.That(werte["Erledigt"], Is.EqualTo(Spalteneinstellung.Vorgabe));
    }

    private static async Task<string[]> NamenAsync(BoardAnsehen lesen, Spaltenwelt welt)
    {
        var sicht = ((Boardleseergebnis.Gefunden)await lesen.AusfuehrenAsync(welt.Welt.Mi, "entwicklung", new(null, false))).Sicht;
        return [.. Alle(sicht).Select(spalte => spalte.Name)];
    }

    private static async Task<string> AbschlussAsync(BoardAnsehen lesen, Spaltenwelt welt)
    {
        var sicht = ((Boardleseergebnis.Gefunden)await lesen.AusfuehrenAsync(welt.Welt.Mi, "entwicklung", new(null, false))).Sicht;
        return Alle(sicht).Single(spalte => spalte.IstAbschluss).Name;
    }

    private static List<Spaltensicht> Alle(Boardsicht sicht)
    {
        var spalten = new List<Spaltensicht>();
        foreach (var spalte in sicht.Spalten)
        {
            spalten.Add(spalte);
        }

        return spalten;
    }
}
