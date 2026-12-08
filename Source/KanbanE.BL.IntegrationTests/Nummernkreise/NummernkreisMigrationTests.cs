using KanbanE.BL.Datenzugriff;
using KanbanE.BL.IntegrationTests.Testhilfen;
using KanbanE.BL.Migrationen;
using KanbanE.BL.Nummernkreise;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Nummernkreise;

// B0977 (R00100 K4; ADR-0061 Entscheidung 1; Angriffsmatrix I0025 T1–T8): Form und Unveränderlichkeit eines globalen Präfixes gelten auch gegen direktes SQL,
// der Zähler läuft unverändert weiter, eigene Kreise bleiben unberührt.
[TestFixture]
public sealed class NummernkreisMigrationTests
{
    private static readonly DateTimeOffset EingespieltAm = new(2026, 12, 8, 9, 0, 0, TimeSpan.Zero);

    [TestCase("AB")]
    [TestCase("AB12CD34")]
    [TestCase("NUM")]
    public async Task Wenn_ein_globales_Praefix_die_Form_hat_dann_gelingt_das_Einfuegen(string praefix)
    {
        await using var datenbank = await EingespielteDatenbankAsync();

        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, $"INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte) VALUES ('global', '{praefix}', 0);");

        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Nummernkreis WHERE Art = 'global';"), Is.EqualTo(1));
    }

    [TestCase("num")]
    [TestCase("N")]
    [TestCase("1AB")]
    [TestCase("NUM-1")]
    [TestCase("NUM ")]
    [TestCase("NUM\n")]
    [TestCase("ABCDEFGHI")]
    [TestCase("A%")]
    [TestCase("A[")]
    [TestCase("ＮＵＭ")]
    [TestCase("KB1")]
    [TestCase("NÚM")]
    public async Task Wenn_ein_globales_Praefix_die_Form_verletzt_dann_weist_der_CHECK_es_ab(string praefix)
    {
        await using var datenbank = await EingespielteDatenbankAsync();

        var fehler = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge,
            $"INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte) VALUES ('global', N'{praefix}', 0);"));

        Assert.That(fehler!.Number, Is.EqualTo(547));
        Assert.That(fehler.Message, Does.Contain("CK_Nummernkreis_Praefix"));
        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Nummernkreis;"), Is.Zero);
    }

    [TestCase("num")]
    [TestCase("einkauf-2")]
    public async Task Wenn_der_Kreis_ein_eigener_ist_dann_gilt_der_CHECK_nicht(string kennung)
    {
        await using var datenbank = await EingespielteDatenbankAsync();

        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, $"INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte) VALUES ('eigen', '{kennung}', 0);");

        Assert.That(await Datenbank.ZaehleAsync(datenbank.Verbindungszeichenfolge, "SELECT COUNT(*) FROM dbo.Nummernkreis;"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_ein_Praefix_gross_und_klein_vergeben_wird_dann_bleibt_der_Schluessel_der_Datenbank_eindeutig_und_der_CHECK_weist_klein_ab()
    {
        await using var datenbank = await EingespielteDatenbankAsync();
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, "INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte) VALUES ('global', 'NUM', 0);");

        var doppelt = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge,
            "INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte) VALUES ('global', 'NUM', 0);"));

        Assert.That(doppelt!.Message, Does.Contain("UQ_Nummernkreis_Art_Kennung"));
    }

    [TestCase("UPDATE dbo.Nummernkreis SET Kennung = 'NEU' WHERE Art = 'global' AND Kennung = 'NUM';")]
    [TestCase("UPDATE dbo.Nummernkreis SET Art = 'eigen' WHERE Kennung = 'NUM';")]
    [TestCase("UPDATE dbo.Nummernkreis SET Kennung = 'NUM2' WHERE Kennung = 'NUM';")]
    [TestCase("UPDATE dbo.Nummernkreis SET Art = 'global' WHERE Kennung = 'abc';")]
    public async Task Wenn_Art_oder_Kennung_geaendert_werden_dann_wirft_der_Trigger_und_die_Zeile_bleibt(string anweisung)
    {
        await using var datenbank = await EingespielteDatenbankMitKreisenAsync();
        var vorher = await ZeilenAsync(datenbank.Verbindungszeichenfolge);

        Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, anweisung));

        Assert.That(await ZeilenAsync(datenbank.Verbindungszeichenfolge), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_eine_Anweisung_eine_Kennung_und_bei_der_anderen_Zeile_nur_Letzte_aendert_dann_scheitert_die_ganze_Anweisung()
    {
        await using var datenbank = await EingespielteDatenbankMitKreisenAsync();
        var vorher = await ZeilenAsync(datenbank.Verbindungszeichenfolge);

        var fehler = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, """
            UPDATE dbo.Nummernkreis
               SET Kennung = CASE WHEN Kennung = 'NUM' THEN 'NEU' ELSE Kennung END,
                   Letzte = Letzte + 1;
            """));

        Assert.That(fehler!.Message, Does.Contain("nicht änderbar"));
        Assert.That(await ZeilenAsync(datenbank.Verbindungszeichenfolge), Is.EqualTo(vorher), "keine Zeile ist geändert, auch Letzte nicht");
    }

    [Test]
    public async Task Wenn_nur_der_Zaehler_steigt_dann_gelingt_die_echte_Vergabeanweisung_mit_dem_Trigger()
    {
        await using var datenbank = await EingespielteDatenbankMitKreisenAsync();
        var kreisId = (int)(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT Id FROM dbo.Nummernkreis WHERE Kennung = 'NUM';"))!;
        var repository = new NummernkreisRepository();

        var nummern = await new SqlZugriff().MitVerbindungAsync(datenbank.Verbindungszeichenfolge, verbindung => verbindung.InTransaktionAsync(async transaktion =>
            new[] { await repository.NaechsteAsync(transaktion, kreisId, CancellationToken.None), await repository.NaechsteAsync(transaktion, kreisId, CancellationToken.None) },
            CancellationToken.None));

        Assert.That(nummern, Is.EqualTo(new long[] { 1, 2 }));
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, "UPDATE dbo.Nummernkreis SET Letzte = Letzte + 1;");
        Assert.That(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT Letzte FROM dbo.Nummernkreis WHERE Kennung = 'NUM';"), Is.EqualTo(3L));
    }

    [Test]
    public async Task Wenn_ein_Werkzeug_Vollzeilen_mit_gleichem_Wert_schreibt_dann_gelingt_es()
    {
        await using var datenbank = await EingespielteDatenbankMitKreisenAsync();

        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, "UPDATE dbo.Nummernkreis SET Art = Art, Kennung = Kennung, Letzte = Letzte + 1;");

        Assert.That(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT SUM(Letzte) FROM dbo.Nummernkreis;"), Is.EqualTo(2L));
    }

    [Test]
    public async Task Wenn_ein_globaler_Kreis_geloescht_wird_dann_wirft_der_Trigger_ein_eigener_Kreis_ohne_Verweise_laesst_sich_loeschen()
    {
        await using var datenbank = await EingespielteDatenbankMitKreisenAsync();

        var fehler = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge,
            "DELETE FROM dbo.Nummernkreis WHERE Art = 'global' AND Kennung = 'NUM';"));
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, "DELETE FROM dbo.Nummernkreis WHERE Art = 'eigen';");

        Assert.That(fehler!.Message, Does.Contain("nie gelöscht"));
        Assert.That(await Datenbank.LiesWertAsync(datenbank.Verbindungszeichenfolge, "SELECT STRING_AGG(Kennung, ',') FROM dbo.Nummernkreis;"), Is.EqualTo("NUM"));
    }

    [Test]
    public async Task Wenn_die_Migration_ein_zweites_Mal_laeuft_dann_aendert_sie_nichts_und_vorhandene_Kreise_bleiben()
    {
        await using var datenbank = await EingespielteDatenbankMitKreisenAsync();
        var vorher = await ZeilenAsync(datenbank.Verbindungszeichenfolge);

        var bericht = await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, EingespieltAm);

        Assert.That(await ZeilenAsync(datenbank.Verbindungszeichenfolge), Is.EqualTo(vorher));
        Assert.That(bericht.AnzahlEingespielt, Is.Zero);
    }

    private static async Task<Testdatenbank> EingespielteDatenbankAsync()
    {
        var datenbank = await Testdatenbank.AnlegenAsync();
        await new MigrationenEinspielen().EinspielenAsync(datenbank.Verbindungszeichenfolge, EingespieltAm);
        return datenbank;
    }

    private static async Task<Testdatenbank> EingespielteDatenbankMitKreisenAsync()
    {
        var datenbank = await EingespielteDatenbankAsync();
        await Datenbank.FuehreAusAsync(datenbank.Verbindungszeichenfolge, """
            INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte)
                 VALUES ('global', 'NUM', 0),
                        ('eigen', 'abc', 0);
            """);
        return datenbank;
    }

    private static async Task<string?> ZeilenAsync(string verbindung) => (string?)await Datenbank.LiesWertAsync(verbindung, """
        SELECT STRING_AGG(CONCAT(Id, '|', Art, '|', Kennung, '|', Letzte), ';') WITHIN GROUP (ORDER BY Id)
          FROM dbo.Nummernkreis;
        """);
}
