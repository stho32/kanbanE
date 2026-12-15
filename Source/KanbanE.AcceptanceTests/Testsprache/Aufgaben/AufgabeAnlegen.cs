using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

internal sealed record Karteninhalt(string Nummer, string Titel, string Zustaendige);

internal sealed class AufgabeAnlegen : IAsyncDisposable
{
    public const string Board = "entwicklung";
    public const string Jb = "jb";
    public const string PasswortVonJb = "jb-passwort-4711";
    public const string Michaela = "michaela";
    public const string NichtGefunden = "{\"fehler\":\"board.nicht-gefunden\"}";

    private readonly AnmeldenUndAbmelden _anmeldung;
    private readonly string _anmeldenameVonMi;

    private AufgabeAnlegen(AnmeldenUndAbmelden anmeldung, string anmeldenameVonMi)
    {
        _anmeldung = anmeldung;
        _anmeldenameVonMi = anmeldenameVonMi;
    }

    private AufgabeApi Api => new(_anmeldung.Instanz);

    private BoardApi Boards => new(_anmeldung.Instanz);

    private string Verbindung => _anmeldung.TestdatenbankVerbindung;

    internal Testinstanz Instanz => _anmeldung.Instanz;

    internal string Testdatenbank => _anmeldung.TestdatenbankVerbindung;

    internal AnmeldenUndAbmelden Anmeldung => _anmeldung;

    public static Task<AufgabeAnlegen> GegebenMiAufEntwicklungAsync(string? logStufe = null, IReadOnlyDictionary<string, string>? umgebung = null) =>
        GegebenAufEntwicklungAsync(AnmeldenUndAbmelden.Mi, logStufe, umgebung);

    // Anmeldename und Kürzel sind getrennt (F07): michaela meldet sich an, ihr Kürzel ist mi.
    public static Task<AufgabeAnlegen> GegebenMichaelaMitKuerzelMiAufEntwicklungAsync() => GegebenAufEntwicklungAsync(Michaela, null, null);

    private static async Task<AufgabeAnlegen> GegebenAufEntwicklungAsync(string anmeldename, string? logStufe,
        IReadOnlyDictionary<string, string>? umgebung)
    {
        var anmeldung = await AnmeldenUndAbmelden.GegebenBenutzerMitPasswortAsync(anmeldename, AnmeldenUndAbmelden.Mi, logStufe, umgebung);
        var fall = new AufgabeAnlegen(anmeldung, anmeldename);
        try
        {
            await Benutzeranlage.LegeAnAsync(anmeldung.TestdatenbankVerbindung, Jb, PasswortVonJb);
            var angelegt = await fall.Boards.LegeAnAsync("Entwicklung", await fall.MiAsync());
            Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
            return fall;
        }
        catch
        {
            await fall.DisposeAsync();
            throw;
        }
    }

    // Ausgangszustand über die Wege der Anwendung: Agent anlegen, dann stilllegen (R00054).
    public async Task GegebenEinStillgelegterAgentAsync(string kuerzel, string name)
    {
        var angelegt = await new PersonenApi(Instanz, Superadmin).SendeAsync(JsonSerializer.Serialize(new { kuerzel, name, art = "agent" }), Superadmin);
        PersonenApi.PruefeAngelegt(angelegt, kuerzel, name, "agent");
        var still = await Instanz.SendeAsync(ZustandApi.Setze(kuerzel, ZustandApi.Stillgelegt, Superadmin));
        Assert.That(still.Status, Is.EqualTo(200), still.Inhalt);
    }

    public async Task GegebenDerAgentIstZurueckgeholtAsync(string kuerzel)
    {
        var zurueck = await Instanz.SendeAsync(ZustandApi.Setze(kuerzel, ZustandApi.Aktiv, Superadmin));
        Assert.That(zurueck.Status, Is.EqualTo(200), zurueck.Inhalt);
    }

    public async Task<string> MiAsync() => await AngemeldetAsync(_anmeldenameVonMi, AnmeldenUndAbmelden.PasswortVonMi);

    public async Task<string> JbAsync() => await AngemeldetAsync(Jb, PasswortVonJb);

    public string Superadmin => _anmeldung.CookieDesSuperadmins;

    public async Task GegebenAufgabenAsync(params string[] titel)
    {
        var mi = await MiAsync();
        foreach (var eintrag in titel)
        {
            var antwort = await Api.LegeAnAsync(mi, eintrag, Board, [AnmeldenUndAbmelden.Mi]);
            Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        }
    }

    public Task GegebenJbHatAufEntwicklungDieStufeAsync(byte stufe) => Aufgabenbestand.GewaehreAsync(Verbindung, Board, Jb, stufe);

    private const string Tk = "tk";
    private const string PasswortVonTk = "tk-passwort-4711";

    public async Task GegebenTkMitBearbeitungsrechtAsync()
    {
        await Benutzeranlage.LegeAnAsync(Verbindung, Tk, PasswortVonTk);
        await Aufgabenbestand.GewaehreAsync(Verbindung, Board, Tk, 2);
    }

    public async Task<string> TkAsync() => await AngemeldetAsync(Tk, PasswortVonTk);

    public Task<Anmeldeseite> GegebenTkImBrowserAufEntwicklungAsync() => ImBrowserAufEntwicklungAsync(Tk, PasswortVonTk, null);

    public async Task WennMiDenBoardtitelUeberDieApiSpeichertAsync(string titel)
    {
        var eingabe = JsonSerializer.Serialize(new { titel });
        var antwort = await Boards.SetzeTitelAsync(Board, await MiAsync(), eingabe);
        BoardApi.PruefeTitelantwort(antwort, Board, titel);
    }

    public async Task GegebenMiHatPlanungAngelegtAsync()
    {
        await GegebenMiHatBoardAngelegtAsync("Planung");
    }

    public async Task<string> GegebenMiHatBoardAngelegtAsync(string titel)
    {
        var angelegt = await Boards.LegeAnAsync(titel, await MiAsync());
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        using var json = JsonDocument.Parse(angelegt.Inhalt);
        return json.RootElement.GetProperty("slug").GetString()!;
    }

    public Task<int> BoardIdAsync(string slug) => Datenbankleser.BoardIdAsync(Verbindung, slug);

    public Task<int> SpalteAsync(string slug, string spalte) => Datenbankleser.SpalteAsync(Verbindung, slug, spalte);

    public async Task WennMiKarteAnPlatzLegtAsync(Guid karte, string titel, int? platz, bool imBrowser)
    {
        if (imBrowser)
        {
            await using var seite = await GegebenMiImBrowserAufEntwicklungAsync();
            await seite.Boardsicht.ZieheAnPlatzZweiAsync(titel, 0, 1);
            await seite.Boardsicht.ZeigtSpaltenAsync(("Zu erledigen", "0"), ("In Arbeit", "4"), ("Erledigt", "0"));
            await seite.Boardsicht.ZeigtKartenAsync(1, "Anmeldung prüfen", titel, "Bericht schreiben", "Server warten");
            // Erst die Bestätigung des Servers abwarten: Die Karte steht schon vorher an der neuen Stelle, und ein Neuladen mittendrin bricht den Zug ab.
            await seite.Boardsicht.AnsageIstAsync($"„{titel}“ liegt jetzt in „In Arbeit“ an Platz 2.");
            await seite.NeuLadenAsync();
            await seite.Boardsicht.ZeigtKartenAsync(1, "Anmeldung prüfen", titel, "Bericht schreiben", "Server warten");
            return;
        }

        var ziel = await SpalteAsync(Board, "In Arbeit");
        var antwort = await Boards.BewegeAsync(Board, await MiAsync(), karte, ziel, platz);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(json.RootElement.GetProperty("bewegt").GetBoolean(), Is.True);
        Assert.That(json.RootElement.GetProperty("von").GetProperty("name").GetString(), Is.EqualTo("Zu erledigen"));
        Assert.That(json.RootElement.GetProperty("nach").GetProperty("name").GetString(), Is.EqualTo("In Arbeit"));
        Assert.That(antwort.Inhalt, Does.Not.Contain("position").IgnoreCase);
    }

    public async Task<Guid> GegebenKarteInSpalteAsync(string titel, string spalte, string board = Board)
    {
        var id = await SpalteAsync(board, spalte);
        var antwort = await WennEinClientAnlegtAsync(await MiAsync(), titel, board, spalte: id);
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        return json.RootElement.GetProperty("id").GetGuid();
    }

    public Task<Apiantwort> WennEinClientBewegtAsync(string? cookie, string slug, Guid aufgabe, int spalte, int? platz = null) =>
        Boards.BewegeAsync(slug, cookie, aufgabe, spalte, platz);

    public Task<Apiantwort> WennInfoGelesenWirdAsync(string? cookie, string slug = Board) =>
        Boards.LiesInfoAsync(slug, cookie);

    public Task<Apiantwort> WennInfoGesetztWirdAsync(string? cookie, string inhalt, string slug = Board,
        string? inhaltstyp = "application/json", bool gestueckelt = false, string? herkunft = null, string? abrufstelle = null) =>
        Boards.SetzeInfoAsync(slug, cookie, inhalt, inhaltstyp, gestueckelt, herkunft, abrufstelle);

    public Task<string?> WennInfoMitNieGeliefertemRumpfGesetztWirdAsync(string cookie, string slug = Board, int fristInSekunden = 20) =>
        Boards.SetzeInfoMitNieGeliefertemRumpfAsync(slug, cookie, fristInSekunden);

    public Task WennInfoereignisseGelesenWerdenAsync(string cookie, Func<Func<Task<string>>, Task> pruefe, int fristInSekunden = 15) =>
        Boards.LiesStromAsync(Board, cookie, pruefe, fristInSekunden);

    public Task WennJbDasRechtVerliertAsync() => Aufgabenbestand.EntzieheAsync(Verbindung, Board, Jb);

    public Task<Apiantwort> WennDieSitzungAbgemeldetWirdAsync(string cookie) => _anmeldung.WennSichEinClientAbmeldetAsync(cookie);

    // Der Server erfährt vom Schließen erst über das Netz; die Zeile strom.beendet steht, sobald er den Platz freigegeben hat.
    public Task<bool> HatDerServerStroemeBeendetAsync(int anzahl) =>
        _anmeldung.ProtokollEnthaeltBinnenSekundenAsync(_ => BeendeteStroeme() >= anzahl, 10);

    private int BeendeteStroeme() => _anmeldung.Konsolenprotokoll().Count(zeile => zeile.Ereignis == "strom.beendet");

    public Task<Apiantwort> WennStromMitAbfrageAngefordertWirdAsync(string abfrage, string cookie) =>
        Boards.VersucheStromMitAbfrageAsync(abfrage, cookie);

    public Task<Apiantwort> WennStromVerweigertWirdAsync(string? cookie, string slug = Board, string? abrufstelle = null, string? herkunft = null) =>
        Boards.VersucheStromAsync(slug, cookie, abrufstelle, herkunft);

    public Task WennDerServerGeordnetBeendetWirdAsync() => _anmeldung.Instanz.BeendeGeordnetAsync();

    // R00120 (I0241): der Kommentarweg der Aufgabe; der Körper kommt roh, damit auch Fremdfelder und doppelte Schlüssel ankommen.
    public Task<Apiantwort> WennEinClientKommentiertAsync(string? cookie, Guid aufgabe, string rumpf) =>
        new KommentarApi(_anmeldung.Instanz).HaengeAnAsync(cookie, aufgabe.ToString(), rumpf);

    public Task<Apiantwort> WennEinClientKommentareLiestAsync(string? cookie, Guid aufgabe, string abfrage = "") =>
        new KommentarApi(_anmeldung.Instanz).LiesAsync(cookie, aufgabe.ToString(), abfrage);

    public Task WennDerStromGelesenWirdAsync(string cookie, Func<Func<Task<Stromrahmen?>>, Task> pruefe) =>
        _anmeldung.Instanz.LiesStromrahmenAsync($"/api/ereignisse?board={Board}", cookie, pruefe, 20);

    public Task<Apiantwort> WennEinClientDenZugSendetAsync(string? cookie, string rumpf, string typ = "application/json",
        bool gestueckelt = false, string? herkunft = null) =>
        Boards.SendeBewegungAsync(Board, cookie, rumpf, typ, gestueckelt, herkunft);

    public Task<Apiantwort> WennEinClientDenZugAnBoardSendetAsync(string? cookie, string slug, string rumpf, string typ = "application/json") =>
        Boards.SendeBewegungAsync(slug, cookie, rumpf, typ);

    public async Task DannWirdEinGrosserZugSchonNachSeinemAnfangAbgewiesenAsync(string cookie, string anfang)
    {
        var statuszeile = await Boards.BeginneGrossenKartenzugAsync(Board, cookie, anfang);
        Assert.That(statuszeile, Does.StartWith("HTTP/1.1 413 "));
    }

    public async Task DannStehtEinWechselMitPersonUndZeitInDerHistorieAsync(Guid aufgabe, DateTimeOffset beginn)
    {
        var zug = await Bewegungshistorie.LiesEinzigenWechselAsync(Verbindung, aufgabe);
        Assert.That(zug, Is.EqualTo(new HistorischerZug("Zu erledigen", "In Arbeit", "mi", zug.Zeitpunkt)));
        Assert.That(zug.Zeitpunkt, Is.InRange(beginn, DateTimeOffset.UtcNow));
    }

    public Task<Apiantwort> WennEinClientAnlegtAsync(string? cookie, string titel, string board = Board, string[]? zustaendige = null,
        int? spalte = null, object? felder = null) =>
        Api.LegeAnAsync(cookie, titel, board, zustaendige, spalte, felder);

    // Der Client gibt nach der Frist auf, während der Server noch auf die Datenbank wartet; die Antwort kommt nie an (Status 0).
    public Task<Apiantwort> WennEinClientAnlegtUndAufgibtAsync(string cookie, string titel, int nachMillisekunden) =>
        Api.SendeAsync(JsonSerializer.Serialize(new { titel, board = Board, zustaendige = new[] { AnmeldenUndAbmelden.Mi } }), cookie,
            abbruchNachMillisekunden: nachMillisekunden);

    public Task<int> BenutzerIdAsync(string anmeldename) => Datenbankleser.BenutzerIdAsync(Verbindung, anmeldename);

    public Task<int> PersonIdAsync(string anmeldename) => Datenbankleser.PersonIdAsync(Verbindung, anmeldename);

    public Task<Boardsperre> HalteDieBoardtabelleGesperrtAsync() => Boardsperre.HalteAsync(Verbindung);

    public IReadOnlyList<Protokollzeile> Konsolenprotokoll() => _anmeldung.Konsolenprotokoll();

    public IReadOnlyList<Protokollzeile> Dateiprotokoll() => _anmeldung.Dateiprotokoll();

    public Task<bool> ProtokollEnthaeltAsync(Func<Protokollzeile, bool> gesucht) => _anmeldung.ProtokollEnthaeltBinnenSekundenAsync(gesucht, 10);

    public Task<Apiantwort> WennEinClientDenRumpfSendetAsync(string? cookie, string inhalt, string inhaltstyp = "application/json",
        bool gestueckelt = false, string? herkunft = null) =>
        Api.SendeAsync(inhalt, cookie, inhaltstyp, gestueckelt, herkunft);

    public Task<Apiantwort> WennEinClientDieBytesSendetAsync(string? cookie, byte[] inhalt) => Api.SendeBytesAsync(inhalt, cookie);

    public Task<bool> WirdDerRumpfVorDemEndeAbgewiesenAsync(string cookie) =>
        Api.WeistOffenenRumpfAbAsync(cookie);

    public async Task<Anmeldeseite> GegebenMiImBrowserAufEntwicklungAsync(Darstellung? darstellung = null) =>
        await ImBrowserAufEntwicklungAsync(_anmeldenameVonMi, AnmeldenUndAbmelden.PasswortVonMi, darstellung);

    public Task<Anmeldeseite> GegebenMiImBrowserAufBoardAsync(string slug) =>
        ImBrowserAufEntwicklungAsync(_anmeldenameVonMi, AnmeldenUndAbmelden.PasswortVonMi, null, slug);

    public Task<Anmeldeseite> GegebenJbImBrowserAufBoardAsync(string slug) =>
        ImBrowserAufEntwicklungAsync(Jb, PasswortVonJb, null, slug);

    public Task<Anmeldeseite> GegebenJbImBrowserAufEntwicklungAsync() =>
        ImBrowserAufEntwicklungAsync(Jb, PasswortVonJb, null);

    public async Task<Anmeldeseite> GegebenKaImBrowserAufEigenemBoardAsync()
    {
        const string ka = "ka";
        const string passwort = "ka-test-passwort-4711";
        await Benutzeranlage.LegeAnAsync(Verbindung, ka, passwort);
        var cookie = await AngemeldetAsync(ka, passwort);
        var angelegt = await Boards.LegeAnAsync("Personal", cookie);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        using var board = JsonDocument.Parse(angelegt.Inhalt);
        var slug = board.RootElement.GetProperty("slug").GetString()!;
        return await ImBrowserAufEntwicklungAsync(ka, passwort, null, slug);
    }

    public async Task<string> GegebenStMitBearbeitungsrechtAsync()
    {
        const string st = "st";
        const string passwort = "st-test-passwort-4711";
        await Benutzeranlage.LegeAnAsync(Verbindung, st, passwort);
        await Aufgabenbestand.GewaehreAsync(Verbindung, Board, st, 2);
        return await AngemeldetAsync(st, passwort);
    }

    public async Task<Anmeldeseite> GegebenDerSuperadminImBrowserAufEntwicklungAsync() =>
        await ImBrowserAufEntwicklungAsync("superadmin", SuperadminFestlegen.Beispielpasswort, null);

    // Derselbe Testfall gegen beide Wege: im Browser über n, Titel und Strg+Enter, sonst über POST /api/aufgaben mit Vorbelegung.
    public async Task<Apiantwort?> WennMiAnlegtAsync(bool imBrowser, string titel)
    {
        if (imBrowser)
        {
            await using var seite = await GegebenMiImBrowserAufEntwicklungAsync();
            var dialog = seite.Aufgabendialog;
            await dialog.OeffneMitNAsync();
            await dialog.ZustaendigeSindAsync(AnmeldenUndAbmelden.Mi);
            await dialog.WennMiAnlegtAsync(titel);
            return null;
        }

        return await Api.LegeAnAsync(await MiAsync(), titel, Board, [AnmeldenUndAbmelden.Mi]);
    }

    // Beim Server wartet niemand auf eine Antwort: Der Test fragt ihn, bis die Karten so stehen oder die Frist abläuft.
    public async Task WartetBisKartenInSpalteStehenAsync(string spalte, params string[] titel)
    {
        var ende = DateTime.UtcNow.AddSeconds(5);
        var stand = (await KartenAsync(spalte)).Select(karte => karte.Titel).ToList();
        while (!stand.SequenceEqual(titel) && DateTime.UtcNow < ende)
        {
            await Task.Delay(100);
            stand = (await KartenAsync(spalte)).Select(karte => karte.Titel).ToList();
        }

        Assert.That(stand, Is.EqualTo(titel));
    }

    public async Task<IReadOnlyList<Karteninhalt>> KartenAsync(string spalte, string? cookie = null)
    {
        var leser = cookie;
        if (leser is null)
        {
            leser = await MiAsync();
        }

        var antwort = await Boards.LiesAsync(Board, leser);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        var gesuchte = json.RootElement.GetProperty("spalten").EnumerateArray().Single(eintrag => eintrag.GetProperty("name").GetString() == spalte);
        var karten = new List<Karteninhalt>();
        foreach (var karte in gesuchte.GetProperty("karten").EnumerateArray())
        {
            karten.Add(Karteninhalt(karte));
        }

        Assert.That(gesuchte.GetProperty("anzahl").GetInt32(), Is.EqualTo(karten.Count), "der Kopf zählt die gelieferten Karten");
        return karten;
    }

    public async Task<int> AnzahlImKopfAsync(string spalte)
    {
        var antwort = await Boards.LiesAsync(Board, await MiAsync());
        using var json = JsonDocument.Parse(antwort.Inhalt);
        var gesuchte = json.RootElement.GetProperty("spalten").EnumerateArray().Single(eintrag => eintrag.GetProperty("name").GetString() == spalte);
        return gesuchte.GetProperty("anzahl").GetInt32();
    }

    public async Task BeendeDieSitzungDesBrowsersAsync(Anmeldeseite seite)
    {
        var wert = await seite.SitzungscookieAsync();
        Assert.That(wert, Is.Not.Null);
        var abgemeldet = await _anmeldung.WennSichEinClientAbmeldetAsync("__Host-kanbanE-sitzung=" + wert);
        Assert.That(abgemeldet.Status, Is.EqualTo(204), abgemeldet.Inhalt);
    }

    public Task<long[]> BestandAsync() => Aufgabenbestand.BestandAsync(Verbindung);

    public Task<string> ZustaendigeInDerDatenbankAsync(Guid aufgabe) => Aufgabenbestand.ZustaendigeAsync(Verbindung, aufgabe);

    public async Task<string> KuerzelAusWerAsync(string cookie)
    {
        var antwort = await _anmeldung.WerBinIchAsync(cookie);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(json.RootElement.GetProperty("anmeldename").GetString(), Is.EqualTo(_anmeldenameVonMi));
        return json.RootElement.GetProperty("kuerzel").GetString()!;
    }

    public long AnonymerProzessspeicherInByte() =>
        Prozessspeicher.AnonymResidentInByte(_anmeldung.Instanz.ProzessId);

    public async Task<IReadOnlyList<Protokollzeile>> ZeilenDesAnlegensAsync(int erwartet)
    {
        await _anmeldung.ProtokollEnthaeltBinnenSekundenAsync(_ => ZeilenDesAnlegens().Count >= erwartet, 10);
        return ZeilenDesAnlegens();
    }

    private List<Protokollzeile> ZeilenDesAnlegens() =>
        _anmeldung.Konsolenprotokoll().Where(zeile => zeile.Ereignis.StartsWith("aufgabe.", StringComparison.Ordinal)).ToList();

    public IReadOnlyList<string> Konsolenausgabe() => _anmeldung.Konsolenausgabe();

    public static AngelegteAufgabe DannIstAngelegt(Apiantwort antwort, string anzeige, string titel, string spalte, params string[] zustaendige)
    {
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        Assert.That(antwort.Kopfzeilen, Has.None.StartsWith("location:"), "bis I0035 kein Location-Kopf");
        using var json = JsonDocument.Parse(antwort.Inhalt);
        var aufgabe = json.RootElement;
        var nummer = aufgabe.GetProperty("nummer");
        var id = Guid.Parse(aufgabe.GetProperty("id").GetString()!);
        Assert.Multiple(() =>
        {
            Assert.That(id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(nummer.GetProperty("anzeige").GetString(), Is.EqualTo(anzeige));
            Assert.That($"{nummer.GetProperty("kreis").GetString()}#{nummer.GetProperty("nummer").GetInt64()}", Is.EqualTo(anzeige));
            Assert.That(aufgabe.GetProperty("titel").GetString(), Is.EqualTo(titel));
            Assert.That(aufgabe.GetProperty("board").GetString(), Is.EqualTo(Board));
            Assert.That(aufgabe.GetProperty("spalte").GetProperty("name").GetString(), Is.EqualTo(spalte));
            Assert.That(aufgabe.GetProperty("spalte").GetProperty("id").ValueKind, Is.EqualTo(JsonValueKind.Number));
            Assert.That(aufgabe.GetProperty("zustaendige").EnumerateArray().Select(eintrag => eintrag.GetString()), Is.EqualTo(zustaendige));
            Assert.That(antwort.Inhalt, Does.Not.Contain("position").IgnoreCase);
        });
        return new AngelegteAufgabe(id);
    }

    public static void DannWurdeAbgewiesen(Apiantwort antwort, int status, string fehler)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(json.RootElement.GetProperty("fehler").GetString(), Is.EqualTo(fehler));
    }

    public ValueTask DisposeAsync() => _anmeldung.DisposeAsync();

    private async Task<string> AngemeldetAsync(string anmeldename, string passwort)
    {
        var antwort = await _anmeldung.WennSichEinClientAnmeldetAsync(anmeldename, passwort);
        var cookie = SuperadminFestlegen.SitzungscookieAus(antwort);
        Assert.That(cookie, Is.Not.Null, antwort.Inhalt);
        return cookie!;
    }

    private async Task<Anmeldeseite> ImBrowserAufEntwicklungAsync(string anmeldename, string passwort, Darstellung? darstellung, string slug = Board)
    {
        var seite = await _anmeldung.WennEinMenschDieOberflaecheOeffnetAsync("/#/board/" + Uri.EscapeDataString(slug), darstellung);
        try
        {
            await seite.MeldeAnAsync(anmeldename, passwort);
            await seite.Boardsicht.IstImZustandAsync("board");
            return seite;
        }
        catch
        {
            await seite.DisposeAsync();
            throw;
        }
    }

    private static Karteninhalt Karteninhalt(JsonElement karte)
    {
        var nummer = "";
        var hatNummer = karte.TryGetProperty("nummer", out var kartennummer) && kartennummer.ValueKind == JsonValueKind.Object;
        if (hatNummer)
        {
            nummer = "#" + kartennummer.GetProperty("nummer").GetInt64();
        }

        var zustaendige = karte.GetProperty("zustaendige").EnumerateArray().Select(eintrag => eintrag.GetString());
        return new Karteninhalt(nummer, karte.GetProperty("titel").GetString()!, string.Join(" ", zustaendige));
    }
}

internal sealed record AngelegteAufgabe(Guid Id);
