using KanbanE.BL.Benutzer.Anzeige;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Boards.Rechte;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Benutzer.Anzeige;

[TestFixture]
public sealed class BenutzeranzeigeRepositoryTests
{
    private const int SperrzeitUeberschritten = 1222;

    [Test]
    public async Task Wenn_ein_Kuerzel_gesperrt_wird_dann_nennt_es_Id_Name_und_Superadmin_und_haelt_die_Zeile_bis_zum_Ende()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var anzeige = new BenutzeranzeigeRepository(welt.Verbindung);
        var zugriff = new SqlZugriff();
        var zweiteWartet = new TaskCompletionSource<int>();

        var gesperrt = await zugriff.MitVerbindungAsync(welt.Verbindung, sql => sql.InTransaktionAsync(async tx =>
        {
            var ziel = await anzeige.SperreAktivenNachKuerzelAsync(tx, "jb", default);
            zweiteWartet.SetResult(await FehlerDerZweitenSperreAsync(welt.Verbindung, anzeige, "jb"));
            return ziel;
        }, default));

        Assert.That(gesperrt, Is.EqualTo(new Zielbenutzer(welt.Jb.Id, "jb", "Jonas Bauer", false)));
        Assert.That(await zweiteWartet.Task, Is.EqualTo(SperrzeitUeberschritten), "die zweite Transaktion wartet auf die Sperre");
        Assert.That(await FehlerDerZweitenSperreAsync(welt.Verbindung, anzeige, "jb"), Is.Zero, "nach dem Ende ist die Zeile frei");
        var superadmin = await InTransaktionAsync(welt.Verbindung, tx => anzeige.SperreAktivenNachKuerzelAsync(tx, "sa", default));
        Assert.That(superadmin, Is.EqualTo(new Zielbenutzer(welt.Sa.Id, "sa", "Superadmin", true)));
    }

    [Test]
    public async Task Wenn_ein_Kuerzel_unbekannt_ist_dann_liefern_Sperren_und_Lesen_nichts()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var anzeige = new BenutzeranzeigeRepository(welt.Verbindung);

        foreach (var kuerzel in new[] { "zz87zz", "info", "bewegen", "j" })
        {
            Assert.That(await InTransaktionAsync(welt.Verbindung, tx => anzeige.SperreAktivenNachKuerzelAsync(tx, kuerzel, default)), Is.Null, kuerzel);
            Assert.That(await InTransaktionAsync(welt.Verbindung, tx => anzeige.LiesAktivenNachKuerzelAsync(tx, kuerzel, default)), Is.Null, kuerzel);
        }

        Assert.That(await InTransaktionAsync(welt.Verbindung, tx => anzeige.LiesAktivenNachKuerzelAsync(tx, "tk", default)),
            Is.EqualTo(new Zielbenutzer(welt.Tk.Id, "tk", "Tom Kraus", false)), "Positivkontrolle");
    }

    [TestCase("JB")]
    [TestCase("Jb")]
    [TestCase("jb ")]
    [TestCase(" jb")]
    [TestCase("j b")]
    [TestCase("abcdefghi")]
    [TestCase("")]
    [TestCase("..")]
    [TestCase("../")]
    [TestCase("%2e%2e")]
    [TestCase("jb/..")]
    [TestCase("jb\0")]
    [TestCase("jb\n")]
    [TestCase("jb\r\n")]
    [TestCase("jb'--")]
    [TestCase("jb';DROP TABLE dbo.Benutzer;--")]
    [TestCase("%6ab")]
    [TestCase("ｊｂ")]
    [TestCase("јb")]
    [TestCase("jb́")]
    [TestCase("ß")]
    [TestCase("İ")]
    [TestCase("marke-kuerzel-87")]
    public async Task Wenn_ein_Kuerzel_die_falsche_Form_hat_dann_ist_es_unbekannt_ohne_Abfrage(string kuerzel)
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var anzeige = new BenutzeranzeigeRepository(welt.Verbindung);
        await using var sql = new SqlVerbindung(welt.Verbindung);
        await sql.OeffnenAsync(default);
        sql.ZaehleGelieferteZeilen();

        var gesperrt = await sql.InTransaktionAsync(tx => anzeige.SperreAktivenNachKuerzelAsync(tx, kuerzel, default), default);
        var gelesen = await sql.InTransaktionAsync(tx => anzeige.LiesAktivenNachKuerzelAsync(tx, kuerzel, default), default);

        Assert.That(gesperrt, Is.Null);
        Assert.That(gelesen, Is.Null);
        Assert.That(sql.GelieferteAbfragen(), Is.Zero);
    }

    [Test]
    public async Task Wenn_ein_Kuerzel_mit_Ziffer_beginnt_dann_liest_es_genau_seinen_Benutzer_zurueck()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var einsA = await welt.LegeBenutzerAnAsync("1a", "Eins A");
        var nullAcht = await welt.LegeBenutzerAnAsync("007", "Null Null Sieben");
        var anzeige = new BenutzeranzeigeRepository(welt.Verbindung);

        Assert.That(await InTransaktionAsync(welt.Verbindung, tx => anzeige.SperreAktivenNachKuerzelAsync(tx, "1a", default)),
            Is.EqualTo(new Zielbenutzer(einsA.Id, "1a", "Eins A", false)));
        Assert.That(await InTransaktionAsync(welt.Verbindung, tx => anzeige.SperreAktivenNachKuerzelAsync(tx, "007", default)),
            Is.EqualTo(new Zielbenutzer(nullAcht.Id, "007", "Null Null Sieben", false)));
        Assert.That(await InTransaktionAsync(welt.Verbindung, tx => anzeige.SperreAktivenNachKuerzelAsync(tx, "7", default)), Is.Null);
    }

    [TestCase(1)]
    [TestCase(20)]
    [TestCase(300)]
    public async Task Wenn_Anzeigen_fuer_viele_Ids_gelesen_werden_dann_genuegt_ein_Aufruf_ohne_Anmeldenamen(int anzahl)
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var board = await welt.LegeBoardAnAsync(welt.Mi, "Viele");
        await welt.GibVielenAsync(board, anzahl - 1);
        var ids = await IdsAsync(welt.Verbindung, board.Id);
        var anzeige = new BenutzeranzeigeRepository(welt.Verbindung);

        var gelesen = await anzeige.LiesAnzeigeAsync(ids, default);

        Assert.That(ids, Has.Length.EqualTo(anzahl));
        Assert.That(gelesen.Anzahl, Is.EqualTo(anzahl));
        Assert.That(gelesen.Lesemass.Abfragen, Is.EqualTo(1));
        Assert.That(gelesen.Lesemass.GelieferteZeilen, Is.EqualTo(anzahl));
        Assert.That(gelesen[welt.Mi.Id], Is.EqualTo(new Benutzeranzeige("mi", "Mira Imhof")));
    }

    [Test]
    public async Task Wenn_die_Anzeige_von_jb_gelesen_wird_dann_steht_sein_Anmeldename_nicht_darin()
    {
        await using var welt = await Rechtewelt.AnlegenAsync();
        var anzeige = new BenutzeranzeigeRepository(welt.Verbindung);

        var gelesen = await anzeige.LiesAnzeigeAsync([welt.Jb.Id], default);

        Assert.That(gelesen[welt.Jb.Id], Is.EqualTo(new Benutzeranzeige("jb", "Jonas Bauer")));
        Assert.That(gelesen[welt.Jb.Id].ToString(), Does.Not.Contain(Rechtewelt.MarkeAnmeldename));
        Assert.That(welt.Jb.Anmeldename, Is.EqualTo(Rechtewelt.MarkeAnmeldename), "Positivkontrolle: die Marke ist sein Anmeldename");
    }

    private static Task<T> InTransaktionAsync<T>(string verbindung, Func<SqlTransaktion, Task<T>> aktion) =>
        new SqlZugriff().MitVerbindungAsync(verbindung, sql => sql.InTransaktionAsync(aktion, default));

    private static async Task<int> FehlerDerZweitenSperreAsync(string verbindung, BenutzeranzeigeRepository anzeige, string kuerzel)
    {
        try
        {
            await InTransaktionAsync(verbindung, async tx =>
            {
                await tx.FuehreAusAsync("SET LOCK_TIMEOUT 300;", [], default);
                return await anzeige.SperreAktivenNachKuerzelAsync(tx, kuerzel, default);
            });
            return 0;
        }
        catch (SqlException fehler)
        {
            return fehler.Number;
        }
    }

    private static async Task<int[]> IdsAsync(string verbindung, int boardId)
    {
        await using var sql = new SqlConnection(verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = $"SELECT BenutzerId FROM dbo.BoardRecht WHERE BoardId = {boardId};";
        await using var leser = await befehl.ExecuteReaderAsync();
        var ids = new List<int>();
        while (await leser.ReadAsync())
        {
            ids.Add(leser.GetInt32(0));
        }

        return ids.ToArray();
    }
}
