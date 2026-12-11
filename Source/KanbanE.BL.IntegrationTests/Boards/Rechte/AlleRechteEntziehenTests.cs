using KanbanE.BL.Boards.Rechte;
using KanbanE.BL.Boards.Rechte.Verwaltung;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Testhilfen;
using static KanbanE.BL.IntegrationTests.Boards.Rechte.Rechteproben;

namespace KanbanE.BL.IntegrationTests.Boards.Rechte;

// B0410: alle Rechte eines Benutzers entziehen, je Board ein Ereignis, verwaiste Boards bestimmen (ADR-0043, Matrix I14).
[TestFixture]
public sealed class AlleRechteEntziehenTests
{
    [Test]
    public async Task Wenn_tk_alle_Rechte_verliert_dann_entstehen_drei_Entzuege_und_nur_Altsystem_ist_verwaist()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var altsystem = await welt.LegeBoardAnAsync(welt.Tk, "Altsystem");
        var entwicklung = await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        var personal = await welt.LegeBoardAnAsync(welt.Ab, "Personal");
        await welt.GibAsync(entwicklung, welt.Tk, Boardstufe.Bearbeiten);
        await welt.GibAsync(personal, welt.Tk, Boardstufe.Eingeladen);
        var andereVorher = await AndereRechteAsync(welt);

        var entzug = await EntzieheAsync(welt, welt.Tk.Id);

        Assert.That(entzug.AnzahlEntzogen, Is.EqualTo(3));
        Assert.That(Liste(entzug.Verwaiste), Is.EqualTo(new[] { new VerwaistesBoard(altsystem.Id, "altsystem", "Altsystem") }));
        Assert.That(entzug.Meldungen.Select(meldung => (meldung.BoardId, meldung.Art)),
            Is.EquivalentTo(new[] { (altsystem.Id, "recht.entzogen"), (entwicklung.Id, "recht.entzogen"), (personal.Id, "recht.entzogen") }));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardRecht WHERE BenutzerId = {welt.Tk.Id};"), Is.EqualTo(0));
        Assert.That(await AndereRechteAsync(welt), Is.EqualTo(andereVorher));
        foreach (var (board, stufe) in new[] { (altsystem, "administrator"), (entwicklung, "bearbeiten"), (personal, "eingeladen") })
        {
            var ereignis = (await welt.RechtereignisseAsync(board)).Single(e => e.Art == "recht.entzogen");
            Assert.That((ereignis.AlterWert, ereignis.NeuerWert, ereignis.BenutzerId, ereignis.PersonId, ereignis.Zeitpunkt),
                Is.EqualTo((Wert(welt.Tk, stufe), (string?)null, welt.Sa.Id, welt.Sa.EigenePersonId, Rechtewelt.Zehn)), board.Slug);
        }
    }

    [Test]
    public async Task Wenn_jb_kein_Recht_hat_dann_entsteht_nichts()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        await welt.LegeBoardAnAsync(welt.Mi, "Entwicklung");
        var vorher = await welt.ZustandAsync();

        var entzug = await EntzieheAsync(welt, welt.Jb.Id);

        Assert.That((entzug.AnzahlEntzogen, entzug.Verwaiste.Anzahl, entzug.Meldungen.Count), Is.EqualTo((0, 0, 0)));
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_tk_auf_1_10_und_30_Boards_Rechte_hat_dann_bleibt_die_Arbeit_gleich_und_jedes_Board_bekommt_ein_Ereignis()
    {
        var rundreisen = new List<long>();
        foreach (var boards in new[] { 1, 10, 30 })
        {
            await using var welt = await Rechtewelt.AnlegenAsync();
            for (var nummer = 0; nummer < boards; nummer++)
            {
                await welt.LegeBoardAnAsync(welt.Tk, $"Board {nummer:00}");
            }

            var (entzug, gezaehlt) = await EntzieheGezaehltAsync(welt, welt.Tk.Id);

            rundreisen.Add(gezaehlt);
            Assert.That(entzug.AnzahlEntzogen, Is.EqualTo(boards));
            Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardEreignis WHERE Art = 'recht.entzogen';"),
                Is.EqualTo(boards), "Ereignisse = Zahl der Boards");
            Assert.That(entzug.Verwaiste.Anzahl, Is.EqualTo(boards));
        }

        Assert.That(rundreisen.Distinct().Count(), Is.EqualTo(1), $"Rundreisen je Entzug: {string.Join(", ", rundreisen)}");
        Assert.That(rundreisen[0], Is.LessThanOrEqualTo(8), "Sperre, Entzug, Ereignisse, verwaiste Boards samt Beginn und Ende der Transaktion");
    }

    [Test]
    public async Task Wenn_die_Transaktion_nach_dem_Entzug_scheitert_dann_bleiben_Rechte_und_Ereignisse_unveraendert()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Tk, "Altsystem");
        var vorher = await welt.ZustandAsync();

        Assert.ThrowsAsync<InvalidOperationException>(() => new SqlZugriff().MitVerbindungAsync(welt.Verbindung, sql =>
            sql.InTransaktionAsync<int>(async tx =>
            {
                await new AlleRechteEntziehen().EntziehenAsync(tx, welt.Tk.Id, welt.Sa, Rechtewelt.Zehn, default);
                throw new InvalidOperationException("Abbruch nach dem Entzug");
            }, default)));

        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
        Assert.That(await welt.RechteAsync(board), Is.EqualTo("tk=3"));
    }

    private static List<VerwaistesBoard> Liste(VerwaisteBoards verwaiste)
    {
        var boards = new List<VerwaistesBoard>();
        foreach (var board in verwaiste)
        {
            boards.Add(board);
        }

        return boards;
    }

    private static Task<Rechteentzug> EntzieheAsync(Rechtewelt welt, int benutzerId) =>
        new SqlZugriff().MitVerbindungAsync(welt.Verbindung, sql =>
            sql.InTransaktionAsync(tx => new AlleRechteEntziehen().EntziehenAsync(tx, benutzerId, welt.Sa, Rechtewelt.Zehn, default), default));

    private static Task<(Rechteentzug Entzug, long Rundreisen)> EntzieheGezaehltAsync(Rechtewelt welt, int benutzerId) =>
        new SqlZugriff().MitVerbindungAsync(welt.Verbindung, async sql =>
        {
            sql.ZaehleGelieferteZeilen();
            var entzug = await sql.InTransaktionAsync(tx => new AlleRechteEntziehen().EntziehenAsync(tx, benutzerId, welt.Sa, Rechtewelt.Zehn, default),
                default);
            return (entzug, sql.Serverrundreisen());
        });

    private static async Task<string> AndereRechteAsync(Rechtewelt welt) =>
        (string)(await Datenbank.LiesWertAsync(welt.Verbindung, $"""
            SELECT STRING_AGG(CONCAT(BoardId, ':', BenutzerId, ':', Stufe), ';') WITHIN GROUP (ORDER BY BoardId, BenutzerId)
              FROM dbo.BoardRecht
             WHERE BenutzerId <> {welt.Tk.Id};
            """))!;
}
