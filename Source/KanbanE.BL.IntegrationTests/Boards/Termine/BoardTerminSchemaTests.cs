using KanbanE.BL.Farben;
using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Boards.Termine;

// B1306 (ADR-0084 Entscheidung 1, Angriffsmatrix I0079 J1, D7, D12): die Tabelle der Termine als letzter Riegel — was die Wege abweisen, weist auch das Schema ab, und was die Wege
// zulassen, lässt das Schema durch (kein UNIQUE auf den Namen in der Kollation der Datenbank, jede der 16 Farben).
[TestFixture]
public sealed class BoardTerminSchemaTests
{
    private const int Pruefsumme547 = 547;

    [Test]
    public async Task Wenn_eine_gueltige_Zeile_eingefuegt_wird_dann_nimmt_die_Tabelle_sie_an_und_Datum_ist_ein_Kalendertag()
    {
        await using var welt = await Termine.WeltAsync();

        await welt.FuegeEinAsync("Release", "2026-12-15", "red", "gestrichelt", "dick");

        Assert.That(await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT CONVERT(VARCHAR(10), Datum, 23) FROM dbo.BoardTermin WHERE Name = N'Release';"), Is.EqualTo("2026-12-15"));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT Version FROM dbo.BoardTermin WHERE Name = N'Release';"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_die_BoardId_kein_Board_ist_dann_weist_der_Fremdschluessel_ab_ohne_Kaskade()
    {
        await using var welt = await Termine.WeltAsync();

        var fehler = Assert.ThrowsAsync<SqlException>(() => welt.FuegeEinAsync("Release", "2026-12-15", "red", "gestrichelt", "dick", boardId: 99999));

        Assert.That(fehler!.Number, Is.EqualTo(Pruefsumme547));
    }

    [TestCase("Farbe", "RED")]
    [TestCase("Farbe", "Red")]
    [TestCase("Farbe", "red ")]
    [TestCase("Farbe", "#ff0000")]
    [TestCase("Farbe", "gray")]
    [TestCase("Farbe", "")]
    [TestCase("Linie", "wellig")]
    [TestCase("Linie", "Gestrichelt")]
    [TestCase("Linie", "gestrichelt ")]
    [TestCase("Staerke", "fett")]
    [TestCase("Staerke", "Dick")]
    [TestCase("Staerke", "dick ")]
    public async Task Wenn_Farbe_Linie_oder_Staerke_ausserhalb_der_Mengen_liegen_dann_weist_das_Schema_ab(string spalte, string wert)
    {
        await using var welt = await Termine.WeltAsync();
        var farbe = spalte == "Farbe" ? wert : "red";
        var linie = spalte == "Linie" ? wert : "gestrichelt";
        var staerke = spalte == "Staerke" ? wert : "dick";

        var fehler = Assert.ThrowsAsync<SqlException>(() => welt.FuegeEinAsync("Release", "2026-12-15", farbe, linie, staerke));

        Assert.That(fehler!.Number, Is.EqualTo(Pruefsumme547));
    }

    [Test]
    public async Task Wenn_eine_Farbe_der_Palette_eingefuegt_wird_dann_nimmt_das_Schema_jede_der_Farben_an()
    {
        await using var welt = await Termine.WeltAsync();

        foreach (var farbe in Farbpalette.Namen)
        {
            await welt.FuegeEinAsync($"Termin {farbe}", "2026-12-15", farbe, "gepunktet", "duenn");
        }

        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardTermin;"), Is.EqualTo(Farbpalette.Namen.Count));
    }

    [TestCase("1999-12-31")]
    [TestCase("2101-01-01")]
    public async Task Wenn_das_Datum_ausserhalb_2000_bis_2100_liegt_dann_weist_das_Schema_ab(string datum)
    {
        await using var welt = await Termine.WeltAsync();

        var fehler = Assert.ThrowsAsync<SqlException>(() => welt.FuegeEinAsync("Release", datum, "red", "gestrichelt", "dick"));

        Assert.That(fehler!.Number, Is.EqualTo(Pruefsumme547));
    }

    [TestCase("2000-01-01")]
    [TestCase("2100-12-31")]
    public async Task Wenn_das_Datum_an_der_Grenze_liegt_dann_nimmt_das_Schema_es_an(string datum)
    {
        await using var welt = await Termine.WeltAsync();

        await welt.FuegeEinAsync("Release", datum, "red", "gestrichelt", "dick");

        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardTermin;"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_Name_leer_oder_laenger_als_200_Einheiten_ist_dann_weist_das_Schema_ab_und_200_Einheiten_nimmt_es_an()
    {
        await using var welt = await Termine.WeltAsync();

        var leer = Assert.ThrowsAsync<SqlException>(() => welt.FuegeEinAsync("", "2026-12-15", "red", "gestrichelt", "dick"));
        var zuLang = Assert.ThrowsAsync<SqlException>(() => welt.FuegeEinAsync(new string('a', 201), "2026-12-15", "red", "gestrichelt", "dick"));
        await welt.FuegeEinAsync(string.Concat(Enumerable.Repeat("\U0001F600", 100)), "2026-12-15", "red", "gestrichelt", "dick");

        Assert.That((leer!.Number, zuLang!.Number), Is.EqualTo((Pruefsumme547, 2628)));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardTermin;"), Is.EqualTo(1), "100 Codepunkte mit je zwei Einheiten passen in die Spalte");
    }

    [Test]
    public async Task Wenn_die_Version_unter_1_liegt_dann_weist_das_Schema_ab()
    {
        await using var welt = await Termine.WeltAsync();

        var fehler = Assert.ThrowsAsync<SqlException>(() => welt.FuegeEinAsync("Release", "2026-12-15", "red", "gestrichelt", "dick", version: 0));

        Assert.That(fehler!.Number, Is.EqualTo(Pruefsumme547));
    }

    [Test]
    public async Task Wenn_zwei_Namen_in_der_Kollation_gleich_aber_in_C_verschieden_sind_dann_nimmt_das_Schema_beide_an()
    {
        await using var welt = await Termine.WeltAsync();

        await welt.FuegeEinAsync("Straße", "2026-12-15", "red", "gestrichelt", "dick");
        await welt.FuegeEinAsync("Strasse", "2026-12-15", "red", "gestrichelt", "dick");
        await welt.FuegeEinAsync("æ", "2026-12-15", "red", "gestrichelt", "dick");
        await welt.FuegeEinAsync("ae", "2026-12-15", "red", "gestrichelt", "dick");
        await welt.FuegeEinAsync("a", "2026-12-15", "red", "gestrichelt", "dick");
        await welt.FuegeEinAsync("a ", "2026-12-15", "red", "gestrichelt", "dick");

        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardTermin;"), Is.EqualTo(6), "kein UNIQUE-Index in der Kollation der Datenbank (2601 wäre ein 500 bei zulässigem Namen)");
    }

    [Test]
    public async Task Wenn_ein_Board_weich_geloescht_wird_dann_bleiben_seine_Termine_stehen_und_ein_neues_Board_erbt_keine()
    {
        await using var welt = await Termine.WeltAsync();
        await welt.FuegeEinAsync("Release", "2026-12-15", "red", "gestrichelt", "dick");

        await Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Board SET GeloeschtAm = SYSDATETIMEOFFSET() WHERE Id = {welt.Board.Id};");
        var neu = await welt.Welt.MiLegtAnAsync("Neu");

        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardTermin;"), Is.EqualTo(1), "die Zeile bleibt, unwirksam");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.BoardTermin WHERE BoardId = {neu.Id};"), Is.Zero);
    }
}
