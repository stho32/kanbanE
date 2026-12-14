using Microsoft.Data.SqlClient;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Reservierung;

// R00145 B1481 (Migration 0048): die Tabelle hält genau eine Zeile je Aufgabe, die Kennung ist case-sensitiv und ASCII-streng, keine Kaskade.
[TestFixture]
public sealed class ReservierungSchemaTests
{
    [TestCase("lauf-7")]
    [TestCase("a")]
    [TestCase("A.b_c-9")]
    public async Task Wenn_eine_gueltige_Kennung_eingefuegt_wird_dann_gelingt_es_und_sie_kommt_unveraendert_zurueck(string instanz)
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();

        await welt.LegeZeileAnAsync(welt.Login, welt.Entw, instanz, Reservierungswelt.Jetzt);

        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT Instanz FROM dbo.AufgabeReservierung;"), Is.EqualTo(instanz));
    }

    [Test]
    public async Task Wenn_die_Kennung_64_Zeichen_hat_dann_gelingt_es_und_65_Zeichen_scheitern_am_CHECK()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.LegeZeileAnAsync(welt.Login, welt.Entw, new string('a', 64), Reservierungswelt.Jetzt);
        await welt.LoescheZeilenAsync();

        var fehler = Assert.ThrowsAsync<SqlException>(() => welt.LegeZeileAnAsync(welt.Login, welt.Entw, new string('a', 65), Reservierungswelt.Jetzt));

        Assert.That(fehler!.Number, Is.AnyOf(547, 2628), "zu lang: die Spalte schneidet nie still ab");
    }

    [TestCase("")]
    [TestCase("lauf 7")]
    [TestCase("lauf/7")]
    [TestCase("lauf%2D7")]
    [TestCase("lauf,7")]
    [TestCase("lauf\t7")]
    public async Task Wenn_die_Kennung_unerlaubt_ist_dann_scheitert_das_Einfuegen_am_CHECK(string instanz)
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();

        var fehler = Assert.ThrowsAsync<SqlException>(() => welt.LegeZeileAnAsync(welt.Login, welt.Entw, instanz, Reservierungswelt.Jetzt));

        Assert.That(fehler!.Number, Is.EqualTo(547));
        Assert.That(await welt.ZeilenAsync(), Is.Zero);
    }

    [Test]
    public async Task Wenn_ein_Nicht_ASCII_Zeichen_eingefuegt_wird_dann_scheitert_es()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();

        foreach (var instanz in new[] { "läuft", "lauf-７", "Kuf", "ıauf-7" })
        {
            var fehler = Assert.CatchAsync<SqlException>(() => welt.LegeZeileAnAsync(welt.Login, welt.Entw, instanz, Reservierungswelt.Jetzt), instanz);
            Assert.That(fehler, Is.Not.Null);
        }

        Assert.That(await welt.ZeilenAsync(), Is.Zero);
    }

    [Test]
    public async Task Wenn_zwei_Zeilen_zur_selben_Aufgabe_eingefuegt_werden_dann_scheitert_die_zweite_am_Primaerschluessel_2627()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.LegeZeileAnAsync(welt.Login, welt.Entw, "lauf-7", Reservierungswelt.Jetzt);

        var fehler = Assert.ThrowsAsync<SqlException>(() => welt.LegeZeileAnAsync(welt.Login, welt.Rev, "lauf-8", Reservierungswelt.Jetzt));

        Assert.That(fehler!.Number, Is.EqualTo(2627));
    }

    [Test]
    public async Task Wenn_die_Kennungen_nur_in_der_Schreibweise_abweichen_dann_sind_sie_verschieden_BIN2()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        await welt.LegeZeileAnAsync(welt.Login, welt.Entw, "lauf-7", Reservierungswelt.Jetzt);

        var gleichGroessergeschrieben = await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeReservierung WHERE Instanz = 'LAUF-7';");
        var gleich = await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeReservierung WHERE Instanz = 'lauf-7';");

        Assert.That(gleichGroessergeschrieben, Is.Zero, "Spaltenkollation Latin1_General_100_BIN2, nicht die CI_AS der Datenbank");
        Assert.That(gleich, Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_ein_Fremdschluessel_ins_Leere_zeigt_dann_scheitert_das_Einfuegen_mit_547_und_keine_Zeile_kaskadiert_beim_Loeschen_der_Aufgabe()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();
        var fehler = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(welt.Verbindung, $"""
            INSERT INTO dbo.AufgabeReservierung (AufgabeId, BenutzerId, PersonId, Instanz, Beginn)
                 VALUES ('{Guid.NewGuid()}', {welt.St.Id}, {welt.Entw.HandelndePersonId}, 'lauf-7', SYSDATETIMEOFFSET());
            """));
        Assert.That(fehler!.Number, Is.EqualTo(547));
        await welt.LegeZeileAnAsync(welt.Login, welt.Entw, "lauf-7", Reservierungswelt.Jetzt);

        var loeschen = Assert.CatchAsync<SqlException>(() => Datenbank.FuehreAusAsync(welt.Verbindung, $"DELETE FROM dbo.Aufgabe WHERE Id = '{welt.Login}';"));

        Assert.That(loeschen, Is.Not.Null);
        Assert.That(await welt.ZeilenAsync(), Is.EqualTo(1), "keine Kaskade");
    }

    [Test]
    public async Task Wenn_die_Spalten_gelesen_werden_dann_gibt_es_kein_Kuerzel_und_keinen_Namen_nur_Primaerschluessel()
    {
        await using var welt = await Reservierungswelt.AnlegenAsync();

        var spalten = await Datenbank.LiesWertAsync(welt.Verbindung,
            "SELECT STRING_AGG(COLUMN_NAME, ',') WITHIN GROUP (ORDER BY ORDINAL_POSITION) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'AufgabeReservierung';");

        Assert.That(spalten, Is.EqualTo("AufgabeId,BenutzerId,PersonId,Instanz,Beginn"));
    }
}
