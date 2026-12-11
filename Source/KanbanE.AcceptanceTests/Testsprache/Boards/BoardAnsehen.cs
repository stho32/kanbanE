using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Boards;

internal sealed class BoardAnsehen(AnmeldenUndAbmelden anmeldung) : IAsyncDisposable
{
    public const string Jb = "jb";
    public const string PasswortVonJb = "jb-passwort-4711";
    private static string[] Standardspalten => ["Zu erledigen", "In Arbeit", "Erledigt"];

    private BoardApi Api => new(anmeldung.Instanz);

    public static async Task<BoardAnsehen> GegebenMiUndJbAsync(string? logStufe = null)
    {
        var anmeldung = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync(logStufe);
        try
        {
            await Benutzeranlage.LegeAnAsync(anmeldung.TestdatenbankVerbindung, Jb, PasswortVonJb);
            return new BoardAnsehen(anmeldung);
        }
        catch
        {
            await anmeldung.DisposeAsync();
            throw;
        }
    }

    public static async Task<BoardAnsehen> GegebenMiHatEntwicklungAngelegtAsync(string? logStufe = null)
    {
        var fall = await GegebenMiUndJbAsync(logStufe);
        try
        {
            await fall.GegebenMiHatAngelegtAsync("Entwicklung");
            return fall;
        }
        catch
        {
            await fall.DisposeAsync();
            throw;
        }
    }

    public static async Task<BoardAnsehen> GegebenMiHatZweiBauAsync()
    {
        var fall = await GegebenMiHatEntwicklungAngelegtAsync();
        try
        {
            await fall.GegebenMiHatAngelegtAsync("Personal");
            await fall.GegebenMiHatUmbenanntAsync("entwicklung", "Bau");
            await fall.GegebenMiHatUmbenanntAsync("personal", "Bau");
            return fall;
        }
        catch
        {
            await fall.DisposeAsync();
            throw;
        }
    }

    public async Task GegebenMiHatUmbenanntAsync(string slug, string titel) => await BenenneUmAsync(slug, titel, await MiAsync());

    public async Task GegebenJbHatUmbenanntAsync(string slug, string titel) => await BenenneUmAsync(slug, titel, await JbAsync());

    private async Task BenenneUmAsync(string slug, string titel, string cookie)
    {
        var antwort = await Api.SetzeTitelAsync(slug, cookie, JsonSerializer.Serialize(new { titel }));
        BoardApi.PruefeTitelantwort(antwort, slug, titel);
    }

    public static async Task<BoardAnsehen> GegebenMiHatVorDemUpgradeEntwicklungUndSpaeterPrivatAngelegtAsync()
    {
        var anmeldung = await AnmeldenUndAbmelden.GegebenMiMitEntwicklungUndPrivatVorDemUpgradeAsync(Jb, PasswortVonJb);
        return new BoardAnsehen(anmeldung);
    }

    public async Task GegebenMiHatAngelegtAsync(string titel)
    {
        var antwort = await Api.LegeAnAsync(titel, await MiAsync());
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
    }

    public async Task GegebenJbHatAngelegtAsync(string titel)
    {
        var antwort = await Api.LegeAnAsync(titel, await JbAsync());
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
    }

    public Task GegebenKartenAsync(string slug, string spalte, params (Guid Aufgabe, long Position)[] plaetze) =>
        Platzanlage.PlatziereAsync(anmeldung.TestdatenbankVerbindung, slug, spalte, plaetze);

    public async Task GegebenVieleKartenAsync(string slug, string spalte, int anzahl)
    {
        var plaetze = Enumerable.Range(1, anzahl).Select(nummer => (Guid.NewGuid(), nummer * 16L)).ToArray();
        await GegebenKartenAsync(slug, spalte, plaetze);
    }

    public async Task GegebenMiWarZuletztAufAsync(string slug, bool imBrowser)
    {
        if (imBrowser)
        {
            await using var seite = await WennMiImBrowserOeffnetAsync("/#/board/" + slug);
            await seite.Boardsicht.IstImZustandAsync("board");
            await WarteAufNutzungAsync(AnmeldenUndAbmelden.Mi, slug);
            await seite.MeldeAbAsync();
            return;
        }

        var cookie = await MiAsync();
        var antwort = await Api.MerkeAsync(slug, cookie);
        Assert.That(antwort.Status, Is.EqualTo(204), antwort.Inhalt);
        Assert.That((await anmeldung.WennSichEinClientAbmeldetAsync(cookie)).Status, Is.EqualTo(204));
    }

    public async Task<Anmeldeseite> WennMiImBrowserOeffnetAsync(string pfad, Darstellung? darstellung = null) =>
        await ImBrowserAngemeldetAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi, pfad, darstellung);

    public async Task<Anmeldeseite> WennJbImBrowserOeffnetAsync(string pfad) =>
        await ImBrowserAngemeldetAsync(Jb, PasswortVonJb, pfad, null);

    public Task<Anmeldeseite> WennSuperadminImBrowserOeffnetAsync(string pfad) =>
        ImBrowserAngemeldetAsync(KanbanE.BL.Benutzer.Superadmin.Anmeldename, SuperadminFestlegen.Beispielpasswort, pfad, null);

    public async Task<string> DannOeffnetSichNachNeuerAnmeldungAsync(bool imBrowser, string slug, string titel)
    {
        if (imBrowser)
        {
            await using var seite = await WennMiImBrowserOeffnetAsync("/#/");
            await PruefeImBrowserAsync(seite, slug, titel);
            await seite.NeuLadenAsync();
            await PruefeImBrowserAsync(seite, slug, titel);
            return seite.Adresse;
        }

        var cookie = await MiAsync();
        var auswahl = await Api.LiesAuswahlAsync(cookie);
        Assert.That(auswahl.Status, Is.EqualTo(200), auswahl.Inhalt);
        using var json = JsonDocument.Parse(auswahl.Inhalt);
        var boards = json.RootElement.GetProperty("boards").EnumerateArray().ToArray();
        Assert.That(boards.Select(board => board.GetProperty("slug").GetString()), Is.EqualTo(new[] { slug }));
        Assert.That(boards[0].GetProperty("titel").GetString(), Is.EqualTo(titel));
        DannZeigtDasBoardLeereSpalten(await Api.LiesAsync(slug, cookie), slug, titel);
        return "/#/board/" + slug;
    }

    public async Task DannOeffnetSichBeiDerErstenAnmeldungNachDemUpgradePrivatUndMiLiestBeideAsync(bool imBrowser)
    {
        var mi = await MiAsync();
        var beide = await Api.LiesAuswahlAsync(mi, "?sortierung=zuletzt");
        Assert.That(beide.Status, Is.EqualTo(200), beide.Inhalt);
        Assert.That(SlugsDerAuswahl(beide), Is.EqualTo(new[] { "privat", "entwicklung" }));
        var jb = await Api.LiesAuswahlAsync(await JbAsync(), "?sortierung=zuletzt");
        Assert.That(jb.Status, Is.EqualTo(200), jb.Inhalt);
        Assert.That(SlugsDerAuswahl(jb), Is.Empty, "jb hat kein Recht an den Boards von mi");
        if (imBrowser)
        {
            await using var seite = await WennMiImBrowserOeffnetAsync("/#/");
            await PruefeImBrowserAsync(seite, "privat", "Privat");
            await seite.NeuLadenAsync();
            await PruefeImBrowserAsync(seite, "privat", "Privat");
            return;
        }

        var start = await Api.LiesAuswahlAsync(mi);
        Assert.That(SlugsDerAuswahl(start), Is.EqualTo(new[] { "privat" }), "die Startadresse öffnet das zuletzt benutzte Board");
    }

    private static string[] SlugsDerAuswahl(Apiantwort antwort)
    {
        using var json = JsonDocument.Parse(antwort.Inhalt);
        return json.RootElement.GetProperty("boards").EnumerateArray().Select(board => board.GetProperty("slug").GetString()!).ToArray();
    }

    public static async Task PruefeImBrowserAsync(Anmeldeseite seite, string slug, string titel)
    {
        var sicht = seite.Boardsicht;
        await sicht.AdresseEndetAufAsync("/#/board/" + slug);
        await seite.Boardumschalter.ZeigtAktuellAsync(titel);
        await sicht.ZeigtTitelAsync(titel);
        await sicht.ZeigtSpaltenAsync(("Zu erledigen", "0"), ("In Arbeit", "0"), ("Erledigt", "0"));
    }

    public async Task<string> MiAsync() => await anmeldung.GegebenMiIstAngemeldetAsync();

    public async Task<string> JbAsync()
    {
        var antwort = await anmeldung.WennSichEinClientAnmeldetAsync(Jb, PasswortVonJb);
        var cookie = SuperadminFestlegen.SitzungscookieAus(antwort);
        Assert.That(cookie, Is.Not.Null, antwort.Inhalt);
        return cookie!;
    }

    public string Superadmin => anmeldung.CookieDesSuperadmins;

    public Task<Apiantwort> WennGelesenWirdAsync(string slug, string? cookie, string abfrage = "") => Api.LiesAsync(slug, cookie, abfrage);

    public async Task<Apiantwort> WennEineSeiteGelesenWirdAsync(string slug, string spalte, string? cookie, string abfrage = "")
    {
        var spalteId = await SpalteAsync(slug, spalte);
        return await Api.LiesSeiteAsync(slug, spalteId, cookie, abfrage);
    }

    public Task<Apiantwort> WennDieSpalteGelesenWirdAsync(string slug, int spalteId, string? cookie, string abfrage = "") =>
        Api.LiesSeiteAsync(slug, spalteId, cookie, abfrage);

    public Task<Apiantwort> WennDieAuswahlGelesenWirdAsync(string? cookie, string abfrage) => Api.LiesAuswahlAsync(cookie, abfrage);

    public Task<Apiantwort> WennEinBoardAlsBenutztGemerktWirdAsync(string slug, string cookie) => Api.MerkeAsync(slug, cookie);

    public Task<Apiantwort> WennNachBoardsGesuchtWirdAsync(string text, string? cookie, bool mitSortierung = false) =>
        Api.SucheAsync(text, cookie, mitSortierung);

    public static void DannFindetDieSuche(Apiantwort antwort, params string[] slugs)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        Assert.That(SlugsDerAuswahl(antwort), Is.EqualTo(slugs));
        using var json = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(json.RootElement.GetProperty("weiter").GetBoolean(), Is.False);
    }

    public async Task DannFindetDerSuperadminAlle1000BoardsAsync()
    {
        const int proSeite = 100;
        var seitenanzahl = Boardsuchbestand.AlleBoards / proSeite;
        var gefundeneTitel = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var seite = 1; seite <= seitenanzahl; seite++)
        {
            var antwort = await Api.SucheAsync("suchbestand", Superadmin, seite: seite, proSeite: proSeite);
            Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
            using var json = JsonDocument.Parse(antwort.Inhalt);
            Assert.That(json.RootElement.GetProperty("weiter").GetBoolean(), Is.EqualTo(seite < seitenanzahl));
            foreach (var treffer in json.RootElement.GetProperty("boards").EnumerateArray())
            {
                gefundeneTitel.Add(treffer.GetProperty("slug").GetString()!, treffer.GetProperty("titel").GetString()!);
            }
        }

        Assert.That(gefundeneTitel, Has.Count.EqualTo(Boardsuchbestand.AlleBoards));
        for (var nummer = 1; nummer <= Boardsuchbestand.AlleBoards; nummer++)
        {
            Assert.That(gefundeneTitel[Boardsuchbestand.Slug(nummer)], Is.EqualTo(Boardsuchbestand.Titel(nummer)));
        }
    }

    public Task<Apiantwort> WennGemerktWirdAsync(string slug, string? cookie, string? inhalt = null, bool gestueckelt = false) =>
        Api.MerkeAsync(slug, cookie, inhalt, gestueckelt);

    public Task<bool> WirdDerMerkrumpfVorDemEndeAbgewiesenAsync(string slug, string cookie) =>
        Api.WeistOffenenMerkrumpfAbAsync(slug, cookie);

    public Task<int> SpalteAsync(string slug, string spalte) => Datenbankleser.SpalteAsync(anmeldung.TestdatenbankVerbindung, slug, spalte);

    public Task<int> BenutzerIdAsync(string anmeldename) => Datenbankleser.BenutzerIdAsync(anmeldung.TestdatenbankVerbindung, anmeldename);

    public async Task Gegeben1000BoardsVonDenenMi40SiehtAsync()
    {
        var mi = await BenutzerIdAsync(AnmeldenUndAbmelden.Mi);
        var jb = await BenutzerIdAsync(Jb);
        await Boardsuchbestand.LegeAnAsync(anmeldung.TestdatenbankVerbindung, mi, jb);
    }

    public Task<Boardsperre> HalteDieBoardtabelleGesperrtAsync() => Boardsperre.HalteSchemaAsync(anmeldung.TestdatenbankVerbindung);

    public Task<int> NutzungenAsync(string anmeldename) => Datenbankleser.AnzahlNutzungenAsync(anmeldung.TestdatenbankVerbindung, anmeldename);

    public IReadOnlyList<string> Konsolenausgabe() => anmeldung.Konsolenausgabe();

    public IReadOnlyList<Protokollzeile> Konsolenprotokoll() => anmeldung.Konsolenprotokoll();

    public Task<bool> ProtokollEnthaeltAsync(Func<Protokollzeile, bool> gesucht) => anmeldung.ProtokollEnthaeltBinnenSekundenAsync(gesucht, 10);

    public IReadOnlyList<Protokollzeile> Dateiprotokoll() => anmeldung.Instanz.Dateiprotokoll();

    public async Task<bool> ProtokollDateiEnthaeltAsync(Func<IReadOnlyList<Protokollzeile>, bool> gesucht)
    {
        var ende = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < ende)
        {
            if (gesucht(Dateiprotokoll()))
            {
                return true;
            }

            await Task.Delay(50);
        }

        return false;
    }

    public async Task<IReadOnlyList<(int Status, string Grund)>> AbweisungenImProtokollAsync(int erwartet)
    {
        await anmeldung.ProtokollEnthaeltBinnenSekundenAsync(_ => Abweisungen().Count >= erwartet, 10);
        return Abweisungen();
    }

    private List<(int Status, string Grund)> Abweisungen() =>
        anmeldung.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "anfrage.abgewiesen").Select(zeile => (zeile.Zahl("status") ?? 0, zeile.Text("grund") ?? "")).ToList();

    public long AnonymerProzessspeicherInByte() =>
        Prozessspeicher.AnonymResidentInByte(anmeldung.Instanz.ProzessId);

    public static void DannZeigtDasBoardLeereSpalten(Apiantwort antwort, string slug, string titel)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        var board = json.RootElement;
        var spalten = board.GetProperty("spalten").EnumerateArray().ToArray();
        Assert.Multiple(() =>
        {
            Assert.That(board.GetProperty("slug").GetString(), Is.EqualTo(slug));
            Assert.That(board.GetProperty("titel").GetString(), Is.EqualTo(titel));
            Assert.That(spalten.Select(spalte => spalte.GetProperty("name").GetString()), Is.EqualTo(Standardspalten));
            Assert.That(spalten.Select(spalte => spalte.GetProperty("abschluss").GetBoolean()), Is.EqualTo(new[] { false, false, true }));
            Assert.That(spalten.Select(spalte => spalte.GetProperty("anzahl").GetInt32()), Is.EqualTo(new[] { 0, 0, 0 }));
            Assert.That(spalten.Select(spalte => spalte.GetProperty("karten").GetArrayLength()), Is.EqualTo(new[] { 0, 0, 0 }));
            Assert.That(spalten.Select(spalte => spalte.GetProperty("weiter").ValueKind), Is.All.EqualTo(JsonValueKind.Null));
        });
    }

    public static void DannWurdeAbgewiesen(Apiantwort antwort, int status, string? fehler = null)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        var code = json.RootElement.GetProperty("fehler").GetString();
        Assert.That(code, Is.Not.Empty);
        if (fehler is not null)
        {
            Assert.That(code, Is.EqualTo(fehler));
        }
    }

    public ValueTask DisposeAsync() => anmeldung.DisposeAsync();

    private async Task<Anmeldeseite> ImBrowserAngemeldetAsync(string anmeldename, string passwort, string pfad, Darstellung? darstellung)
    {
        var seite = await anmeldung.WennEinMenschDieOberflaecheOeffnetAsync(pfad, darstellung);
        try
        {
            await seite.MeldeAnAsync(anmeldename, passwort);
            return seite;
        }
        catch
        {
            await seite.DisposeAsync();
            throw;
        }
    }

    public async Task WarteAufNutzungenAsync(string anmeldename, int anzahl)
    {
        var ende = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < ende && await NutzungenAsync(anmeldename) < anzahl)
        {
            await Task.Delay(50);
        }

        Assert.That(await NutzungenAsync(anmeldename), Is.EqualTo(anzahl));
    }

    private async Task WarteAufNutzungAsync(string anmeldename, string slug)
    {
        var verbindung = anmeldung.TestdatenbankVerbindung;
        var ende = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < ende && await Datenbankleser.AnzahlNutzungenAsync(verbindung, anmeldename, slug) == 0)
        {
            await Task.Delay(50);
        }

        Assert.That(await Datenbankleser.AnzahlNutzungenAsync(verbindung, anmeldename, slug), Is.EqualTo(1));
    }
}
