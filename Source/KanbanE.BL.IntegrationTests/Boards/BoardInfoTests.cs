using System.Text.Json;
using KanbanE.BL.Boards.Info;
using KanbanE.BL.Ereignisse;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Boards;

[TestFixture]
public sealed class BoardInfoTests
{
    [Test]
    public async Task Wenn_Version_Takt_und_Text_wechseln_dann_meldet_nur_ein_committierter_neuer_Stand()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Entwicklung");
        var lesen = new BoardInfoLesen(welt.Verbindung);
        var meldungen = new GeleseneWeckrufe(() => lesen.LiesAsync(welt.Mi, "entwicklung", default));
        var uhr = new Infouhr();
        var setzen = new BoardInfoSetzen(welt.Verbindung, uhr, meldungen);
        var h0 = await HistorieAsync(welt);
        Assert.That(h0.Boardereignisse, Is.EqualTo(1));
        Assert.That(await lesen.LiesAsync(welt.Mi, "entwicklung", default), Is.EqualTo(new Infostand("", 0, null, null)));

        var erster = await setzen.SetzeAsync(welt.Mi, "entwicklung", "Stand\r\nheute", Version(0), default);
        Assert.That(erster, Is.TypeOf<Infosetzergebnis.Gesetzt>());
        var flut = await Task.WhenAll(Enumerable.Range(1, 19).Select(
            nummer => setzen.SetzeAsync(welt.Mi, "entwicklung", "Andere Fassung " + nummer, Version(0), default)));
        Assert.That(flut, Is.All.TypeOf<Infosetzergebnis.ZuSchnell>());
        var stand = await lesen.LiesAsync(welt.Mi, "entwicklung", default);
        Assert.That(stand, Is.EqualTo(new Infostand("Stand\nheute", 1, uhr.GetUtcNow(), stand?.GeaendertVon)));
        Assert.That(stand?.GeaendertVon?.Kuerzel, Is.EqualTo("mi"));

        uhr.Vorruecken();
        var alt = await setzen.SetzeAsync(welt.Mi, "entwicklung", "Weiterer Text", Version(0), default);
        Assert.That(alt, Is.TypeOf<Infosetzergebnis.Veraltet>());
        Assert.That(await lesen.LiesAsync(welt.Mi, "entwicklung", default), Is.EqualTo(stand));

        uhr.Vorruecken();
        var wiederholt = await setzen.SetzeAsync(welt.Superadmin, "entwicklung", "Stand\nheute", Version(1), default);
        Assert.That(wiederholt, Is.EqualTo(new Infosetzergebnis.Unveraendert(stand!)));
        Assert.That(meldungen.Beobachtet.Select(eintrag => eintrag.Meldung.Art), Is.EqualTo(new[] { "info.geaendert" }));
        Assert.That(meldungen.Beobachtet.Single().Stand, Is.EqualTo(stand));
        Assert.That(await HistorieAsync(welt), Is.EqualTo(h0));
    }

    [Test]
    public async Task Wenn_zwanzig_Schreiber_die_Erstanlage_erwarten_dann_bleibt_genau_die_erste_Fassung()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        var board = await welt.MiLegtAnAsync("Entwicklung");
        var info = new BoardInfoRepository(welt.Verbindung);
        var vorbereiteteSchreibungen = Enumerable.Range(1, 20).Select(nummer =>
            info.SchreibeAsync(board.Id, welt.Mi, "Fassung " + nummer, 0, Boardwelt.Zehn, default));
        var ergebnisse = await Task.WhenAll(vorbereiteteSchreibungen);

        var geaendert = ergebnisse.Single(ergebnis => ergebnis.Meldung is not null);
        Assert.That(ergebnisse.Count(ergebnis => ergebnis.Stand is null), Is.EqualTo(19));
        Assert.That(await info.LiesAsync(board.Id, default), Is.EqualTo(geaendert.Stand));
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardInfo;"), Is.EqualTo(1));
    }

    [Test]
    public async Task Wenn_nur_Gross_Klein_Leerzeichen_oder_Zeilenende_abweichen_dann_gilt_es_als_neuer_Text()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Entwicklung");
        var meldungen = new GeleseneWeckrufe(() => Task.FromResult<Infostand?>(null));
        var uhr = new Infouhr();
        var setzen = new BoardInfoSetzen(welt.Verbindung, uhr, meldungen);
        var lesen = new BoardInfoLesen(welt.Verbindung);

        Assert.That(await setzen.SetzeAsync(welt.Mi, "entwicklung", "Stand", null, default), Is.TypeOf<Infosetzergebnis.Gesetzt>());
        foreach (var (text, version) in new[] { ("stand", 2), ("stand ", 3), ("stand\n", 4) })
        {
            uhr.Vorruecken();
            Assert.That(await setzen.SetzeAsync(welt.Mi, "entwicklung", text, null, default), Is.TypeOf<Infosetzergebnis.Gesetzt>(), text);
            Assert.That(await lesen.LiesAsync(welt.Mi, "entwicklung", default), Has.Property("Version").EqualTo(version).And.Property("Text").EqualTo(text));
        }

        uhr.Vorruecken();
        Assert.That(await setzen.SetzeAsync(welt.Mi, "entwicklung", "stand\n", null, default), Is.TypeOf<Infosetzergebnis.Unveraendert>());
        Assert.That((await lesen.LiesAsync(welt.Mi, "entwicklung", default))?.Version, Is.EqualTo(4));
        Assert.That(meldungen.Beobachtet, Has.Count.EqualTo(4), "nur echte Änderungen melden");
    }

    [Test]
    public async Task Wenn_ein_leeres_Board_mit_einer_Version_ungleich_null_gesetzt_wird_dann_ist_der_Text_veraltet_und_nichts_gespeichert()
    {
        await using var welt = await Boardwelt.MitMiJbUndSuperadminAsync();
        await welt.MiLegtAnAsync("Entwicklung");
        var setzen = new BoardInfoSetzen(welt.Verbindung, new Infouhr(), new GeleseneWeckrufe(() => Task.FromResult<Infostand?>(null)));

        var ergebnis = await setzen.SetzeAsync(welt.Mi, "entwicklung", "Text", Version(5), default);

        Assert.That(ergebnis, Is.TypeOf<Infosetzergebnis.Veraltet>());
        Assert.That(await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardInfo;"), Is.Zero);
    }

    private static JsonElement Version(int version) => JsonSerializer.SerializeToElement(version);

    private static async Task<(int Boardereignisse, int Aufgabenereignisse, int Spaltenwechsel, object? GeaendertAm)> HistorieAsync(Boardwelt welt)
    {
        return (
            await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.BoardEreignis;"),
            await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.AufgabeEreignis;"),
            await Datenbank.ZaehleAsync(welt.Verbindung, "SELECT COUNT(*) FROM dbo.Spaltenwechsel;"),
            await Datenbank.LiesWertAsync(welt.Verbindung, "SELECT GeaendertAm FROM dbo.Board;"));
    }

    private sealed class GeleseneWeckrufe(Func<Task<Infostand?>> lies) : IEreignisverteiler
    {
        public List<(GeschriebenesEreignis Meldung, Infostand? Stand)> Beobachtet { get; } = [];

        public async Task MeldenAsync(GeschriebenesEreignis ereignis) => Beobachtet.Add((ereignis, await lies()));
    }

    private sealed class Infouhr : TimeProvider
    {
        private long _sekunden;
        public override long TimestampFrequency => 1;
        public override long GetTimestamp() => _sekunden;
        public override DateTimeOffset GetUtcNow() => Boardwelt.Zehn.AddSeconds(_sekunden);
        public void Vorruecken() => _sekunden++;
    }
}
