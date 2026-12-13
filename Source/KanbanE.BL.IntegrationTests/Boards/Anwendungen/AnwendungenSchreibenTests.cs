using KanbanE.BL.Boards.Anwendungen;
using KanbanE.BL.Ereignisse;

namespace KanbanE.BL.IntegrationTests.Boards.Anwendungen;

// B1284/B1285/B1286 (ADR-0083 Entscheidungen 2, 3, 5, 7; Angriffsmatrix I0078 B, C, D, E): Binden und Lösen — Ergebnis, Zustand, Ereignis, Weckruf.
[TestFixture]
public sealed class AnwendungenSchreibenTests
{
    [Test]
    public async Task Wenn_die_Administratorin_eine_Anwendung_bindet_dann_steht_die_Zeile_mit_Audit_und_ein_Ereignis_und_ein_Weckruf_nennen_nur_die_Id()
    {
        await using var welt = await Bindungswelt.WeltAsync();

        var ergebnis = await welt.BindeAsync("entwicklung", "kd");

        Assert.That(ergebnis, Is.TypeOf<Anwendungsbindungsergebnis.Gebunden>());
        var liste = ((Anwendungsbindungsergebnis.Gebunden)ergebnis).Anwendungen.ToArray();
        Assert.That(liste, Is.EqualTo(new[] { new GebundeneAnwendung("kd", "kanbanD") }));
        Assert.That(await welt.GebundenAsync(), Is.EqualTo(welt.Kd.ToString()));
        Assert.That(await Datenbank(welt, "SELECT GebundenVonBenutzerId FROM dbo.BoardAnwendung"), Is.EqualTo(welt.Mi.Id.ToString()));
        var ereignisse = await welt.EreignisseAsync("board.anwendung-gebunden");
        Assert.That(ereignisse, Has.Count.EqualTo(1));
        Assert.That(ereignisse[0].Alt, Is.Null);
        Assert.That(ereignisse[0].Neu, Is.EqualTo($$"""{"anwendungId":{{welt.Kd}}}"""), "Verweis per Primärschlüssel, nie Kürzel oder Name");
        Assert.That(welt.Verteiler.Meldungen.Select(m => (m.Ereignis.Art, m.WarSichtbar)), Is.EqualTo(new[] { ("board.anwendung-gebunden", true) }), "der Weckruf kommt erst nach dem Commit");
    }

    [Test]
    public async Task Wenn_dieselbe_Anwendung_zweimal_gebunden_wird_dann_ist_das_zweite_Mal_keine_Aenderung_und_schreibt_nichts_und_weckt_nicht()
    {
        await using var welt = await Bindungswelt.WeltAsync();
        await welt.BindeAsync("entwicklung", "kd");
        var zustand = await welt.ZustandAsync();
        var tabellen = await welt.ZeilenallerTabellenAsync();

        var ergebnis = await welt.BindeAsync("entwicklung", "kd");

        Assert.That(ergebnis, Is.TypeOf<Anwendungsbindungsergebnis.Unveraendert>());
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(zustand), "Zeit und Benutzer der ersten Bindung bleiben");
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(tabellen));
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(1), "kein zweiter Weckruf");
    }

    [Test]
    public async Task Wenn_eine_gebundene_Anwendung_geloest_wird_dann_ist_die_Zeile_weg_und_ein_Ereignis_mit_altem_Wert_und_ein_Weckruf_stehen_und_der_zweite_Aufruf_aendert_nichts()
    {
        await using var welt = await Bindungswelt.WeltAsync();
        await welt.BindeVonHandAsync(welt.Kd);
        await welt.BindeVonHandAsync(welt.Gw);

        var ergebnis = await welt.LoeseAsync("entwicklung", "kd");
        var zustand = await welt.ZustandAsync();
        var nochmal = await welt.LoeseAsync("entwicklung", "kd");

        Assert.That(ergebnis, Is.TypeOf<Anwendungsbindungsergebnis.Geloest>());
        Assert.That(((Anwendungsbindungsergebnis.Geloest)ergebnis).Anwendungen.Select(a => a.Kuerzel), Is.EqualTo(new[] { "gw" }));
        Assert.That(await welt.GebundenAsync(), Is.EqualTo(welt.Gw.ToString()));
        var ereignisse = await welt.EreignisseAsync("board.anwendung-geloest");
        Assert.That(ereignisse, Has.Count.EqualTo(1));
        Assert.That((ereignisse[0].Alt, ereignisse[0].Neu), Is.EqualTo(($$"""{"anwendungId":{{welt.Kd}}}""", (string?)null)));
        Assert.That(nochmal, Is.TypeOf<Anwendungsbindungsergebnis.Unveraendert>());
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(zustand));
        Assert.That(welt.Verteiler.Meldungen, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task Wenn_das_Kuerzel_nicht_registriert_ist_dann_ist_es_unbekannt_beim_Binden_wie_beim_Loesen_und_nichts_wird_geschrieben()
    {
        await using var welt = await Bindungswelt.WeltAsync();
        var tabellen = await welt.ZeilenallerTabellenAsync();

        var binden = await welt.BindeAsync("entwicklung", "zz");
        var loesen = await welt.LoeseAsync("entwicklung", "zz");

        Assert.That(binden, Is.EqualTo(new Anwendungsbindungsergebnis.AnwendungUnbekannt(welt.Board.Id)));
        Assert.That(loesen, Is.EqualTo(new Anwendungsbindungsergebnis.AnwendungUnbekannt(welt.Board.Id)));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(tabellen));
        Assert.That(welt.Verteiler.Meldungen, Is.Empty);
    }

    [TestCase("")]
    [TestCase("KD")]
    [TestCase("kd ")]
    [TestCase("k-d")]
    [TestCase("kanbanDX1")]
    [TestCase("kä")]
    [TestCase("kd\n")]
    public async Task Wenn_das_Kuerzel_die_Form_verletzt_dann_ist_es_ungueltig_und_nichts_wird_geschrieben(string kuerzel)
    {
        await using var welt = await Bindungswelt.WeltAsync();
        var tabellen = await welt.ZeilenallerTabellenAsync();

        var binden = await welt.Binden.AusfuehrenAsync(welt.Mi, await welt.ErlaubtAsync("entwicklung"), kuerzel, default);
        var loesen = await welt.Loesen.AusfuehrenAsync(welt.Mi, await welt.ErlaubtAsync("entwicklung"), kuerzel, default);

        Assert.That(binden, Is.EqualTo(new Anwendungsbindungsergebnis.KuerzelUngueltig("anwendung.kuerzel-ungueltig")));
        Assert.That(loesen, Is.EqualTo(binden));
        Assert.That(await welt.ZeilenallerTabellenAsync(), Is.EqualTo(tabellen));
    }

    [Test]
    public async Task Wenn_das_Kuerzel_gewechselt_wurde_dann_bindet_das_neue_und_das_alte_ist_unbekannt_und_die_Bindung_haengt_an_der_Id()
    {
        await using var welt = await Bindungswelt.WeltAsync();
        await welt.BindeAsync("entwicklung", "kd");

        await Testhilfen.Datenbank.FuehreAusAsync(welt.Verbindung, $"UPDATE dbo.Anwendung SET Kuerzel = 'kb' WHERE Id = {welt.Kd};");

        Assert.That(await welt.BindeAsync("entwicklung", "kd"), Is.TypeOf<Anwendungsbindungsergebnis.AnwendungUnbekannt>(), "ein abgelöstes Kürzel ist nicht registriert");
        Assert.That(await welt.BindeAsync("entwicklung", "kb"), Is.TypeOf<Anwendungsbindungsergebnis.Unveraendert>(), "dieselbe Anwendung, schon gebunden");
        Assert.That((await welt.Lesen.LiesAsync(welt.Board.Id)).Select(a => a.Kuerzel), Is.EqualTo(new[] { "kb" }), "das Lesen nennt das aktuelle Kürzel");
    }

    [Test]
    public async Task Wenn_ein_Eingeladener_oder_wer_nichts_sieht_bindet_dann_kommt_403_oder_404_und_nichts_wird_geschrieben()
    {
        await using var welt = await Bindungswelt.WeltAsync();
        await welt.Welt.GewaehreAsync(welt.Board, welt.Jb, 1);
        var geheim = await welt.Welt.MiLegtAnAsync("Geheim");

        var eingeladen = await welt.Zugang.PruefeAsync(welt.Jb, "entwicklung", default);
        var unsichtbar = await welt.Zugang.PruefeAsync(welt.Jb, "geheim", default);

        Assert.That(eingeladen, Is.EqualTo(new KanbanE.BL.Boards.Einstellungen.Einstellungszugriff.KeinRecht(welt.Board.Id)));
        Assert.That(unsichtbar, Is.TypeOf<KanbanE.BL.Boards.Einstellungen.Einstellungszugriff.BoardUnbekannt>());
        Assert.That(await welt.ZustandAsync(), Is.EqualTo("keine Zeilen"));
        Assert.That(geheim.Slug, Is.EqualTo("geheim"));
    }

    private static async Task<string> Datenbank(Bindungswelt welt, string sql) =>
        (await Testhilfen.Datenbank.LiesWertAsync(welt.Verbindung, sql + ";"))?.ToString() ?? "";
}
