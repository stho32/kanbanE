using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards.Rechte;

[TestFixture]
public sealed class RechteRepositoryVerwaltungTests
{
    [Test]
    public async Task Wenn_Rechte_eingefuegt_geaendert_und_geloescht_werden_dann_zaehlt_der_Zaehler_die_Administratoren_mit()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        var rechte = new RechteRepository(welt.Verbindung);
        var spaeter = Rechtewelt.Zehn.AddHours(1);

        var gesperrt = await InTransaktionAsync(welt, async tx =>
        {
            var besteht = await rechte.SperreBoardAsync(tx, board.Id, default);
            await rechte.FuegeEinAsync(tx, board.Id, welt.Ab.Id, Boardstufe.Administrator, spaeter, default);
            await rechte.FuegeEinAsync(tx, board.Id, welt.Tk.Id, Boardstufe.Bearbeiten, spaeter, default);
            return (besteht, await rechte.ZaehleAdministratorenAsync(tx, board.Id, default));
        });

        Assert.That(gesperrt, Is.EqualTo((true, 2)));
        Assert.That(await welt.RechteAsync(board), Is.EqualTo("ab=3,mi=3,tk=2"));
        Assert.That(await welt.SeitAsync(board, welt.Tk), Is.EqualTo(spaeter));

        var nachHerabstufung = await InTransaktionAsync(welt, async tx =>
        {
            await rechte.AendereAsync(tx, board.Id, welt.Ab.Id, Boardstufe.Eingeladen, spaeter.AddHours(1), default);
            return await rechte.ZaehleAdministratorenAsync(tx, board.Id, default);
        });
        Assert.That(nachHerabstufung, Is.EqualTo(1));
        Assert.That(await welt.SeitAsync(board, welt.Ab), Is.EqualTo(spaeter.AddHours(1)));
        var zeile = await InTransaktionAsync(welt, tx => rechte.SperreZeileAsync(tx, board.Id, welt.Ab.Id, default));
        Assert.That(zeile, Is.EqualTo(new Rechtzeile(welt.Ab.Id, Boardstufe.Eingeladen, spaeter.AddHours(1))));

        await InTransaktionAsync(welt, async tx =>
        {
            await rechte.LoescheAsync(tx, board.Id, welt.Tk.Id, default);
            return 0;
        });
        Assert.That(await welt.RechteAsync(board), Is.EqualTo("ab=1,mi=3"));
        Assert.ThrowsAsync<InvalidOperationException>(() => InTransaktionAsync(welt, async tx =>
        {
            await rechte.LoescheAsync(tx, board.Id, welt.Tk.Id, default);
            return 0;
        }), "eine fehlende Zeile ist kein stiller Erfolg");
    }

    [Test]
    public async Task Wenn_die_Transaktion_scheitert_dann_bleiben_die_Rechte_wie_vorher()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        var rechte = new RechteRepository(welt.Verbindung);
        var vorher = await welt.ZustandAsync();

        Assert.ThrowsAsync<TimeoutException>(() => InTransaktionAsync<int>(welt, async tx =>
        {
            await rechte.FuegeEinAsync(tx, board.Id, welt.Jb.Id, Boardstufe.Eingeladen, Rechtewelt.Zehn, default);
            await rechte.AendereAsync(tx, board.Id, welt.Mi.Id, Boardstufe.Bearbeiten, Rechtewelt.Zehn, default);
            throw new TimeoutException("Haken");
        }));

        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_das_Board_geloescht_oder_unbekannt_ist_dann_gibt_es_keine_Sperre()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        var rechte = new RechteRepository(welt.Verbindung);
        await Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Board SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE Id = {board.Id};");

        Assert.That(await InTransaktionAsync(welt, tx => rechte.SperreBoardAsync(tx, board.Id, default)), Is.False);
        Assert.That(await InTransaktionAsync(welt, tx => rechte.SperreBoardAsync(tx, board.Id + 1000, default)), Is.False);
    }

    [TestCase(1)]
    [TestCase(20)]
    [TestCase(300)]
    public async Task Wenn_die_Zeilen_eines_Boards_gelesen_werden_dann_genau_diese_mit_einer_Abfrage(int berechtigte)
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        var anderes = await welt.LegeBoardAnAsync(welt.Xa, "Marketing");
        await welt.GibAsync(anderes, welt.Jb, Boardstufe.Eingeladen);
        await welt.GibVielenAsync(board, berechtigte - 1);
        var rechte = new RechteRepository(welt.Verbindung);

        var zeilen = await rechte.LiesZeilenAsync(board.Id, default);

        Assert.That(zeilen.Zeilenanzahl, Is.EqualTo(berechtigte));
        Assert.That(zeilen.Lesemass.Abfragen, Is.EqualTo(1));
        Assert.That(zeilen.Lesemass.GelieferteZeilen, Is.EqualTo(berechtigte), "nie Zeilen anderer Boards");
        Assert.That(zeilen[0].BenutzerId, Is.Not.EqualTo(welt.Xa.Id));
    }

    private static Task<T> InTransaktionAsync<T>(Rechtewelt welt, Func<SqlTransaktion, Task<T>> aktion) =>
        new SqlZugriff().MitVerbindungAsync(welt.Verbindung, sql => sql.InTransaktionAsync(aktion, default));
}
