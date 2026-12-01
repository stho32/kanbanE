using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;
using System.Text.Json;

namespace KanbanE.AcceptanceTests.Testfaelle.Boards;

[TestFixture]
[Category("Akzeptanz")]
public sealed class BoardInfoImBrowserTests
{
    [Test]
    public async Task Wenn_Mi_Info_bearbeitet_dann_bleibt_der_gerenderte_Stand_nach_dem_Neuladen()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await board.GegebenJbHatAufEntwicklungDieStufeAsync(1);
        await using var mi = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.Boardinfo.BlendeEinAsync();
        await mi.Boardinfo.SetzeTextAsync("### Credits\n\n| Quelle | Rest |\n| --- | --- |\n| A | 12 |\n\n[Limits](https://example.org/limits)");
        await mi.Boardinfo.ZeigtCreditsMitTabelleUndBearbeitungAsync();
        await mi.NeuLadenAsync();
        await mi.Boardinfo.ZeigtCreditsMitTabelleUndBearbeitungAsync();
        await using var jb = await board.GegebenJbImBrowserAufEntwicklungAsync();
        await jb.Boardinfo.BlendeEinAsync();
        await jb.Boardinfo.ZeigtCreditsMitTabelleUndBearbeitungAsync();
        await jb.Boardinfo.ZeigtKeinBearbeitenAsync();
    }

    [Test]
    public async Task Wenn_ein_Skript_Info_aktualisiert_dann_liest_die_offene_Sicht_nach_ohne_neu_zu_laden()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var mi = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.Boardinfo.BlendeEinAsync();
        Assert.That(await board.ProtokollEnthaeltAsync(zeile => zeile.Ereignis == "strom.geoeffnet"), Is.True);
        var client = await board.MiAsync();
        var gesetzt = await board.WennInfoGesetztWirdAsync(client, """{"text":"### Stand für die Wand"}""");
        Assert.That(gesetzt.Status, Is.EqualTo(200), gesetzt.Inhalt);
        await mi.Boardinfo.ZeigtUeberschriftAsync("Stand für die Wand");
    }

    [Test]
    public async Task Wenn_ein_Weckruf_waehrend_einer_laufenden_Lesung_eintrifft_dann_folgt_eine_zweite_Lesung()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var mi = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.Boardinfo.BlendeEinAsync();
        var client = await board.MiAsync();
        await using var lesung = await mi.Boardinfo.HalteDieNaechsteLesungAnAsync();
        Assert.That((await board.WennInfoGesetztWirdAsync(client, """{"text":"Zwischenstand"}""")).Status, Is.EqualTo(200));
        await lesung.Angehalten.WaitAsync(TimeSpan.FromSeconds(5));
        await board.WennInfoereignisseGelesenWerdenAsync(client, async lies =>
        {
            await Task.Delay(TimeSpan.FromMilliseconds(1100));
            Assert.That((await board.WennInfoGesetztWirdAsync(client, """{"text":"Neuer Stand"}""")).Status, Is.EqualTo(200));
            await lies();
            await Task.Delay(TimeSpan.FromMilliseconds(300));
        });

        lesung.GibFrei();
        await mi.Boardinfo.ZeigtTextAsync("Neuer Stand");
    }

    [Test]
    public async Task Wenn_Info_waehrend_eines_Abrisses_gesetzt_wird_dann_liest_sie_die_Sicht_nach_dem_Wiederverbinden()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var mi = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.Boardinfo.BlendeEinAsync();
        var client = await board.MiAsync();
        using var beobachtung = await mi.Boardinfo.NachEinemStromabrissAsync(async () =>
        {
            await mi.Boardinfo.ZeigtDenLeerenBereichAsync(darfBearbeiten: true);
            var gesetzt = await board.WennInfoGesetztWirdAsync(client, """{"text":"### Stand beim Abriss"}""");
            Assert.That(gesetzt.Status, Is.EqualTo(200), gesetzt.Inhalt);
            await mi.Boardinfo.ZeigtDenLeerenBereichAsync(darfBearbeiten: true);
        });

        await mi.Boardinfo.ZeigtUeberschriftAsync("Stand beim Abriss");
        Assert.That(beobachtung.Neuladungen, Is.Zero);
        Assert.That(beobachtung.Lesungen, Is.Positive);
    }

    [Test]
    public async Task Wenn_drei_Sichten_offen_sind_dann_erreicht_ein_Weckruf_nur_die_beiden_Sichten_des_Boards()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await board.GegebenJbHatAufEntwicklungDieStufeAsync(1);
        var client = await board.GegebenStMitBearbeitungsrechtAsync();
        await using var mi = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await using var jb = await board.GegebenJbImBrowserAufEntwicklungAsync();
        await using var personal = await board.GegebenKaImBrowserAufEigenemBoardAsync();
        await mi.Boardinfo.BlendeEinAsync();
        await mi.Boardinfo.ZeigtDenLeerenBereichAsync(darfBearbeiten: true);
        await jb.Boardinfo.BlendeEinAsync();
        await jb.Boardinfo.ZeigtDenLeerenBereichAsync(darfBearbeiten: false);
        await jb.Boardinfo.SchliesseAsync();
        await personal.Boardinfo.BlendeEinAsync();
        await personal.Boardinfo.ZeigtDenLeerenBereichAsync(darfBearbeiten: true);
        using var miProbe = await mi.Boardinfo.BeobachteNachlesenAsync();
        using var jbProbe = await jb.Boardinfo.BeobachteNachlesenAsync();
        using var personalProbe = await personal.Boardinfo.BeobachteNachlesenAsync();

        const string text = "Stand nur auf Entwicklung";
        var miAnzeige = mi.Boardinfo.WarteAufWeckrufanzeigeAsync(false, text);
        var jbAnzeige = jb.Boardinfo.WarteAufWeckrufanzeigeAsync(true, text);
        await board.WennInfoereignisseGelesenWerdenAsync(client, async lies =>
        {
            var gesetzt = await board.WennInfoGesetztWirdAsync(client, JsonSerializer.Serialize(new { text }));
            Assert.That(gesetzt.Status, Is.EqualTo(200), gesetzt.Inhalt);
            await Task.WhenAll(miAnzeige, jbAnzeige).WaitAsync(TimeSpan.FromSeconds(1));
            using var meldung = JsonDocument.Parse(await lies());
            Assert.That(meldung.RootElement.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(new[] { "id", "art", "board", "zeit" }));
            Assert.That(meldung.RootElement.GetProperty("art").GetString(), Is.EqualTo("info.geaendert"));
            Assert.That(meldung.RootElement.GetProperty("board").GetString(), Is.EqualTo(AufgabeAnlegen.Board));
            Assert.That(meldung.RootElement.GetProperty("id").GetInt64(), Is.Positive);
            Assert.That(meldung.RootElement.GetProperty("zeit").GetDateTimeOffset(), Is.GreaterThan(DateTimeOffset.UnixEpoch));
        });

        Assert.That(new[] { miProbe.Lesungen, jbProbe.Lesungen, personalProbe.Lesungen }, Is.EqualTo(new[] { 1, 1, 0 }));
        Assert.That(new[] { miProbe.Neuladungen, jbProbe.Neuladungen, personalProbe.Neuladungen }, Is.All.Zero);
        await personal.Boardinfo.ZeigtDenLeerenBereichAsync(darfBearbeiten: true);
        await jb.Boardinfo.BleibtAusgeblendetAsync();
        await jb.Boardinfo.BlendeEinAsync();
        await jb.Boardinfo.ZeigtTextAsync(text);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Wenn_Live_ein_neuer_Text_eintrifft_dann_bleibt_der_Entwurf_bis_zur_Konfliktentscheidung(bool eigenenTextSpeichern)
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var mi = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.Boardinfo.BlendeEinAsync();
        const string entwurf = "Ein Entwurf 😀";
        await mi.Boardinfo.BeginneEntwurfAsync(entwurf);
        var client = await board.MiAsync();
        var gesetzt = await board.WennInfoGesetztWirdAsync(client, """{"text":"Neue Fassung"}""");
        Assert.That(gesetzt.Status, Is.EqualTo(200), gesetzt.Inhalt);
        await mi.Boardinfo.ZeigtLivehinweisUndBehaeltEntwurfAsync(entwurf);
        await mi.Boardinfo.SpeichereMitKonfliktAsync();
        if (eigenenTextSpeichern)
        {
            await mi.Boardinfo.SpeichereEigeneFassungNachTaktpauseAsync(entwurf);
            var gelesen = await board.WennInfoGelesenWirdAsync(client);
            using var stand = JsonDocument.Parse(gelesen.Inhalt);
            Assert.That(stand.RootElement.GetProperty("version").GetInt32(), Is.EqualTo(2));
            Assert.That(stand.RootElement.GetProperty("text").GetString(), Is.EqualTo(entwurf));
            return;
        }

        await mi.Boardinfo.LadeNeuenTextUndPruefeKopieAsync("Neue Fassung", entwurf);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Wenn_ein_Entwurf_verworfen_wird_dann_zaehlt_der_Editor_Codepunkte_und_zeigt_wieder_den_alten_Stand(bool mitEscape)
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var client = await board.MiAsync();
        var gesetzt = await board.WennInfoGesetztWirdAsync(client, """{"text":"Gespeicherte Fassung"}""");
        Assert.That(gesetzt.Status, Is.EqualTo(200), gesetzt.Inhalt);
        await using var mi = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.Boardinfo.BlendeEinAsync();
        await mi.Boardinfo.PruefeZaehlerUndVerwirfEntwurfAsync(mitEscape);
        await mi.Boardinfo.ZeigtTextAsync("Gespeicherte Fassung");
        Assert.That((await board.WennInfoGelesenWirdAsync(client)).Inhalt, Is.EqualTo(gesetzt.Inhalt));
    }

    [Test]
    public async Task Wenn_die_Sitzung_beim_Speichern_fehlt_dann_erscheint_die_Anmeldung()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var mi = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.Boardinfo.BlendeEinAsync();
        await mi.Boardinfo.WennSitzungBeimSpeichernFehltDannErscheintAnmeldungAsync("Neuer Text");
    }

    [Test]
    public async Task Wenn_ein_Speichern_abgewiesen_wird_dann_bleiben_Entwurf_und_Meldung_nach_dem_Einblenden()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var mi = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.Boardinfo.BlendeEinAsync();
        foreach (var weg in Enum.GetValues<Infoschliessweg>())
        foreach (var ausgang in Enum.GetValues<Infospeicherausgang>().Where(ausgang => ausgang != Infospeicherausgang.Fristablauf))
        {
            await mi.Boardinfo.SpeichereUndBlendeZwischenzeitlichAusAsync("Entwurf 😀", weg, ausgang);
        }
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Wenn_die_Speicherfrist_ablaeuft_dann_bleiben_Entwurf_und_Meldung_nach_dem_Einblenden(bool ueberInfoKnopf)
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await using var mi = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.Boardinfo.BlendeEinAsync();
        await mi.Boardinfo.StelleBrowseruhrAsync();
        var weg = ueberInfoKnopf ? Infoschliessweg.KnopfInfo : Infoschliessweg.SchliessenImBereich;
        await mi.Boardinfo.SpeichereUndBlendeZwischenzeitlichAusAsync("Entwurf 😀", weg, Infospeicherausgang.Fristablauf);
    }

    [Test]
    public async Task Wenn_der_Info_Text_von_ausserhalb_kommt_dann_bleibt_er_Text_mit_einem_erlaubten_Link()
    {
        await using var board = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var client = await board.MiAsync();
        var gesetzt = await board.WennInfoGesetztWirdAsync(client, """
            {"text":"<script>window.__infoProbe = 1</script>\n![Bild](https://example.org/p.png)\n[Intern](/api/boards) [Doku](https://example.org/doku)"}
            """);
        Assert.That(gesetzt.Status, Is.EqualTo(200), gesetzt.Inhalt);
        await using var mi = await board.GegebenMiImBrowserAufEntwicklungAsync();
        await mi.Boardinfo.BlendeEinAsync();
        await mi.Boardinfo.ZeigtNurErlaubtenLinkAsync();
        await mi.Boardinfo.PruefeDieMarkdownBeleglisteAsync();
        await mi.Boardinfo.HatSicherheitskoepfeAufDerStartseiteAsync();
    }
}
