using KanbanE.BL.Anwendungsregister;
using KanbanE.BL.Anwendungsregister.Kuerzelwechsel;
using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Aufgaben.Aufgabenherkunft;
using KanbanE.BL.IntegrationTests.Aufgaben.Lesen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Anwendungsregister;

[TestFixture]
public sealed class AnwendungskuerzelfolgenTests
{
    [TestCase("kd:I0010 Export prüfen", 1)]
    [TestCase("ckd:I0001 prüfen", 0)]
    [TestCase("kd I0007 nachziehen", 0)]
    [TestCase("Siehe KD:I0012, danach kd:I0013.", 1)]
    [TestCase("Release-Notizen: kd:2.1", 1)]
    [TestCase("Ckd:x", 0)]
    [TestCase("1kd:x", 0)]
    [TestCase("1kd:x und 2kd:y", 0)]
    [TestCase("1kd:x und kd:y", 1)]
    [TestCase("_kd:x", 1)]
    [TestCase("(kd:x)", 1)]
    [TestCase("kd:", 1)]
    [TestCase("ＫＤ:x", 0)]
    [TestCase("kd：x", 0)]
    [TestCase("ékd:x", 1)]
    public async Task Z4_Z5_Wenn_Aufgabentexte_das_Kuerzel_nennen_dann_zaehlt_die_Wortgrenze_vor_dem_Kuerzel(string text, int treffer)
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        await welt.RegistriereAsync("kd", "kanbanD");
        var aufgabe = await welt.LegeAnAsync(welt.Entwicklung, text, "Zu erledigen");
        await welt.GibBeschreibungAsync(aufgabe, text, 2);
        var repository = new AnwendungskuerzelRepository(welt.Welt.Verbindung);
        var ziel = await repository.LiesZielAsync("kd", default);
        Assert.That(ziel, Is.Not.Null);

        var folgen = await repository.ZaehleFolgenAsync(ziel!, default);

        Assert.That(folgen, Is.EqualTo(new Anwendungskuerzelfolgen(0, treffer, 0)));
    }

    [TestCase(10)]
    [TestCase(1000)]
    [TestCase(10000)]
    public async Task Z7_Wenn_viele_lange_Beschreibungen_vorliegen_dann_liefert_die_Zaehlung_nur_eine_Zeile(int anzahl)
    {
        await using var welt = await Aufgabenlesewelt.AnlegenAsync();
        await welt.RegistriereAsync("kd", "kanbanD");
        var verbindung = welt.Welt.Verbindung;
        var text = new string('x', 39_996) + " kd:";
        await LegeVieleBeschreibungenAnAsync(verbindung, welt.Welt.Mi.Id, anzahl, text);
        var repository = new AnwendungskuerzelRepository(verbindung);
        var ziel = await repository.LiesZielAsync("kd", default);
        Assert.That(ziel, Is.Not.Null);
        await using var sql = new SqlVerbindung(verbindung);
        await sql.OeffnenAsync(default);
        sql.ZaehleGelieferteZeilen();

        var folgen = await sql.InTransaktionAsync(tx => AnwendungskuerzelRepository.ZaehleFolgenAsync(tx, ziel!, default), default);

        Assert.That(folgen, Is.EqualTo(new Anwendungskuerzelfolgen(0, anzahl, 0)));
        Assert.That(sql.GelieferteAbfragen(), Is.EqualTo(1));
        Assert.That(sql.GelieferteZeilen(), Is.EqualTo(1));
    }

    [Test]
    public async Task Z8_Wenn_die_Lesetransaktion_offen_bleibt_dann_koennen_Herkunft_und_Register_fortfahren()
    {
        await using var welt = await Herkunftswelt.AnlegenAsync();
        await welt.SetztAsync(welt.Mi, welt.Rechnung, "kd:I0096");
        var repository = new AnwendungskuerzelRepository(welt.Verbindung);
        var pflege = new AnwendungRepository(welt.Verbindung);
        var ziel = await repository.LiesZielAsync("kd", default);
        Assert.That(ziel, Is.Not.Null);
        await using var sql = new SqlVerbindung(welt.Verbindung);
        await sql.OeffnenAsync(default);

        var schreibaktionen = await sql.InTransaktionAsync(async tx =>
        {
            var folgen = await AnwendungskuerzelRepository.ZaehleFolgenAsync(tx, ziel!, default);
            Assert.That(folgen.AufgabenMitHerkunft, Is.EqualTo(1));
            return await SchreibeBeiOffenerLesetransaktionAsync(welt, pflege);
        }, default);

        Assert.That(schreibaktionen, Is.EqualTo((Anwendungsausgang.Erfolg, Anwendungsausgang.Erfolg)));
        Assert.That(await welt.GespeicherteHerkunftAsync(welt.Rechnung), Is.EquivalentTo(new[] { $"{welt.Kd}:I0096", $"{welt.Kd}:I0097" }));
    }

    private static async Task<(Anwendungsausgang Angelegt, Anwendungsausgang Umbenannt)> SchreibeBeiOffenerLesetransaktionAsync(
        Herkunftswelt welt, AnwendungRepository pflege)
    {
        var frist = TimeSpan.FromSeconds(2);
        var herkunft = await welt.SetztAsync(welt.Superadmin, welt.Rechnung, "kd:I0097").WaitAsync(frist);
        Herkunftswelt.Geaendert(herkunft);
        var angelegt = await pflege.AnlegenAsync(new("neu1", "Neue Anwendung", null), welt.Superadmin.Id, Herkunftswelt.Jetzt).WaitAsync(frist);
        var umbenannt = await pflege.AendernAsync(new("kd", "Neuer Name", null), welt.Superadmin.Id, Herkunftswelt.Jetzt).WaitAsync(frist);
        return (angelegt, umbenannt);
    }

    private static async Task LegeVieleBeschreibungenAnAsync(string verbindung, int benutzerId, int anzahl, string text)
    {
        await using var sql = new SqlConnection(verbindung);
        await sql.OpenAsync();
        await using var befehl = sql.CreateCommand();
        befehl.CommandText = """
            DECLARE @Neu TABLE (Id UNIQUEIDENTIFIER NOT NULL);

            INSERT INTO dbo.Aufgabe (Id, Titel, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 OUTPUT INSERTED.Id INTO @Neu
                 SELECT NEWID(), CONCAT(N'Zählprobe ', value), SYSDATETIMEOFFSET(), @BenutzerId, SYSDATETIMEOFFSET(), @BenutzerId
                   FROM GENERATE_SERIES(1, @Anzahl);

            INSERT INTO dbo.AufgabeBeschreibung (AufgabeId, Text)
                 SELECT Id, @Text
                   FROM @Neu;
            """;
        befehl.Parameters.AddWithValue("@BenutzerId", benutzerId);
        befehl.Parameters.AddWithValue("@Anzahl", anzahl);
        befehl.Parameters.AddWithValue("@Text", text);
        await befehl.ExecuteNonQueryAsync();
    }
}
