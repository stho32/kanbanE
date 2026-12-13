using KanbanE.BL.IntegrationTests.Testhilfen;
using Microsoft.Data.SqlClient;

namespace KanbanE.BL.IntegrationTests.Boards.Anwendungen;

// B1282 (ADR-0083 Entscheidung 1, Angriffsmatrix I0078 E8): die Tabelle der Bindungen als zweiter Riegel — nie eine Zeile ohne Board, nie eine ohne Anwendung, nie doppelt, keine Kaskade,
// und die Bindung verweist auf die Id der Anwendung, nie auf ihr Kürzel.
[TestFixture]
public sealed class BoardAnwendungSchemaTests
{
    private const int Fremdschluesselverletzung = 547;
    private const int Schluesselverletzung = 2627;

    [Test]
    public async Task Wenn_die_Datenbank_migriert_ist_dann_traegt_die_Tabelle_genau_vier_Spalten_und_keine_nennt_ein_Kuerzel()
    {
        await using var welt = await Bindungswelt.WeltAsync();

        var spalten = await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT STRING_AGG(name, ',') WITHIN GROUP (ORDER BY column_id)
              FROM sys.columns
             WHERE object_id = OBJECT_ID('dbo.BoardAnwendung');
            """);

        Assert.That(spalten, Is.EqualTo("BoardId,AnwendungId,GebundenAm,GebundenVonBenutzerId"), "Verweis per Primärschlüssel, nie per Kürzel (Mutant: Spalte AnwendungKuerzel)");
    }

    [Test]
    public async Task Wenn_eine_gueltige_Zeile_eingefuegt_wird_dann_nimmt_die_Tabelle_sie_an_und_bestehende_Boards_sind_nicht_zurueckgefuellt()
    {
        await using var welt = await Bindungswelt.WeltAsync();
        Assert.That(await welt.GebundenAsync(), Is.EqualTo("keine"), "kein Rückfüllen: ein bestehendes Board ist an keine Anwendung gebunden, auch wenn Anwendungen registriert sind");

        await welt.BindeVonHandAsync(welt.Kd);

        Assert.That(await welt.GebundenAsync(), Is.EqualTo(welt.Kd.ToString(System.Globalization.CultureInfo.InvariantCulture)));
    }

    [Test]
    public async Task Wenn_die_BoardId_kein_Board_ist_dann_weist_der_Fremdschluessel_ab()
    {
        await using var welt = await Bindungswelt.WeltAsync();

        var fehler = Assert.ThrowsAsync<SqlException>(() => welt.BindeVonHandAsync(99999, welt.Kd));

        Assert.That(fehler!.Number, Is.EqualTo(Fremdschluesselverletzung));
    }

    [Test]
    public async Task Wenn_die_AnwendungId_keine_Anwendung_ist_dann_weist_der_Fremdschluessel_ab()
    {
        await using var welt = await Bindungswelt.WeltAsync();

        var fehler = Assert.ThrowsAsync<SqlException>(() => welt.BindeVonHandAsync(welt.Board.Id, 99999));

        Assert.That(fehler!.Number, Is.EqualTo(Fremdschluesselverletzung));
    }

    [Test]
    public async Task Wenn_die_GebundenVonBenutzerId_kein_Benutzer_ist_dann_weist_der_Fremdschluessel_ab()
    {
        await using var welt = await Bindungswelt.WeltAsync();

        var fehler = Assert.ThrowsAsync<SqlException>(() => welt.BindeVonHandAsync(welt.Board.Id, welt.Kd, 99999));

        Assert.That(fehler!.Number, Is.EqualTo(Fremdschluesselverletzung));
    }

    [Test]
    public async Task Wenn_dieselbe_Bindung_zweimal_eingefuegt_wird_dann_weist_der_Schluessel_die_zweite_ab()
    {
        await using var welt = await Bindungswelt.WeltAsync();
        await welt.BindeVonHandAsync(welt.Kd);

        var fehler = Assert.ThrowsAsync<SqlException>(() => welt.BindeVonHandAsync(welt.Kd));

        Assert.That(fehler!.Number, Is.EqualTo(Schluesselverletzung));
    }

    [Test]
    public async Task Wenn_eine_gebundene_Anwendung_geloescht_wird_dann_weist_der_Fremdschluessel_ab_ohne_Kaskade()
    {
        await using var welt = await Bindungswelt.WeltAsync();
        await welt.BindeVonHandAsync(welt.Kd);
        var vorher = await welt.ZustandAsync();

        var fehler = Assert.ThrowsAsync<SqlException>(() => Datenbank.FuehreAusAsync(welt.Verbindung, $"DELETE FROM dbo.Anwendung WHERE Id = {welt.Kd};"));

        Assert.That(fehler!.Number, Is.EqualTo(Fremdschluesselverletzung));
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher), "keine Kaskade: die Bindung bleibt");
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, $"SELECT COUNT(*) FROM dbo.Anwendung WHERE Id = {welt.Kd};"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_ein_Board_weich_geloescht_wird_dann_bleibt_die_Zeile_stehen_und_ein_neues_Board_erbt_nichts()
    {
        await using var welt = await Bindungswelt.WeltAsync();
        await welt.BindeVonHandAsync(welt.Kd);
        var vorher = await welt.ZustandAsync();

        await welt.LoescheVonHandAsync(welt.Board.Id);
        var neu = await welt.LegeBoardAnAsync("Neu");

        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher), "das weiche Löschen verliert nichts");
        Assert.That(await welt.GebundenAsync(neu.Id), Is.EqualTo("keine"));
    }

    [Test]
    public async Task Wenn_die_Bindungen_einer_Anwendung_gezaehlt_werden_dann_traegt_die_Tabelle_den_Index_AnwendungId_BoardId()
    {
        await using var welt = await Bindungswelt.WeltAsync();

        var spalten = await Datenbank.LiesWertAsync(welt.Verbindung, """
            SELECT STRING_AGG(c.name, ',') WITHIN GROUP (ORDER BY ic.key_ordinal)
              FROM sys.indexes i
              JOIN sys.index_columns ic ON ic.object_id = i.object_id
                                       AND ic.index_id = i.index_id
              JOIN sys.columns c ON c.object_id = ic.object_id
                                AND c.column_id = ic.column_id
             WHERE i.object_id = OBJECT_ID('dbo.BoardAnwendung')
               AND i.name = 'IX_BoardAnwendung_Anwendung';
            """);

        Assert.That(spalten, Is.EqualTo("AnwendungId,BoardId"));
    }
}
