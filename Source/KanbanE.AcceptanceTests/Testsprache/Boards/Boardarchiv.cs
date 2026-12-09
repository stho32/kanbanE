using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Boards.Rechte;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Boards;

internal sealed class Boardarchiv(AufgabeAnlegen welt, BoardarchivApi archiv, Guid eigeneKarte, Guid gemeinsameKarte) : IAsyncDisposable
{
    private const string Adresse = "altsystem";
    private const string Titel = "Altsystem";
    private static readonly Dictionary<string, string> LangsamerHerzschlag = new() { ["KANBANE_HERZSCHLAG"] = "60" };
    private string? _bestaetigteArchivierung;

    public static async Task<Boardarchiv> GegebenAltsystemMitDreiKartenAsync()
    {
        var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        try
        {
            await welt.GegebenMiHatBoardAngelegtAsync(Titel);
            const string spalte = "Zu erledigen";
            var eigene = await welt.GegebenKarteInSpalteAsync("Karte 1", spalte, Adresse);
            var gemeinsame = await welt.GegebenKarteInSpalteAsync("Karte 2", spalte, Adresse);
            await welt.GegebenKarteInSpalteAsync("Karte 3", spalte, Adresse);
            var bau = await welt.GegebenMiHatBoardAngelegtAsync("Bau");
            await Zweitplatz.PlatziereAuchAsync(welt.Testdatenbank, gemeinsame, bau, spalte);

            var mira = await welt.MiAsync();
            var archiv = new BoardarchivApi(welt.Instanz, mira);
            await archiv.MerkeBenutzungAsync(Adresse);
            return new Boardarchiv(welt, archiv, eigene, gemeinsame);
        }
        catch
        {
            await welt.DisposeAsync();
            throw;
        }
    }

    public async Task WennMiraArchiviertAsync() => _bestaetigteArchivierung = await archiv.ArchiviereAsync(Adresse, Titel);

    public Task<Anmeldeseite> GegebenMiraImBrowserAufAltsystemAsync() => welt.GegebenMiImBrowserAufBoardAsync(Adresse);

    public async Task DannIstDieWiederholungUnveraendertAsync()
    {
        var wiederholt = await archiv.ArchiviereAsync(Adresse, Titel);
        Assert.That(wiederholt, Is.EqualTo(_bestaetigteArchivierung));
    }

    public Task WennMiraZurueckholtAsync() => archiv.HoleZurueckAsync(Adresse, Titel);

    public Task DannFehltAltsystemInDerBoardauswahlAsync() => archiv.PruefeBoardVerborgenAsync(Adresse, Titel);

    public Task DannIstNurDieGemeinsameAufgabeSichtbarAsync() => archiv.PruefeNurDieGemeinsameAufgabeIstSichtbarAsync(eigeneKarte, gemeinsameKarte);

    public Task DannStehtAltsystemMitDreiKartenImArchivAsync() => archiv.PruefeArchiveintragAsync(Adresse, Titel, 3);

    public Task DannIstAltsystemAktivAsync() => archiv.PruefeAktivesBoardAsync(Adresse, Titel, 3);

    public Task DannFolgtDieVierteAufgabennummerAsync() => archiv.PruefeNaechsteAufgabennummerAsync(Adresse, "altsystem#4");

    public static async Task PruefeZugangsgrenzeAsync(bool gestueckelt)
    {
        // Der größte erlaubte Takt (60 s): ein offener Strom endet in diesem Test nur, wenn der Weckruf der Archivierung ihn weckt.
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync(umgebung: LangsamerHerzschlag);
        await vergabe.GegebenHatAsync("tk", "bearbeiten");
        await vergabe.GegebenHatAsync("jb", "eingeladen");
        var mira = vergabe.Cookie("mi");
        var api = new BoardarchivApi(vergabe.Instanz, mira);
        var key = await vergabe.KeyVonAsync("mi");
        const string entwicklung = Rechtevergabe.Board;
        await api.MerkeBenutzungAsync(entwicklung);
        var sichtbareMitglieder = new[] { vergabe.Cookie("tk"), vergabe.Cookie("jb") };
        await api.PruefeSitzungErforderlichAsync(entwicklung, key);
        foreach (var mitglied in sichtbareMitglieder)
        {
            await api.PruefeAenderungAbgewiesenAsync(HttpMethod.Put, entwicklung, mitglied, gestueckelt, 403, "recht.fehlt");
            await api.PruefeAenderungAbgewiesenAsync(HttpMethod.Delete, entwicklung, mitglied, gestueckelt, 403, "recht.fehlt");
        }

        await api.PruefeAenderungAbgewiesenAsync(HttpMethod.Put, entwicklung, vergabe.Cookie("ab"), gestueckelt, 404, "board.nicht-gefunden");
        await api.PruefeAktivesBoardAsync(entwicklung, "Entwicklung", 0);
        await api.PruefeAenderungTrotzRumpfAsync(HttpMethod.Put, entwicklung, mira, gestueckelt);
        await api.PruefeBoardVerborgenAsync(entwicklung, "Entwicklung");
        await api.PruefeArchiveintragAsync(entwicklung, "Entwicklung", 0);
        foreach (var mitglied in sichtbareMitglieder.Append(vergabe.Cookie("ab")))
        {
            await api.PruefeArchivOhneEintragAsync(mitglied);
            await api.PruefeAenderungAbgewiesenAsync(HttpMethod.Delete, entwicklung, mitglied, gestueckelt, 404, "board.nicht-gefunden");
        }

        await api.PruefeBoardVerborgenAsync(entwicklung, "Entwicklung");
        await api.PruefeAenderungTrotzRumpfAsync(HttpMethod.Delete, entwicklung, vergabe.Cookie("sa"), gestueckelt);
        await api.PruefeArchivOhneEintragAsync(mira);
        await api.PruefeAenderungTrotzRumpfAsync(HttpMethod.Put, entwicklung, vergabe.Cookie("sa"), gestueckelt);
        await api.PruefeBoardVerborgenAsync(entwicklung, "Entwicklung");
        await api.PruefeAenderungTrotzRumpfAsync(HttpMethod.Delete, entwicklung, mira, gestueckelt);
        await api.PruefeAktivesBoardAsync(entwicklung, "Entwicklung", 0);
        if (!gestueckelt)
        {
            await api.PruefeSchreibwegeHabenKeinenKoerperAsync(entwicklung);
            await vergabe.LegeBoardAnAsync("mi", "Bau");
            var bautMit = await vergabe.WennGibtAsync("mi", "tk", "bearbeiten", "bau");
            Assert.That(bautMit.Status, Is.EqualTo(200), bautMit.Inhalt);
            var karten = await api.LegeKartenFuerDieSichtprobeAnAsync(entwicklung, "bau", vergabe.Verbindung);
            await api.PruefeStroemeEndenNurAufDemArchiviertenBoardAsync(entwicklung, "Entwicklung", vergabe.Cookie("tk"),
                vergabe.Cookie("sa"), key, "bau");
            var rollen = sichtbareMitglieder.Append(vergabe.Cookie("ab")).Append(mira).ToArray();
            var sichtprobe = new BoardarchivSichtprobe(vergabe.Instanz);
            await sichtprobe.PruefeVerborgenUeberAlleBoardwegeAsync(entwicklung, rollen, vergabe.Cookie("sa"), key);
            var nutzer = new[] { new BoardarchivSichtprobe.Archivnutzer("mi", mira, null, true),
                new("sa", vergabe.Cookie("sa"), null, true), new("tk", vergabe.Cookie("tk"), null, true),
                new("jb", vergabe.Cookie("jb"), null, false), new("ab", vergabe.Cookie("ab"), null, false), new("key von mi", null, key, true) };
            await sichtprobe.PruefeVerborgenUeberDieWegeAusserhalbDesBoardpfadsAsync(entwicklung, karten, nutzer);
            await sichtprobe.PruefeVerborgenUeberDieArchivierungswegeAsync(entwicklung, nutzer.Where(wer => wer.Name is "tk" or "jb" or "ab").ToArray());
        }
    }

    public static async Task PruefeArchivierungBeendetStromAsync()
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync(umgebung: LangsamerHerzschlag);
        var mira = await welt.MiAsync();
        var api = new BoardarchivApi(welt.Instanz, mira);
        await api.PruefeStromEndetBeimArchivierenAsync(AufgabeAnlegen.Board, "Entwicklung");
    }

    public static async Task PruefeSichtenDerRollenUndRueckholungAsync()
    {
        const string slug = "altsystem";
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync();
        await vergabe.LegeBoardAnAsync("mi", Titel);
        await vergabe.LegeBoardAnAsync("mi", "Bau");
        foreach (var (wem, board, stufe) in new[] { ("tk", slug, "bearbeiten"), ("tk", "bau", "bearbeiten"), ("jb", slug, "eingeladen") })
        {
            var gegeben = await vergabe.WennGibtAsync("mi", wem, stufe, board);
            Assert.That(gegeben.Status, Is.EqualTo(200), gegeben.Inhalt);
        }

        var mira = vergabe.Cookie("mi");
        var key = await vergabe.KeyVonAsync("mi");
        var api = new BoardarchivApi(vergabe.Instanz, mira);
        var karten = await api.LegeDreiKartenAnAsync(slug, "bau", vergabe.Verbindung);
        await api.MerkeBenutzungAsync(slug);
        var boardVorher = await api.LiesBoardstandAsync(slug);
        var rechteVorher = (await vergabe.WennLiestAsync("mi", slug)).Inhalt;
        var vorher = DateTimeOffset.UtcNow.AddSeconds(-5);

        await api.ArchiviereAsync(slug, Titel);

        var nachher = DateTimeOffset.UtcNow.AddSeconds(5);
        await api.PruefeArchivzeileAsync(mira, slug, Titel, 3, vorher, nachher);
        await api.PruefeArchivzeileAsync(vergabe.Cookie("sa"), slug, Titel, 3, vorher, nachher);
        foreach (var kuerzel in new[] { "tk", "jb", "ab" })
        {
            await api.PruefeArchivOhneEintragAsync(vergabe.Cookie(kuerzel));
        }

        foreach (var (cookie, archivierte) in new[] { (mira, 1), (vergabe.Cookie("sa"), 1), (vergabe.Cookie("tk"), 0), (vergabe.Cookie("jb"), 0), (vergabe.Cookie("ab"), 0) })
        {
            await api.PruefeBoardlisteOhneArchivAsync(cookie, slug, Titel, archivierte);
        }

        var sichtprobe = new BoardarchivSichtprobe(vergabe.Instanz);
        var nutzer = new[] { new BoardarchivSichtprobe.Archivnutzer("mi", mira, null, true),
            new("sa", vergabe.Cookie("sa"), null, true), new("tk", vergabe.Cookie("tk"), null, true),
            new("jb", vergabe.Cookie("jb"), null, false), new("ab", vergabe.Cookie("ab"), null, false),
            new("key von mi", null, key, true) };
        foreach (var wer in nutzer)
        {
            await sichtprobe.PruefeGemeinsameKarteNurUeberDasAktiveBoardAsync(karten[1], "bau", wer);
        }

        await api.HoleZurueckAsync(slug, Titel);

        Assert.That(await api.LiesBoardstandAsync(slug), Is.EqualTo(boardVorher), "alle drei Karten in denselben Spalten");
        Assert.That((await vergabe.WennLiestAsync("mi", slug)).Inhalt, Is.EqualTo(rechteVorher), "Rechte und Seit unverändert");
        await api.PruefeAktivesBoardAsync(slug, Titel, 3);
        await api.PruefeNaechsteAufgabennummerAsync(slug, "altsystem#4");
    }

    public static async Task PruefeArchivierenNurFuerAdministratorenAsync()
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await welt.GegebenTkMitBearbeitungsrechtAsync();
        await welt.GegebenJbHatAufEntwicklungDieStufeAsync(1);
        await using var mira = await welt.GegebenMiImBrowserAufEntwicklungAsync();
        await mira.PruefeArchivierenIstAufAllgemeinDaAsync(AufgabeAnlegen.Board);
        await using var tom = await welt.GegebenTkImBrowserAufEntwicklungAsync();
        await tom.PruefeArchivierenFehltAufAllgemeinAsync(AufgabeAnlegen.Board);
        await using var jonas = await welt.GegebenJbImBrowserAufEntwicklungAsync();
        await jonas.PruefeArchivierenFehltAufAllgemeinAsync(AufgabeAnlegen.Board);
    }

    public static async Task PruefeOffenenBoardtabAsync()
    {
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        await welt.GegebenTkMitBearbeitungsrechtAsync();
        await using var tom = await welt.GegebenTkImBrowserAufEntwicklungAsync();
        await tom.Beschreibung.WarteBisDerStromOffenIstAsync();
        var archiv = new BoardarchivApi(welt.Instanz, await welt.MiAsync());

        await archiv.ArchiviereAsync(AufgabeAnlegen.Board, "Entwicklung");

        await tom.PruefeBoardNichtGefundenAsync();
        await tom.NeuLadenAsync();
        await tom.PruefeBoardNichtGefundenAsync();
        await tom.PruefeArchivFehltImUmschalterAsync();
    }

    public static async Task PruefeArchivierungImProtokollAsync()
    {
        const string titel = "Markenwort-7Q";
        const string slug = "markenwort-7q";
        await using var vergabe = await Rechtevergabe.GegebenEntwicklungVonMiAsync("Information");
        await vergabe.LegeBoardAnAsync("mi", titel);
        var bearbeitungErteilt = await vergabe.WennGibtAsync("mi", "tk", "bearbeiten", slug);
        Assert.That(bearbeitungErteilt.Status, Is.EqualTo(200));
        var api = new BoardarchivApi(vergabe.Instanz, vergabe.Cookie("mi"));

        await api.PruefeAenderungAbgewiesenAsync(HttpMethod.Put, slug, vergabe.Cookie("tk"), false, 403, "recht.fehlt");
        await api.ArchiviereAsync(slug, titel);
        await api.HoleZurueckAsync(slug, titel);

        await vergabe.Instanz.BeendeGeordnetAsync();
        var protokoll = vergabe.Instanz.Dateiprotokoll();
        var archiviert = protokoll.Single(zeile => zeile.Ereignis == "board.archiviert");
        var zurueckgeholt = protokoll.Single(zeile => zeile.Ereignis == "board.zurueckgeholt");
        Assert.That(archiviert.Zahl("boardid"), Is.Positive);
        Assert.That(zurueckgeholt.Zahl("boardid"), Is.EqualTo(archiviert.Zahl("boardid")));
        var abweisungen = protokoll.Where(zeile => zeile.Ereignis == "board.archivieren-abgewiesen");
        Assert.That(abweisungen.Select(zeile => zeile.Text("grund")), Is.EquivalentTo(new[] { "recht.fehlt", "recht.fehlt" }));
        Assert.That(vergabe.Instanz.RoheDateizeilen(), Has.None.Contains(titel));
    }

    public static async Task PruefeTitelBleibtTextAsync()
    {
        const string titel = "<img src=x onerror=\"window.__x=1\">";
        await using var welt = await AufgabeAnlegen.GegebenMiAufEntwicklungAsync();
        var boardslug = await welt.GegebenMiHatBoardAngelegtAsync(titel);
        await using var mira = await welt.GegebenMiImBrowserAufBoardAsync(boardslug);
        await mira.OeffneAllgemeinUeberEinrichtenAsync();

        await mira.ArchiviereDasBoardAsync(titel);
        await mira.OeffneArchivUeberDenBoardumschalterAsync(titel, 1);

        await mira.PruefeArchiveintragIstNurTextAsync(titel);
    }

    public ValueTask DisposeAsync() => welt.DisposeAsync();
}
