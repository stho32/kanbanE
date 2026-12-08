using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Boards;

internal sealed class BoardUmbenennen(AufgabeAnlegen welt) : IAsyncDisposable
{
    private const string Entwicklung = AufgabeAnlegen.Board;
    private readonly BoardApi _boards = new(welt.Instanz);
    private readonly AufgabeApi _aufgaben = new(welt.Instanz);

    public static async Task<BoardUmbenennen> GegebenEntwicklungAsync()
    {
        var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        return new BoardUmbenennen(welt);
    }

    public Task GegebenZwoelfAufgabenAsync() =>
        welt.GegebenAufgabenAsync(Enumerable.Range(1, 12).Select(nummer => $"Aufgabe {nummer}").ToArray());

    public Task<string> GegebenMiHatBauAngelegtAsync() => welt.GegebenMiHatBoardAngelegtAsync("Bau");

    public async Task WennMiDenTitelSpeichertAsync(string eingabe, string titel) =>
        await SpeichereAsync(await welt.MiAsync(), eingabe, titel);

    public async Task GegebenMiHatEntwicklungBenutztAsync()
    {
        var gemerkt = await _boards.MerkeAsync(Entwicklung, await welt.MiAsync());
        Assert.That(gemerkt.Status, Is.EqualTo(204));
    }

    public Task WennDerSuperadminDenTitelSpeichertAsync(string titel) =>
        SpeichereAsync(welt.Superadmin, titel, titel);

    public async Task DannHeisstEntwicklungAsync(string titel) =>
        await _boards.PruefeTitelAsync(Entwicklung, await welt.MiAsync(), titel);

    public async Task DannHeisstBauWeiterhinBauAsync() =>
        await _boards.PruefeTitelAsync("bau", await welt.MiAsync(), "Bau");

    public async Task DannBleibenDieAufgabennummernAsync()
    {
        var mi = await welt.MiAsync();
        var antwort = await _boards.LiesAsync(Entwicklung, mi);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var board = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(board.RootElement.GetProperty("nummernkreis").GetProperty("kennung").GetString(), Is.EqualTo(Entwicklung));
        var nummern = board.RootElement.GetProperty("spalten").EnumerateArray()
            .SelectMany(spalte => spalte.GetProperty("karten").EnumerateArray())
            .Select(karte => karte.GetProperty("nummer").GetProperty("anzeige").GetString()).ToArray();
        Assert.That(nummern, Does.Contain("entwicklung#12"));
        var angelegt = await _aufgaben.LegeAnAsync(mi, "Nächste Aufgabe", Entwicklung, []);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        using var aufgabe = JsonDocument.Parse(angelegt.Inhalt);
        Assert.That(aufgabe.RootElement.GetProperty("nummer").GetProperty("anzeige").GetString(), Is.EqualTo("entwicklung#13"));
        PruefeEintrag(await _boards.LiesAuswahlAsync(mi, "?sortierung=zuletzt"), "Bau");
        PruefeEintrag(await _boards.SucheAsync("Bau", mi), "Bau");
    }

    public static async Task PruefeZugangsgrenzeAsync()
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await vergabe.GegebenHatAsync("tk", "bearbeiten");
        await vergabe.GegebenHatAsync("jb", "eingeladen");
        var api = new BoardApi(vergabe.Instanz);
        var weg = vergabe.Instanz.Konsolenprotokoll().Single(zeile => zeile.Ereignis == "api.endpunkt"
            && zeile.Text("methode") == "PUT" && zeile.Text("pfad") == BeschreibungApi.Boardtitelweg);
        Assert.That(weg.Text("zugangsgrenze"), Is.EqualTo("sitzung"));
        const string titel = """{"titel":"Bau"}""";
        var unbekannt = await api.SetzeTitelAsync("gibtsnicht", vergabe.Cookie("ab"), titel);
        BoardApi.PruefeTitelabweisung(unbekannt, 404, "board.nicht-gefunden");
        foreach (var (rumpf, typ) in new[]
        {
            (titel, "application/json"), (titel.PadRight(3072), "application/json"),
            ("""{"titel":" "}""", "application/json"), (titel, "text/plain")
        })
        {
            BoardApi.PruefeTitelabweisung(await api.SetzeTitelAsync(Entwicklung, vergabe.Cookie("tk"), rumpf, typ), 403, "recht.fehlt");
            BoardApi.PruefeTitelabweisung(await api.SetzeTitelAsync(Entwicklung, vergabe.Cookie("jb"), rumpf, typ), 403, "recht.fehlt");
            var unsichtbar = await api.SetzeTitelAsync(Entwicklung, vergabe.Cookie("ab"), rumpf, typ);
            Assert.That((unsichtbar.Status, unsichtbar.Inhalt), Is.EqualTo((unbekannt.Status, unbekannt.Inhalt)));
        }

        var mi = vergabe.Cookie("mi");
        var bearerkopf = await vergabe.KeyVonAsync("mi");
        BoardApi.PruefeTitelabweisung(await api.SetzeTitelAsync(Entwicklung, null, titel), 401, "anmeldung.erforderlich");
        BoardApi.PruefeTitelabweisung(await api.SetzeTitelAsync(Entwicklung, null, titel, autorisierung: bearerkopf),
            403, "anmeldung.sitzung-erforderlich");
        BoardApi.PruefeTitelabweisung(await api.SetzeTitelAsync(Entwicklung, mi, titel, autorisierung: bearerkopf),
            403, "anmeldung.sitzung-erforderlich");
        BoardApi.PruefeTitelabweisung(await api.SetzeTitelAsync(Entwicklung, mi, titel, herkunft: "https://fremde-probe.example"),
            403, "herkunft.unzulaessig");
        await api.PruefeTitelWirdVorDemRumpfAbgewiesenAsync(Entwicklung, vergabe.Cookie("tk"), 403);
        await api.PruefeTitelWirdVorDemRumpfAbgewiesenAsync(Entwicklung, vergabe.Cookie("ab"), 404);
        await api.PruefeTitelWirdVorDemRumpfAbgewiesenAsync(Entwicklung, mi, 413);
        await api.PruefeTitelAsync(Entwicklung, mi, "Entwicklung");
    }

    public async Task DannWerdenUngueltigeSpeicherdatenAbgewiesenAsync()
    {
        var mi = await welt.MiAsync();
        foreach (var (rumpf, fehler) in new[]
        {
            ("""{}""", "anfrage.ungueltig"), ("""{"titel":5}""", "anfrage.ungueltig"),
            ("""{"titel":" "}""", "board.titel-leer"),
            (JsonSerializer.Serialize(new { titel = new string('a', 101) }), "board.titel-zu-lang"),
            ("""{"titel":"\ud83d\ude80"}""", "board.titel-ohne-adresse"),
            ("""{"titel":"Bau\u2028neu"}""", "board.titel-ungueltig"),
            ("""{"titel":"Bau\nneu"}""", "board.titel-ungueltig")
        })
        {
            var antwort = await _boards.SetzeTitelAsync(Entwicklung, mi, rumpf);
            BoardApi.PruefeTitelabweisung(antwort, 400, fehler);
        }

        const string titel = """{"titel":"Bau"}""";
        BoardApi.PruefeTitelabweisung(await _boards.SetzeTitelAsync(Entwicklung, mi, titel, "text/plain"), 415, "anfrage.kein-json");
        foreach (var gestueckelt in new[] { false, true })
        {
            var zuGross = await _boards.SetzeTitelAsync(Entwicklung, mi, titel.PadRight(2049), gestueckelt: gestueckelt);
            BoardApi.PruefeTitelabweisung(zuGross, 413, "anfrage.zu-gross");
        }
    }

    public async Task DannPassenGueltigeTitelBisZurGroessengrenzeAsync()
    {
        var mi = await welt.MiAsync();
        var genau = await _boards.SetzeTitelAsync(Entwicklung, mi, """{"titel":"Bau"}""".PadRight(2048));
        BoardApi.PruefeTitelantwort(genau, Entwicklung, "Bau");
        var codepunkte = string.Concat(Enumerable.Repeat("\\uD83D\\uDE80", 99));
        var rumpf = $$"""{"titel":"a{{codepunkte}}"}""";
        Assert.That(rumpf.Length, Is.EqualTo(1201));
        var unicode = await _boards.SetzeTitelAsync(Entwicklung, mi, rumpf, gestueckelt: true);
        BoardApi.PruefeTitelantwort(unicode, Entwicklung, "a" + string.Concat(Enumerable.Repeat("\U0001f680", 99)));
    }

    public static async Task PruefeWeckrufUndProtokollAsync()
    {
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync("Information");
        await vergabe.GegebenHatAsync("tk", "bearbeiten");
        await vergabe.LegeBoardAnAsync("jb", "Personal");
        var api = new BoardApi(vergabe.Instanz);
        var mi = vergabe.Cookie("mi");
        var jb = vergabe.Cookie("jb");
        const string marke = "Markenwort-7Q";
        const string name = """{"titel":"Markenwort-7Q"}""";

        await api.LiesBoardstromAsync(Entwicklung, vergabe.Cookie("tk"), async liesTk =>
        {
            await api.LiesBoardstromAsync("personal", jb, async liesJb =>
            {
                BoardApi.PruefeTitelantwort(await api.SetzeTitelAsync(Entwicklung, mi, name), Entwicklung, marke);
                var ersterWeckruf = PruefeWeckruf(await liesTk(), Entwicklung);
                BoardApi.PruefeTitelantwort(await api.SetzeTitelAsync(Entwicklung, mi, name), Entwicklung, marke);
                BoardApi.PruefeTitelantwort(await api.SetzeTitelAsync("personal", jb, """{"titel":"Personal neu"}"""), "personal", "Personal neu");
                PruefeWeckruf(await liesJb(), "personal");
                BoardApi.PruefeTitelantwort(await api.SetzeTitelAsync(Entwicklung, mi, """{"titel":"Bau danach"}"""), Entwicklung, "Bau danach");
                Assert.That(PruefeWeckruf(await liesTk(), Entwicklung), Is.GreaterThan(ersterWeckruf));
            });
        });

        BoardApi.PruefeTitelabweisung(await api.SetzeTitelAsync(Entwicklung, mi, """{"titel":"Markenwort-7Q\nneu"}"""), 400, "board.titel-ungueltig");
        await vergabe.Instanz.BeendeGeordnetAsync();
        var zeilen = vergabe.Instanz.Dateiprotokoll();
        Assert.That(zeilen.Where(zeile => zeile.Ereignis == "board.umbenannt"), Has.Exactly(3).Items);
        Assert.That(zeilen.Where(zeile => zeile.Ereignis == "board.umbenennen-abgewiesen")
            .Select(zeile => zeile.Text("grund")), Does.Contain("board.titel-ungueltig"));
        Assert.That(vergabe.Instanz.RoheDateizeilen(), Has.None.Contains(marke));
    }

    private static long PruefeWeckruf(Stromrahmen? rahmen, string slug)
    {
        Assert.That(rahmen?.Art, Is.EqualTo("board.umbenannt"));
        using var daten = JsonDocument.Parse(rahmen!.Daten);
        var meldung = daten.RootElement;
        Assert.That(meldung.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(new[] { "id", "art", "board", "zeit" }));
        Assert.That(meldung.GetProperty("board").GetString(), Is.EqualTo(slug));
        return meldung.GetProperty("id").GetInt64();
    }

    private static void PruefeEintrag(Apiantwort antwort, string titel)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var eintrag = dokument.RootElement.GetProperty("boards").EnumerateArray()
            .Single(eintrag => eintrag.GetProperty("slug").GetString() == Entwicklung);
        Assert.That(eintrag.GetProperty("titel").GetString(), Is.EqualTo(titel));
    }

    private async Task SpeichereAsync(string cookie, string eingabe, string titel)
    {
        var rumpf = JsonSerializer.Serialize(new { titel = eingabe });
        var antwort = await _boards.SetzeTitelAsync(Entwicklung, cookie, rumpf);
        BoardApi.PruefeTitelantwort(antwort, Entwicklung, titel);
    }

    public ValueTask DisposeAsync() => welt.DisposeAsync();
}
