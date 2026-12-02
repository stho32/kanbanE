using KanbanE.BL.Boards.Info;
using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Boards.Rechte.Verwaltung;
using KanbanE.BL.Ereignisse;
using static KanbanE.BL.IntegrationTests.Boards.Rechte.Rechteproben;

namespace KanbanE.BL.IntegrationTests.Boards.Rechte;

[TestFixture]
public sealed class RechtEntziehenTests
{
    [Test]
    public async Task Wenn_mi_drei_Rechte_gibt_und_tk_eines_entzieht_dann_sieht_tk_das_Board_nicht_mehr_und_die_Historie_nennt_alles()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        var verteiler = new AufzeichnenderVerteiler(welt.Verbindung);
        var setzen = new RechtSetzen(welt.Verbindung, welt.Uhr, verteiler);
        var entziehen = new RechtEntziehen(welt.Verbindung, welt.Uhr, verteiler);
        var sicht = new BoardInfoLesen(welt.Verbindung);
        await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "jb", Koerper("eingeladen"), default);
        await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "tk", Koerper("bearbeiten"), default);
        await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "ab", Koerper("administrator"), default);
        Assert.That(await sicht.SichtbareBoardIdAsync(welt.Tk, "entwicklung", default), Is.EqualTo(board.Id), "vorher sieht tk das Board");

        var entzogen = await entziehen.AusfuehrenAsync(welt.Mi, "entwicklung", "tk", default);

        Assert.That(entzogen, Is.EqualTo(new Entzugsergebnis.Entzogen(board.Id, welt.Tk.Id, Boardstufe.Bearbeiten)));
        Assert.That(await sicht.SichtbareBoardIdAsync(welt.Tk, "entwicklung", default), Is.Null, "die nächste Anfrage liest frisch");
        Assert.That(await sicht.SichtbareBoardIdAsync(welt.Jb, "entwicklung", default), Is.EqualTo(board.Id));
        Assert.That(await setzen.AusfuehrenAsync(welt.Ab, "entwicklung", "fr", Koerper("eingeladen"), default), Is.TypeOf<Rechtergebnis.RechtGesetzt>());
        Assert.That(await entziehen.AusfuehrenAsync(welt.Ab, "entwicklung", "fr", default), Is.TypeOf<Entzugsergebnis.Entzogen>());
        var ereignisse = await welt.RechtereignisseAsync(board);
        Assert.That(ereignisse.Take(4).Select(e => (e.Art, e.AlterWert, e.NeuerWert)), Is.EqualTo(new[]
        {
            ("recht.gewaehrt", (string?)null, (string?)"""{"kuerzel":"jb","stufe":"eingeladen"}"""),
            ("recht.gewaehrt", null, """{"kuerzel":"tk","stufe":"bearbeiten"}"""),
            ("recht.gewaehrt", null, """{"kuerzel":"ab","stufe":"administrator"}"""),
            ("recht.entzogen", """{"kuerzel":"tk","stufe":"bearbeiten"}""", null)
        }));
        Assert.That(ereignisse.Any(e => $"{e.AlterWert}{e.NeuerWert}".Contains(Rechtewelt.MarkeAnmeldename, StringComparison.Ordinal)), Is.False);
        Assert.That(verteiler.Meldungen.Select(m => (m.Ereignis.Art, m.WarSichtbar)).Skip(3).First(), Is.EqualTo(("recht.entzogen", true)));
    }

    [Test]
    public async Task Wenn_keine_Zeile_da_ist_dann_bleibt_es_still_und_ohne_Ereignis()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        var verteiler = new AufzeichnenderVerteiler(welt.Verbindung);
        var entziehen = new RechtEntziehen(welt.Verbindung, welt.Uhr, verteiler);
        var vorher = await welt.ZustandAsync();

        Assert.That(await entziehen.AusfuehrenAsync(welt.Mi, "entwicklung", "fr", default), Is.EqualTo(new Entzugsergebnis.NichtVorhanden(board.Id)));
        Assert.That(await entziehen.AusfuehrenAsync(welt.Mi, "entwicklung", "fr", default), Is.EqualTo(new Entzugsergebnis.NichtVorhanden(board.Id)));
        Assert.That(await entziehen.AusfuehrenAsync(welt.Mi, "entwicklung", "zz87zz", default), Is.EqualTo(new Entzugsergebnis.ZielUnbekannt(board.Id)));
        Assert.That(await entziehen.AusfuehrenAsync(welt.Mi, "entwicklung", "JB", default), Is.EqualTo(new Entzugsergebnis.ZielUnbekannt(board.Id)));
        Assert.That(await entziehen.AusfuehrenAsync(welt.Mi, "entwicklung", "sa", default), Is.EqualTo(new Entzugsergebnis.ZielSuperadmin(board.Id)));
        Assert.That(await entziehen.AusfuehrenAsync(welt.Sa, "entwicklung", "sa", default), Is.EqualTo(new Entzugsergebnis.ZielSuperadmin(board.Id)));

        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
        Assert.That(verteiler.Meldungen, Is.Empty);
    }

    [Test]
    public async Task Wenn_jemand_das_Board_nicht_verwaltet_dann_bleibt_jede_Zeile()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        await welt.LegeBoardAnAsync(welt.Xa, "Marketing");
        await welt.GibAsync(board, welt.Tk, Boardstufe.Bearbeiten);
        await welt.GibAsync(board, welt.Jb, Boardstufe.Eingeladen);
        var entziehen = new RechtEntziehen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        var vorher = await welt.ZustandAsync();

        Assert.That(await entziehen.AusfuehrenAsync(welt.Tk, "entwicklung", "jb", default), Is.EqualTo(new Entzugsergebnis.NichtVerwaltet(board.Id)));
        Assert.That(await entziehen.AusfuehrenAsync(welt.Jb, "entwicklung", "JB", default), Is.EqualTo(new Entzugsergebnis.NichtVerwaltet(board.Id)));
        Assert.That(await entziehen.AusfuehrenAsync(welt.Fr, "entwicklung", "jb", default), Is.EqualTo(new Entzugsergebnis.BoardUnbekannt()));
        Assert.That(await entziehen.AusfuehrenAsync(welt.Xa, "entwicklung", "jb", default), Is.EqualTo(new Entzugsergebnis.BoardUnbekannt()));

        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_die_einzige_Administratorin_entzogen_werden_soll_dann_bleibt_sie_auch_gegen_den_Superadmin()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        await welt.GibAsync(board, welt.Tk, Boardstufe.Bearbeiten);
        var entziehen = new RechtEntziehen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        var setzen = new RechtSetzen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler());
        var vorher = await welt.ZustandAsync();

        Assert.That(await entziehen.AusfuehrenAsync(welt.Mi, "entwicklung", "mi", default), Is.EqualTo(new Entzugsergebnis.LetzterAdministrator(board.Id)));
        Assert.That(await entziehen.AusfuehrenAsync(welt.Sa, "entwicklung", "mi", default), Is.EqualTo(new Entzugsergebnis.LetzterAdministrator(board.Id)));
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));

        await setzen.AusfuehrenAsync(welt.Mi, "entwicklung", "tk", Koerper("administrator"), default);
        Assert.That(await entziehen.AusfuehrenAsync(welt.Mi, "entwicklung", "mi", default), Is.TypeOf<Entzugsergebnis.Entzogen>(),
            "als eine von zweien gelingt der eigene Entzug");
        Assert.That(await welt.RechteAsync(board), Is.EqualTo("tk=3"));
        Assert.That(await entziehen.AusfuehrenAsync(welt.Mi, "entwicklung", "tk", default), Is.EqualTo(new Entzugsergebnis.BoardUnbekannt()),
            "danach sieht mi das Board nicht mehr");
    }

    [Test]
    public async Task Wenn_zwei_Administratoren_sich_gleichzeitig_gegenseitig_entziehen_dann_gelingt_in_zwanzig_Laeufen_genau_einer()
    {
        for (var lauf = 0; lauf < 20; lauf++)
        {
            await using var welt = await Rechtewelt.AnlegenAsync();
            var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
            await welt.GibAsync(board, welt.Ab, Boardstufe.Administrator);
            var treffpunkt = new Treffpunkt(2);
            var entziehen = new RechtEntziehen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler(), NachDerVorpruefung(treffpunkt.AnkommenAsync));

            var ergebnisse = await Task.WhenAll(
                entziehen.AusfuehrenAsync(welt.Mi, "entwicklung", "ab", default),
                entziehen.AusfuehrenAsync(welt.Ab, "entwicklung", "mi", default));

            Assert.That(ergebnisse.Count(e => e is Entzugsergebnis.Entzogen), Is.EqualTo(1), $"Lauf {lauf}");
            Assert.That(await welt.AdministratorenAsync(board), Is.EqualTo(1), $"Lauf {lauf}");
        }
    }

    [Test]
    public async Task Wenn_zwei_Administratoren_sich_gleichzeitig_selbst_entziehen_dann_bleibt_in_zwanzig_Laeufen_einer()
    {
        for (var lauf = 0; lauf < 20; lauf++)
        {
            await using var welt = await Rechtewelt.AnlegenAsync();
            var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
            await welt.GibAsync(board, welt.Ab, Boardstufe.Administrator);
            var treffpunkt = new Treffpunkt(2);
            var entziehen = new RechtEntziehen(welt.Verbindung, welt.Uhr, new LeererEreignisverteiler(), NachDerVorpruefung(treffpunkt.AnkommenAsync));

            var ergebnisse = await Task.WhenAll(
                entziehen.AusfuehrenAsync(welt.Mi, "entwicklung", "mi", default),
                entziehen.AusfuehrenAsync(welt.Ab, "entwicklung", "ab", default));

            Assert.That(ergebnisse.Count(e => e is Entzugsergebnis.Entzogen), Is.EqualTo(1), $"Lauf {lauf}");
            Assert.That(ergebnisse.Count(e => e is Entzugsergebnis.LetzterAdministrator), Is.EqualTo(1), $"Lauf {lauf}");
            Assert.That(await welt.AdministratorenAsync(board), Is.EqualTo(1), $"Lauf {lauf}");
        }
    }

    [Test]
    public async Task Wenn_das_Ereignis_nach_dem_Loeschen_scheitert_dann_bleibt_die_Zeile()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        await welt.GibAsync(board, welt.Tk, Boardstufe.Bearbeiten);
        var verteiler = new AufzeichnenderVerteiler(welt.Verbindung);
        var scheitert = new RechtEntziehen(welt.Verbindung, welt.Uhr, verteiler, NachDemSchreiben(() => throw new TimeoutException("Haken")));
        var vorher = await welt.ZustandAsync();

        Assert.ThrowsAsync<TimeoutException>(() => scheitert.AusfuehrenAsync(welt.Mi, "entwicklung", "tk", default));

        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
        Assert.That(verteiler.Meldungen, Is.Empty);
        Assert.That(await new RechtEntziehen(welt.Verbindung, welt.Uhr, verteiler).AusfuehrenAsync(welt.Mi, "entwicklung", "tk", default),
            Is.TypeOf<Entzugsergebnis.Entzogen>(), "Positivkontrolle ohne Haken");
        Assert.That(verteiler.Meldungen, Has.Count.EqualTo(1));
    }
}
