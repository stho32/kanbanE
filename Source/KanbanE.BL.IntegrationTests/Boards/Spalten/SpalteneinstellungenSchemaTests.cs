using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Boards.Spalten;

// R00149 B1525 (Migration 0050): fünf Einstellungen in dbo.Spalte; die Datenbank ist der letzte Riegel der Wertregeln (ADR-0103 Entscheidung 1).
[TestFixture]
public sealed class SpalteneinstellungenSchemaTests
{
    private static readonly System.Collections.Immutable.ImmutableArray<string> Palette =
        ["yellow", "amber", "orange", "red", "rose", "pink", "magenta", "violet", "indigo", "blue", "sky", "cyan", "teal", "green", "lime", "grey"];

    [Test]
    public async Task Wenn_die_Migration_eingespielt_ist_dann_tragen_die_Spalten_keine_Einstellung_und_Datumstrenner_ist_aus()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();

        var zeilen = (string)(await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT STRING_AGG(CONCAT(ISNULL(CONVERT(NVARCHAR(10), WipGrenze), N'-'), N'/', ISNULL(Notiz, N'-'), N'/', ISNULL(Farbe, N'-'), N'/',
                                     ISNULL(Eigentuemer, N'-'), N'/', Datumstrenner), N'|') WITHIN GROUP (ORDER BY Position)
              FROM dbo.Spalte;
            """))!;

        Assert.That(zeilen, Is.EqualTo("-/-/-/-/0|-/-/-/-/0|-/-/-/-/0"), "Zu erledigen, In Arbeit, Erledigt: NULL, NULL, NULL, NULL, 0");
    }

    [TestCase(1)]
    [TestCase(9999)]
    public async Task Wenn_eine_Grenze_in_der_Spanne_liegt_dann_gelingt_das_Schreiben(int grenze)
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();

        await SetzeAsync(welt, $"WipGrenze = {grenze}");

        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Spalte WHERE WipGrenze = {grenze};"), Is.EqualTo(1));
    }

    [TestCase(0)]
    [TestCase(10000)]
    [TestCase(-1)]
    public async Task Wenn_eine_Grenze_ausserhalb_der_Spanne_liegt_dann_scheitert_das_Schreiben_am_CHECK(int grenze)
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();

        var fehler = Assert.ThrowsAsync<SqlException>(() => SetzeAsync(welt, $"WipGrenze = {grenze}"));

        Assert.That(fehler!.Number, Is.EqualTo(547));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Spalte WHERE WipGrenze IS NOT NULL;"), Is.Zero);
    }

    [Test]
    public async Task Wenn_die_Notiz_leer_ist_dann_scheitert_das_Schreiben_und_eine_Notiz_aus_200_Emoji_passt_hinein()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();

        var fehler = Assert.ThrowsAsync<SqlException>(() => SetzeAsync(welt, "Notiz = N''"));
        Assert.That(fehler!.Number, Is.EqualTo(547));

        var zweihundertEmoji = string.Concat(Enumerable.Repeat("\U0001F600", 200));
        await SetzeAsync(welt, $"Notiz = N'{zweihundertEmoji}'");

        var gespeichert = (string)(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT TOP (1) Notiz FROM dbo.Spalte WHERE Notiz IS NOT NULL;"))!;
        Assert.That(gespeichert, Is.EqualTo(zweihundertEmoji), "400 UTF-16-Einheiten fassen 200 Codepunkte außerhalb der BMP");
    }

    [Test]
    public async Task Wenn_jeder_Palettenname_geschrieben_wird_dann_gelingt_es_und_ein_siebzehnter_Name_scheitert()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();

        foreach (var name in Palette)
        {
            await SetzeAsync(welt, $"Farbe = '{name}'");
            Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT TOP (1) Farbe FROM dbo.Spalte WHERE Farbe IS NOT NULL;"), Is.EqualTo(name));
        }

        var fehler = Assert.ThrowsAsync<SqlException>(() => SetzeAsync(welt, "Farbe = 'brown'"));
        Assert.That(fehler!.Number, Is.EqualTo(547));
    }

    [TestCase("Green")]
    [TestCase("GREEN")]
    [TestCase("green ")]
    [TestCase("#00aa00")]
    [TestCase("")]
    public async Task Wenn_die_Farbe_nicht_genau_ein_Palettenname_ist_dann_scheitert_das_Schreiben_am_CHECK(string farbe)
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();

        var fehler = Assert.ThrowsAsync<SqlException>(() => SetzeAsync(welt, $"Farbe = '{farbe}'"));

        Assert.That(fehler!.Number, Is.EqualTo(547), "binärer Vergleich: weder Groß noch Klein noch Leerzeichen am Ende");
    }

    [Test]
    public async Task Wenn_der_Eigentuemer_human_ist_dann_gelingt_es_und_jeder_andere_Wert_scheitert()
    {
        await using var welt = await Spaltenwelt.MitBoardAsync();

        await SetzeAsync(welt, "Eigentuemer = 'human'");
        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT TOP (1) Eigentuemer FROM dbo.Spalte WHERE Eigentuemer IS NOT NULL;"), Is.EqualTo("human"));

        foreach (var wert in new[] { "Human", "HUMAN", "human ", "agent", "" })
        {
            var fehler = Assert.ThrowsAsync<SqlException>(() => SetzeAsync(welt, $"Eigentuemer = '{wert}'"), wert);
            Assert.That(fehler!.Number, Is.EqualTo(547), wert);
        }
    }

    // Die Zeile jeder Spalte des Boards darf Werte tragen; ein Schreiben ohne Bedingung auf alle Zeilen zu prüfen wäre kein Beleg: ein Zielzeile mit Id genügt.
    private static Task SetzeAsync(Spaltenwelt welt, string zuweisung) => Datenbank.FuehreAusAsync(welt.Verbindung, $"""
        UPDATE dbo.Spalte
           SET {zuweisung}
         WHERE BoardId = {welt.Board.Id}
           AND Name = N'In Arbeit';
        """);
}
