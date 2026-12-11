using System.Text.Json;
using KanbanE.BL.Boards.Spalten;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards.Spalten;

[TestFixture]
public sealed class SpaltenOrdnenEntfernenTests
{
    // R00117 US-2: „Blockiert“ an Stelle 0, danach „Zu erledigen“ an Stelle 9 (= ans Ende).
    [Test]
    public async Task Wenn_Blockiert_an_0_und_Zu_erledigen_an_9_geordnet_wird_dann_gilt_die_Folge_mit_je_einem_Ereignis_mit_voller_Folge_und_einem_Weckruf()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var blockiert = ((Spaltenergebnis.Angelegt)await welt.LegeAnAsync("Blockiert")).SpalteId;
        var zuErledigen = await welt.IdAsync("Zu erledigen");
        var inArbeit = await welt.IdAsync("In Arbeit");
        var erledigt = await welt.IdAsync("Erledigt");
        welt.Verteiler.Meldungen.Clear();

        var erste = await welt.OrdneAsync(blockiert, 0);
        var zweite = await welt.OrdneAsync(zuErledigen, 9);

        Assert.That(erste, Is.EqualTo(new Spaltenergebnis.Geordnet(welt.Board.Id, blockiert, 0)));
        Assert.That(zweite, Is.EqualTo(new Spaltenergebnis.Geordnet(welt.Board.Id, zuErledigen, 3)));
        Assert.That(await welt.FolgeAsync(), Is.EqualTo("Blockiert|In Arbeit|Erledigt|Zu erledigen"));
        Assert.That(await welt.PositionenAsync(), Is.EqualTo("1,2,3,4"));
        var ereignisse = await GeordnetAsync(welt);
        Assert.That(ereignisse, Has.Count.EqualTo(2));
        Assert.That(ereignisse[0].Alt, Is.EqualTo(new[] { zuErledigen, inArbeit, erledigt, blockiert }));
        Assert.That(ereignisse[0].Neu, Is.EqualTo(new[] { blockiert, zuErledigen, inArbeit, erledigt }));
        Assert.That(ereignisse[1].Alt, Is.EqualTo(new[] { blockiert, zuErledigen, inArbeit, erledigt }));
        Assert.That(ereignisse[1].Neu, Is.EqualTo(new[] { blockiert, inArbeit, erledigt, zuErledigen }));
        Assert.That(welt.Verteiler.Meldungen.Select(m => m.Ereignis.Art), Is.EqualTo(new[] { "spalte.geordnet", "spalte.geordnet" }));
        Assert.That(welt.Verteiler.Meldungen.Select(m => m.Ereignis.SpalteId), Is.EqualTo(new int?[] { blockiert, zuErledigen }));
        Assert.That(welt.Verteiler.Meldungen.All(m => m.WarSichtbar), Is.True);
    }

    [TestCase(3)]
    [TestCase(9)]
    [TestCase(int.MaxValue)]
    public async Task Wenn_die_Spalte_schon_an_der_Stelle_steht_dann_ist_es_200_ohne_Schreiben_Ereignis_und_Weckruf(int index)
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var letzte = ((Spaltenergebnis.Angelegt)await welt.LegeAnAsync("Blockiert")).SpalteId;
        welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.ZeilenallerTabellenAsync();
        var spalten = await welt.SpaltenzeilenAsync();

        var ergebnis = await welt.OrdneAsync(letzte, index);

        Assert.That(ergebnis, Is.EqualTo(new Spaltenergebnis.StelleUnveraendert(letzte, 3)));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher));
        Assert.That(await welt.SpaltenzeilenAsync(), Is.EqualTo(spalten));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_die_Stelle_riesig_ist_dann_kommt_die_Spalte_ans_Ende_ohne_Ueberlauf()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();

        var ergebnis = await welt.OrdneAsync(await welt.IdAsync("Zu erledigen"), int.MaxValue);
        var angelegt = await welt.LegeAnAsync("QA", int.MaxValue);

        Assert.That(ergebnis, Is.TypeOf<Spaltenergebnis.Geordnet>());
        Assert.That(angelegt, Is.TypeOf<Spaltenergebnis.Angelegt>());
        Assert.That(await welt.FolgeAsync(), Is.EqualTo("In Arbeit|Erledigt|Zu erledigen|QA"));
    }

    [Test]
    public async Task Wenn_QA_an_Stelle_2_angelegt_wird_dann_steht_sie_vor_Erledigt_und_Erledigt_bleibt_die_Abschlussspalte()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();

        var ergebnis = (Spaltenergebnis.Angelegt)await welt.LegeAnAsync("QA", 2);

        Assert.That(ergebnis.Index, Is.EqualTo(2));
        Assert.That(await welt.FolgeAsync(), Is.EqualTo("Zu erledigen|In Arbeit|QA|Erledigt"));
        Assert.That(await welt.PositionenAsync(), Is.EqualTo("1,2,3,4"));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            SELECT TOP (1) Name
              FROM dbo.Spalte
             WHERE BoardId = {welt.Board.Id}
               AND EntferntAm IS NULL
             ORDER BY Position DESC;
            """), Is.EqualTo("Erledigt"));
    }

    [Test]
    public async Task Wenn_Positionen_Luecken_haben_dann_macht_jedes_Schreiben_sie_wieder_dicht()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            UPDATE dbo.Spalte SET Position = Position * 10 WHERE BoardId = {welt.Board.Id};
            """);

        var ergebnis = await welt.LegeAnAsync("Neu", 1);

        Assert.That(ergebnis, Is.TypeOf<Spaltenergebnis.Angelegt>());
        Assert.That(await welt.FolgeAsync(), Is.EqualTo("Zu erledigen|Neu|In Arbeit|Erledigt"));
        Assert.That(await welt.PositionenAsync(), Is.EqualTo("1,2,3,4"));
    }

    [Test]
    public async Task Wenn_die_Spalte_schon_an_der_Stelle_steht_und_Positionen_Luecken_haben_dann_macht_Ordnen_sie_dicht_ohne_Ereignis()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Spalte SET Position = Position * 10 WHERE BoardId = {welt.Board.Id};");
        welt.Verteiler.Meldungen.Clear();
        var ereignisse = await welt.ZeilenAsync("dbo.BoardEreignis");

        var ergebnis = await welt.OrdneAsync(await welt.IdAsync("Erledigt"), int.MaxValue);

        Assert.That(ergebnis, Is.TypeOf<Spaltenergebnis.StelleUnveraendert>());
        Assert.That(await welt.PositionenAsync(), Is.EqualTo("1,2,3"));
        Assert.That(await welt.ZeilenAsync("dbo.BoardEreignis"), Is.EqualTo(ereignisse), "kein Ereignis, die Folge blieb");
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_das_Board_3_oder_50_Spalten_hat_dann_kostet_Ordnen_und_Entfernen_gleich_viele_Anweisungen()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        using var befehle = new Befehlszaehler(welt.Verbindung);
        var beiDrei = await MissAsync(welt, befehle, "Drei");
        for (var nummer = 5; nummer <= 49; nummer++)
        {
            await welt.LegeAnAsync($"Spalte {nummer}");
        }

        var beiFuenfzig = await MissAsync(welt, befehle, "Fünfzig");

        Assert.That(beiFuenfzig, Is.EqualTo(beiDrei));
    }

    [Test]
    public async Task Wenn_Review_zwei_Karten_hat_dann_ist_Entfernen_409_nicht_leer_mit_Zahl_und_nichts_aendert_sich()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var review = ((Spaltenergebnis.Angelegt)await welt.LegeAnAsync("Review", 1)).SpalteId;
        await welt.PlatziereAsync(review, 1024, Guid.NewGuid());
        await welt.PlatziereAsync(review, 2048, Guid.NewGuid());
        welt.Verteiler.Meldungen.Clear();
        var vorher = await welt.ZeilenallerTabellenAsync();
        var spalten = await welt.SpaltenzeilenAsync();

        var ergebnis = await welt.EntferneAsync(review);

        Assert.That(ergebnis, Is.EqualTo(new Spaltenergebnis.NichtLeer(welt.Board.Id, 2)));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher));
        Assert.That(await welt.SpaltenzeilenAsync(), Is.EqualTo(spalten));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_die_vierte_Spalte_leer_ist_dann_ist_Entfernen_ein_weiches_204_mit_dichten_Positionen_einem_Ereignis_und_einem_Weckruf()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var blockiert = ((Spaltenergebnis.Angelegt)await welt.LegeAnAsync("Blockiert", 1)).SpalteId;
        var karte = Guid.NewGuid();
        await welt.PlatziereAsync(await welt.IdAsync("Erledigt"), 1024, karte);
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            INSERT INTO dbo.Spaltenwechsel (Zeitpunkt, GeschriebenAm, Nachgetragen, BenutzerId, AufgabeId, BoardId, VonSpalteId, NachSpalteId)
                 VALUES (SYSDATETIMEOFFSET(), SYSDATETIMEOFFSET(), 0, {welt.Welt.Mi.Id}, '{karte}', {welt.Board.Id}, NULL, {blockiert});
            """);
        welt.Verteiler.Meldungen.Clear();
        welt.Welt.Uhr.Jetzt = welt.Welt.Uhr.Jetzt.AddMinutes(1);
        var zeilenvorher = await welt.ZeilenAsync("dbo.Spalte");

        var ergebnis = await welt.EntferneAsync(blockiert);

        Assert.That(ergebnis, Is.EqualTo(new Spaltenergebnis.Entfernt(welt.Board.Id, blockiert)));
        Assert.That(await welt.FolgeAsync(), Is.EqualTo("Zu erledigen|In Arbeit|Erledigt"));
        Assert.That(await welt.PositionenAsync(), Is.EqualTo("1,2,3"));
        Assert.That(await welt.ZeilenAsync("dbo.Spalte"), Is.EqualTo(zeilenvorher), "die Zeile bleibt");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Spalte WHERE Id = {blockiert} AND EntferntAm = '{welt.Welt.Uhr.Jetzt:O}';"), Is.EqualTo(1));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardEreignis WHERE Art = 'spalte.entfernt';"), Is.EqualTo(1));
        Assert.That(welt.Verteiler.Meldungen.Single().Ereignis.Art, Is.EqualTo("spalte.entfernt"));
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            SELECT s.Name
              FROM dbo.Spaltenwechsel w
              JOIN dbo.Spalte s ON s.Id = w.NachSpalteId
             WHERE w.NachSpalteId = {blockiert};
            """), Is.EqualTo("Blockiert"), "die Historie nennt den Namen der entfernten Spalte");

        var zweites = await welt.EntferneAsync(blockiert);

        Assert.That(zweites, Is.EqualTo(new Spaltenergebnis.SpalteUnbekannt(welt.Board.Id)));
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(1), "kein zweiter Weckruf");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardEreignis WHERE Art = 'spalte.entfernt';"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_eine_Spalte_in_der_Mitte_entfernt_wird_dann_ruecken_die_folgenden_nach_und_Karten_in_ihnen_bleiben()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var karte = Guid.NewGuid();
        var erledigt = await welt.IdAsync("Erledigt");
        await welt.PlatziereAsync(erledigt, 1024, karte);

        var ergebnis = await welt.EntferneAsync(await welt.IdAsync("In Arbeit"));

        Assert.That(ergebnis, Is.TypeOf<Spaltenergebnis.Entfernt>());
        Assert.That(await welt.FolgeAsync(), Is.EqualTo("Zu erledigen|Erledigt"));
        Assert.That(await welt.PositionenAsync(), Is.EqualTo("1,2"));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Platz WHERE SpalteId = {erledigt};"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_nur_eine_aktive_Spalte_da_ist_dann_ist_sie_die_letzte_und_nicht_entfernbar()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        await welt.EntferneAsync(await welt.IdAsync("In Arbeit"));
        await welt.EntferneAsync(await welt.IdAsync("Erledigt"));
        var vorher = await welt.ZeilenallerTabellenAsync();

        var ergebnis = await welt.EntferneAsync(await welt.IdAsync("Zu erledigen"));

        Assert.That(ergebnis, Is.EqualTo(new Spaltenergebnis.Letzte(welt.Board.Id)));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_eine_Einstellung_auf_die_Spalte_verweist_dann_ist_Entfernen_409_in_Verwendung_ohne_Zahl()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();
        var verweise = new[]
        {
            Spaltenverweise.Bestand[0],
            new Spaltenverweis("dbo.Einstellung", "SELECT 1;", Verweisart.Einstellung)
        };
        var entfernen = new SpalteEntfernen(welt.Zugang, welt.Welt.Uhr, welt.Verteiler, verweise, null, null);
        var vorher = await welt.ZeilenallerTabellenAsync();

        var ergebnis = await entfernen.AusfuehrenAsync(welt.Welt.Mi, await welt.ErlaubtAsync(welt.Welt.Mi), await welt.IdAsync("In Arbeit"), default);

        Assert.That(ergebnis, Is.EqualTo(new Spaltenergebnis.InVerwendung(welt.Board.Id)));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(vorher));
    }

    private static async Task<(long Anordnen, long Entfernen)> MissAsync(Spaltenwelt welt, Befehlszaehler befehle, string name)
    {
        var angelegt = (Spaltenergebnis.Angelegt)await welt.LegeAnAsync($"neu {name}");
        var start = befehle.Stand;
        await welt.OrdneAsync(angelegt.SpalteId, 0);
        var nachOrdnen = befehle.Stand;
        await welt.EntferneAsync(angelegt.SpalteId);
        return (nachOrdnen - start, befehle.Stand - nachOrdnen);
    }

    private static async Task<List<(int[] Alt, int[] Neu)>> GeordnetAsync(Spaltenwelt welt)
    {
        var zeilen = (string)(await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT STRING_AGG(CONCAT(AlterWert, '#', NeuerWert), N'~') WITHIN GROUP (ORDER BY Nr)
              FROM dbo.BoardEreignis
             WHERE Art = 'spalte.geordnet';
            """))!;
        var ergebnis = new List<(int[], int[])>();
        foreach (var zeile in zeilen.Split('~'))
        {
            var teile = zeile.Split('#');
            ergebnis.Add((Ids(teile[0]), Ids(teile[1])));
        }

        return ergebnis;
    }

    private static int[] Ids(string json)
    {
        using var dokument = JsonDocument.Parse(json);
        return [.. dokument.RootElement.GetProperty("spalteIds").EnumerateArray().Select(id => id.GetInt32())];
    }
}
