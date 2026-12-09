using System.Diagnostics;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using KanbanE.BL.Datenzugriff;

namespace KanbanE.AcceptanceTests.Testsprache.Boards;

internal sealed class BoardDuplizieren(AnmeldenUndAbmelden anmeldung, string cookie, Apiantwort vorlage) : IAsyncDisposable
{
    private const string Vorlage = "vorlage-projekt";
    private const string Projekt = "projekt-alpha";
    private const string Kopierwunsch = """{"titel":"Projekt Alpha"}""";
    private readonly BoardApi _api = new(anmeldung.Instanz);
    private Apiantwort? _antwort;

    public static async Task<BoardDuplizieren> GegebenMirasVorlageAsync(bool mitInhalt = false)
    {
        var anmeldung = await AnmeldenUndAbmelden.GegebenMiMitPasswortAsync();
        try
        {
            var cookie = await anmeldung.GegebenMiIstAngemeldetAsync();
            var api = new BoardApi(anmeldung.Instanz);
            var angelegt = await api.LegeAnAsync("Vorlage Projekt", cookie);
            BoardAnlegen.DannIstDasBoardAngelegt(angelegt, "Vorlage Projekt", Vorlage);
            if (mitInhalt)
            {
                await FuellVorlageAsync(anmeldung, cookie);
            }

            var vorlage = await api.LiesAsync(Vorlage, cookie);
            Assert.That(vorlage.Status, Is.EqualTo(200), vorlage.Inhalt);
            return new BoardDuplizieren(anmeldung, cookie, vorlage);
        }
        catch
        {
            await anmeldung.DisposeAsync();
            throw;
        }
    }

    public async Task<Anmeldeseite> GegebenMiraOeffnetDieVorlageImBrowserAsync(Darstellung? darstellung = null)
    {
        var seite = await anmeldung.WennEinMenschDieOberflaecheOeffnetAsync("/#/board/" + Vorlage, darstellung);
        try
        {
            await seite.MeldeAnAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi);
            await seite.Boardsicht.IstMitFertigerKopfzeileGeladenAsync();
            return seite;
        }
        catch
        {
            await seite.DisposeAsync();
            throw;
        }
    }

    public async Task GegebenVorlagentitelAsync(string titel)
    {
        var rumpf = JsonSerializer.Serialize(new { titel });
        var umbenannt = await _api.SetzeTitelAsync(Vorlage, cookie, rumpf);
        Assert.That(umbenannt.Status, Is.EqualTo(200), umbenannt.Inhalt);
    }

    public async Task<IReadOnlyList<string>> BeschriebeneFehlercodesAsync()
    {
        var dokument = await new BeschreibungApi(anmeldung.Instanz).DokumentAsync();
        var kopierweg = dokument.GetProperty("paths").GetProperty(BeschreibungApi.Boardkopierweg);
        var antworten = kopierweg.GetProperty("post").GetProperty("responses");
        var codes = new List<string>();
        foreach (var antwort in antworten.EnumerateObject().Where(antwort => antwort.Name.StartsWith('4')))
        {
            codes.AddRange(antwort.Value.GetProperty("description").GetString()!.Split(" | "));
        }

        return codes;
    }

    public async Task WennMiraDieVorlageDupliziertAsync() =>
        _antwort = await _api.SendeKopieAsync(Vorlage, Kopierwunsch, cookie);

    public async Task WennMiraMitZuGrossemKoerperDupliziertAsync(bool gestueckelt)
    {
        var rumpf = Kopierwunsch.PadRight(2049);
        _antwort = await _api.SendeKopieAsync(Vorlage, rumpf, cookie, gestueckelt);
    }

    public async Task DannGibtEsEinNeuesProjektUndDieVorlageIstUnveraendertAsync()
    {
        var antwort = FordereAntwort();
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        Assert.That(antwort.Kopfzeilen, Does.Contain("location: /api/boards/projekt-alpha"));
        Assert.That(antwort.Kopfzeilen, Has.Some.StartWith("content-type: application/json"));
        Assert.That(RechteApi.Felder(antwort)["vorlage"], Is.EqualTo(Vorlage));
        using var angelegt = JsonDocument.Parse(antwort.Inhalt);
        var board = angelegt.RootElement;
        var spalten = board.GetProperty("spalten").EnumerateArray().Select(spalte => spalte.GetProperty("name").GetString());
        Assert.That(spalten, Is.EqualTo(new[] { "Eingang", "Arbeit", "Fertig" }));
        Assert.That(board.GetProperty("titel").GetString(), Is.EqualTo("Projekt Alpha"));
        Assert.That(board.GetProperty("nummernkreis").GetProperty("naechste").GetInt64(), Is.EqualTo(1));
        var kopie = await _api.LiesAsync(Projekt, cookie);
        Assert.That(kopie.Status, Is.EqualTo(200), kopie.Inhalt);
        var info = await _api.LiesInfoAsync(Projekt, cookie);
        Assert.That(info.Status, Is.EqualTo(200), info.Inhalt);
        Assert.That(RechteApi.Felder(info)["text"], Is.EqualTo("Regeln"));
        var transkriptwert = await _api.LiesTranskriptwertAsync(Projekt, cookie);
        Assert.That(transkriptwert.Status, Is.EqualTo(200), transkriptwert.Inhalt);
        using var wert = JsonDocument.Parse(transkriptwert.Inhalt);
        Assert.That(wert.RootElement.GetProperty("erfassen").GetBoolean(), Is.False);
        Assert.That(wert.RootElement.GetProperty("quelle").GetString(), Is.EqualTo("board"));
        var rechte = await anmeldung.Instanz.SendeAsync(RechteApi.Liste(Projekt, cookie));
        Assert.That(rechte.Status, Is.EqualTo(200), rechte.Inhalt);
        Assert.That(RechteApi.Rechte(rechte).Single()["kuerzel"], Is.EqualTo("mi"));
        var nachher = await _api.LiesAsync(Vorlage, cookie);
        Assert.That(nachher.Inhalt, Is.EqualTo(vorlage.Inhalt));
        var ersteAufgabe = await new AufgabeApi(anmeldung.Instanz).LegeAnAsync(cookie, "Erste Aufgabe", Projekt);
        Assert.That(ersteAufgabe.Status, Is.EqualTo(201), ersteAufgabe.Inhalt);
        using var aufgabe = JsonDocument.Parse(ersteAufgabe.Inhalt);
        var nummer = aufgabe.RootElement.GetProperty("nummer");
        Assert.That(nummer.GetProperty("kreis").GetString(), Is.EqualTo(Projekt));
        Assert.That(nummer.GetProperty("nummer").GetInt64(), Is.EqualTo(1));
    }

    private static async Task FuellVorlageAsync(AnmeldenUndAbmelden anmeldung, string cookie)
    {
        var verbindung = anmeldung.TestdatenbankVerbindung;
        var board = await Datenbankleser.BoardIdAsync(verbindung, Vorlage);
        var benutzer = await Datenbankleser.BenutzerIdAsync(verbindung, "mi");
        const string sql = """
            UPDATE dbo.Spalte
               SET Name = CASE Position
                              WHEN 1
                              THEN N'Eingang'
                              WHEN 2
                              THEN N'Arbeit'
                              ELSE N'Fertig'
                          END
             WHERE BoardId = @BoardId;

            INSERT INTO dbo.BoardTranskriptwert (BoardId, Erfassen, GesetztAm, GesetztVonBenutzerId)
                 VALUES (@BoardId, 0, SYSDATETIMEOFFSET(), @BenutzerId);
            """;
        await new SqlZugriff().MitVerbindungAsync(verbindung, db => db.FuehreAusAsync(sql, [
            new("@BoardId", board), new("@BenutzerId", benutzer)], default));
        var api = new BoardApi(anmeldung.Instanz);
        var info = await api.SetzeInfoAsync(Vorlage, cookie, """{"text":"Regeln"}""", "application/json", false, null, null);
        Assert.That(info.Status, Is.EqualTo(200), info.Inhalt);
        var aufgaben = new AufgabeApi(anmeldung.Instanz);
        for (var index = 1; index <= 5; index++)
        {
            var aufgabe = await aufgaben.LegeAnAsync(cookie, $"Vorlagenaufgabe {index}", Vorlage);
            Assert.That(aufgabe.Status, Is.EqualTo(201), aufgabe.Inhalt);
        }
    }

    public async Task MesseKopierenAsync()
    {
        var verbindung = anmeldung.TestdatenbankVerbindung;
        var board = await Datenbankleser.BoardIdAsync(verbindung, Vorlage);
        var benutzer = await Datenbankleser.BenutzerIdAsync(verbindung, "mi");
        const string sql = """
            INSERT INTO dbo.Spalte (BoardId, Name, Position, AngelegtAm, AngelegtVonBenutzerId, GeaendertAm, GeaendertVonBenutzerId)
                 SELECT @BoardId, CONCAT(N'Spalte ', value), value, SYSDATETIMEOFFSET(), @BenutzerId, SYSDATETIMEOFFSET(), @BenutzerId
                   FROM GENERATE_SERIES(4, 100);
            """;
        await new SqlZugriff().MitVerbindungAsync(verbindung, db => db.FuehreAusAsync(sql, [
            new("@BoardId", board), new("@BenutzerId", benutzer)], default));

        await MissKopieAsync("Aufwärmkopie");
        var messungen = new double[20];
        for (var index = 0; index < messungen.Length; index++)
        {
            messungen[index] = await MissKopieAsync($"Messkopie {index + 1}");
        }

        Array.Sort(messungen);
        var median = (messungen[9] + messungen[10]) / 2;
        var p95 = messungen[18];
        TestContext.Out.WriteLine(FormattableString.Invariant($"100 Spalten, 20 HTTP-Läufe: Median {median:F1} ms, p95 {p95:F1} ms."));
    }

    private async Task<double> MissKopieAsync(string titel)
    {
        var rumpf = JsonSerializer.Serialize(new { titel });
        var uhr = Stopwatch.StartNew();
        var antwort = await _api.SendeKopieAsync(Vorlage, rumpf, cookie);
        uhr.Stop();
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        using var inhalt = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(inhalt.RootElement.GetProperty("spalten").GetArrayLength(), Is.EqualTo(100));
        return uhr.Elapsed.TotalMilliseconds;
    }

    public async Task DannWirdDieZuGrosseAnfrageAbgewiesenAsync()
    {
        BoardAnlegen.DannWurdeAbgewiesen(FordereAntwort(), 413, "anfrage.zu-gross");
        var bestand = await Datenbankleser.BoardbestandAsync(anmeldung.TestdatenbankVerbindung);
        Assert.That(bestand, Is.EqualTo(new[] { 1, 1, 3, 1, 1 }));
    }

    public async Task DannDarfNurEinAdministratorMitSitzungDuplizierenAsync()
    {
        var eingeladen = await BereiteBenutzerVorAsync("jb", "eingeladen");
        var bearbeiter = await BereiteBenutzerVorAsync("tk", "bearbeiten");
        var fremd = await BereiteBenutzerVorAsync("ab", null);
        var vorher = await Datenbankleser.BoardbestandAsync(anmeldung.TestdatenbankVerbindung);
        Assert.That(vorher[3], Is.EqualTo(3), "Die Vorlage hat Mira und zwei weitere Berechtigte.");
        var key = await new ApiKeyApi(anmeldung.Instanz).LegeAnAsync("Kopierprobe", cookie);
        Assert.That(key.Status, Is.EqualTo(201));
        var bearer = "Bearer " + RechteApi.Felder(key)["schluessel"];

        BoardAnlegen.DannWurdeAbgewiesen(await _api.SendeKopieAsync(Vorlage, "[", null, inhaltstyp: "text/plain"),
            401, "anmeldung.erforderlich");
        foreach (var sitzung in new[] { null, cookie })
        {
            var mitKey = await _api.SendeKopieAsync(Vorlage, Kopierwunsch, sitzung, autorisierung: bearer);
            BoardAnlegen.DannWurdeAbgewiesen(mitKey, 403, "anmeldung.sitzung-erforderlich");
        }

        foreach (var sitzung in new[] { eingeladen, bearbeiter })
        {
            var keinAdministrator = await _api.SendeKopieAsync(Vorlage, """{"titel":"Vorlage Projekt"}""", sitzung);
            BoardAnlegen.DannWurdeAbgewiesen(keinAdministrator, 403, "recht.fehlt");
        }

        var nichtSichtbar = await _api.SendeKopieAsync(Vorlage, Kopierwunsch, fremd);
        var unbekannt = await _api.SendeKopieAsync("unbekannt", Kopierwunsch, fremd);
        BoardAnlegen.DannWurdeAbgewiesen(nichtSichtbar, 404, "board.nicht-gefunden");
        BoardAnlegen.DannWurdeAbgewiesen(unbekannt, 404, "board.nicht-gefunden");
        Assert.That(nichtSichtbar.Inhalt, Is.EqualTo(unbekannt.Inhalt));
        var bestand = await Datenbankleser.BoardbestandAsync(anmeldung.TestdatenbankVerbindung);
        Assert.That(bestand, Is.EqualTo(vorher));

        var admin = anmeldung.CookieDesSuperadmins;
        var kopie = await _api.SendeKopieAsync(Vorlage, Kopierwunsch, admin);
        BoardAnlegen.DannIstDasBoardAngelegt(kopie, "Projekt Alpha", Projekt);
        await PruefeProtokollOhneTitelAsync(eingeladen);
    }

    private async Task PruefeProtokollOhneTitelAsync(string eingeladen)
    {
        const string titel = "Markenwort-7Q";
        const string slug = "markenwort-7q";
        var rumpf = JsonSerializer.Serialize(new { titel });
        var abgewiesen = await _api.SendeKopieAsync(Vorlage, rumpf, eingeladen);
        BoardAnlegen.DannWurdeAbgewiesen(abgewiesen, 403, "recht.fehlt");
        var angenommen = await _api.SendeKopieAsync(Vorlage, rumpf, cookie);
        BoardAnlegen.DannIstDasBoardAngelegt(angenommen, titel, slug);
        var verbindung = anmeldung.TestdatenbankVerbindung;
        var kopieId = await Datenbankleser.BoardIdAsync(verbindung, slug);
        var vorlageId = await Datenbankleser.BoardIdAsync(verbindung, Vorlage);

        await anmeldung.BeendeGeordnetAsync();

        var zeilen = anmeldung.Dateiprotokoll();
        Assert.That(zeilen.Any(zeile => zeile.Ereignis == "board.dupliziert" && zeile.Zahl("boardid") == kopieId), Is.True);
        var hatAbweisung = zeilen.Any(zeile => zeile.Ereignis == "board.duplizieren-abgewiesen"
            && zeile.Zahl("vorlageid") == vorlageId && zeile.Text("grund") == "recht.fehlt");
        Assert.That(hatAbweisung, Is.True);
        Assert.That(anmeldung.RoheDateizeilen(), Has.None.Contains(titel).And.None.Contains(slug));
    }

    public async Task DannGeltenFormgrenzenUndAdressregelAsync()
    {
        var falscherTyp = await _api.SendeKopieAsync(Vorlage, Kopierwunsch.PadRight(2049), cookie, inhaltstyp: "text/plain");
        BoardAnlegen.DannWurdeAbgewiesen(falscherTyp, 415, "anfrage.kein-json");
        foreach (var form in new[] { "{}", """{"titel":5}""", "[" })
        {
            var abgewiesen = await _api.SendeKopieAsync(Vorlage, form, cookie);
            BoardAnlegen.DannWurdeAbgewiesen(abgewiesen, 400, "anfrage.ungueltig");
        }

        foreach (var (titel, grund) in new (string, string)[]
        {
            (" ", "leer"), (new string('a', 101), "zu-lang"), ("🚀", "ohne-adresse"), ("Projekt\nAlpha", "ungueltig")
        })
        {
            var inhalt = JsonSerializer.Serialize(new { titel });
            var ungueltig = await _api.SendeKopieAsync("unbekannt", inhalt, cookie);
            BoardAnlegen.DannWurdeAbgewiesen(ungueltig, 400, $"board.titel-{grund}");
        }

        var vergeben = await _api.SendeKopieAsync(Vorlage, """{"titel":"Vorlage Projekt"}""", cookie);
        BoardAnlegen.DannWurdeAbgewiesen(vergeben, 409, "board.adresse-vergeben", Vorlage);
        var bestand = await Datenbankleser.BoardbestandAsync(anmeldung.TestdatenbankVerbindung);
        Assert.That(bestand, Is.EqualTo(new[] { 1, 1, 3, 1, 1 }));

        var grenze = """{"titel":" Projekt Alpha "}""".PadRight(2048);
        var angelegt = await _api.SendeKopieAsync(Vorlage, grenze, cookie, gestueckelt: true);
        BoardAnlegen.DannIstDasBoardAngelegt(angelegt, "Projekt Alpha", Projekt);
        var wiederholt = await _api.SendeKopieAsync(Vorlage, Kopierwunsch, cookie);
        BoardAnlegen.DannWurdeAbgewiesen(wiederholt, 409, "board.adresse-vergeben", Projekt);

        var hundertCodepunkte = "a" + string.Concat(Enumerable.Repeat("🚀", 99));
        var rumpf = JsonSerializer.Serialize(new { titel = hundertCodepunkte });
        var grenzwert = await _api.SendeKopieAsync(Vorlage, rumpf, cookie);
        BoardAnlegen.DannIstDasBoardAngelegt(grenzwert, hundertCodepunkte, "a");
    }

    private async Task<string> BereiteBenutzerVorAsync(string kuerzel, string? stufe)
    {
        const string passwort = "Kopierprobe-Sitzung-0815";
        await anmeldung.LegeBenutzerAnAsync(kuerzel, passwort);
        if (stufe is not null)
        {
            var setzeRecht = RechteApi.Setze(Vorlage, kuerzel, RechteApi.Stufe(stufe), cookie);
            var gesetzt = await anmeldung.Instanz.SendeAsync(setzeRecht);
            Assert.That(gesetzt.Status, Is.EqualTo(200), gesetzt.Inhalt);
        }

        var angemeldet = await anmeldung.WennSichEinClientAnmeldetAsync(kuerzel, passwort);
        Assert.That(angemeldet.Status, Is.EqualTo(200), angemeldet.Inhalt);
        var sitzung = SuperadminFestlegen.SitzungscookieAus(angemeldet);
        if (sitzung is null)
        {
            throw new InvalidOperationException($"Für {kuerzel} wurde keine Sitzung gesetzt.");
        }

        return sitzung;
    }

    private Apiantwort FordereAntwort()
    {
        if (_antwort is not { } antwort)
        {
            throw new InvalidOperationException("Die Kopieranfrage wurde nicht gesendet.");
        }

        return antwort;
    }

    public ValueTask DisposeAsync() => anmeldung.DisposeAsync();
}
