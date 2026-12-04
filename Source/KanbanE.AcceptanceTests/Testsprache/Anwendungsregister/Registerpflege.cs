using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Treiber.AnwendungsregisterApi;

namespace KanbanE.AcceptanceTests.Testsprache.Anwendungsregister;

internal sealed class Registerpflege(BenutzerAnlegen instanz) : IAsyncDisposable
{
    public static readonly Anwendungszeile KanbanD = new("kd", "kanbanD", "ssh://host/kanbanD");
    public static readonly Anwendungszeile Gitreview = new("gw", "gitreviewA", null);
    private readonly AnwendungsregisterApi _api = new(instanz.Instanz);
    private string Superadmin => instanz.CookieDesSuperadmins;

    public static async Task<Registerpflege> GegebenEingerichteteInstanzAsync() =>
        new(await BenutzerAnlegen.GegebenDerAngemeldeteSuperadminUndMiAsync());

    public Task<string> MeldeMiAnAsync() =>
        instanz.MeldeAnUndHoleCookieAsync(BenutzerAnlegen.Mi, BenutzerAnlegen.PasswortVonMi);

    public async Task LegeGleichlautendenBenutzerAnAsync(string kuerzel, string name)
    {
        var angelegt = await instanz.WennDerSuperadminAnlegtAsync(kuerzel, kuerzel, name, BenutzerAnlegen.PasswortVonJb);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
    }

    public async Task TrageEinAsync(Anwendungszeile anwendung) =>
        ErwarteGespeichert(await _api.LegeAnAsync(Superadmin, anwendung), 201, anwendung);

    public async Task AendereAsync(Anwendungszeile anwendung) =>
        ErwarteGespeichert(await _api.AendereAsync(Superadmin, anwendung), 200, anwendung);

    public async Task ErwarteLeereKuerzelfolgenAsync(string bisher, string neu) =>
        PruefeLeereFolgen(await _api.LiesKuerzelfolgenAsync(Superadmin, bisher, neu));

    public async Task WechsleKuerzelAsync(Anwendungszeile vorher, string neu) =>
        ErwarteGespeichert(await _api.WechsleKuerzelAsync(Superadmin, vorher.Kuerzel, neu, "true"), 200, vorher with { Kuerzel = neu });

    // Die Warnung merkt sich, welche Anwendung sie meint: der Stand kommt mit der Folgenantwort und ist nie Teil des Antworttextes.
    public async Task<string> LiesStandDerWarnungAsync(string bisher, string neu)
    {
        var folgen = await _api.LiesKuerzelfolgenAsync(Superadmin, bisher, neu);
        Assert.That(folgen.Status, Is.EqualTo(200), folgen.Inhalt);
        var stand = LiesStand(folgen);
        Assert.That(stand, Is.Not.Null.And.Not.Empty, "die Warnung nennt ihren Stand als ETag");
        return stand!;
    }

    public async Task ErwarteWechselMitStandAsync(string bisher, string neu, string? stand, int status, string? code)
    {
        var antwort = await _api.WechsleKuerzelMitStandAsync(Superadmin, bisher, neu, stand);
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        if (code is not null)
        {
            Assert.That(BenutzerAnlegen.FehlercodeAus(antwort), Is.EqualTo(code));
        }
    }

    public async Task ErwarteAbgeloestesKuerzelGesperrtAsync(string kuerzel) =>
        ErwarteAbweisung(await _api.LegeAnAsync(Superadmin, new(kuerzel, "Früheres Kürzel", null)), 409, "anwendung.kuerzel-vergeben");

    public async Task ErwarteFehlendeBestaetigungAsync(string bisher, string neu, string? bestaetigung, bool nurInAbfrage)
    {
        var antwort = await _api.WechsleKuerzelAsync(Superadmin, bisher, neu, bestaetigung, bestaetigungNurInAbfrage: nurInAbfrage);
        ErwarteAbweisung(antwort, 400, "kuerzel.unbestaetigt");
    }

    public async Task ErwarteAnzahlAbgeloesterKuerzelAsync(int anzahl)
    {
        var bestand = await Datenbankleser.ZaehleAbgeloesteAnwendungskuerzelAsync(instanz.TestdatenbankVerbindung);
        Assert.That(bestand, Is.EqualTo(anzahl));
    }

    public Task ErwarteAbgeloestesKuerzelAnAllenEinzelwegenAsync(string alt, string aktuell) =>
        _api.ErwarteAbgeloestesKuerzelAnAllenEinzelwegenAsync(Superadmin, alt, aktuell);

    public Task<IReadOnlyDictionary<string, string>> StandAsync() => Anwendungsbestand.StandAsync(instanz.TestdatenbankVerbindung);

    public async Task ErwarteStandUnveraendertAsync(IReadOnlyDictionary<string, string> vorher) =>
        Assert.That(await StandAsync(), Is.EqualTo(vorher), "nichts geschrieben: Anwendung, beide Register, Herkunft und Historien gleich");

    public Task<IReadOnlyList<Registerzeile>> RegisterzeilenAsync() => Anwendungsbestand.RegisterAsync(instanz.TestdatenbankVerbindung);

    public Task<int> AnwendungIdAsync(string kuerzel) => Anwendungsbestand.AnwendungIdAsync(instanz.TestdatenbankVerbindung, kuerzel);

    // Rohe Bytes im Körper (ADR-0052): Text würde ein einzelnes Ersatzzeichen beim Kodieren still durch U+FFFD ersetzen.
    public async Task ErwarteUngueltigeBytesImWechselkoerperAsync(string alt, byte[] inhalt)
    {
        var antwort = await instanz.Instanz.SendeAsync(new Apianfrage(HttpMethod.Put, $"/api/anwendungen/{alt}/kuerzel", Inhaltstyp: "application/json",
            Cookie: Superadmin, Inhaltsbytes: inhalt));
        Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((400, """{"fehler":"anfrage.ungueltig"}""")));
    }

    // Ungültiges UTF-8 in der Abfrage dekodiert ASP.NET zu U+FFFD (ADR-0052 Abschnitt 1): fachlich ungültig, nie 500.
    public async Task ErwarteUngueltigesUtf8InDerAbfrageAsync(string alt)
    {
        var antwort = await instanz.Instanz.SendeRohMitMethodeAsync("GET", $"/api/anwendungen/{alt}/kuerzel-folgen?neu=%ED%A0%80",
            ["Accept: application/json", $"Cookie: {Superadmin}"], null);
        Assert.That((antwort.Status, System.Text.Encoding.UTF8.GetString(antwort.Koerper)),
            Is.EqualTo((400, """{"fehler":"anwendung.kuerzel-ungueltig"}""")));
    }

    public string CookieDesSuperadmins => Superadmin;

    public Task<string> HoleKeyAsync() => _api.HoleKeyAsync(Superadmin);

    // Roh mit eigenen Kopfzeilen (If-Match in allen Formen): der Treiber kodiert den Kopf auf Wunsch als UTF-8.
    public Task<Rohantwort> SendeRohAsync(string methode, string pfad, string? cookie, string? rumpf, bool kopfAlsUtf8, params string[] kopfzeilen)
    {
        var alle = new List<string> { "Accept: application/json" };
        if (cookie is not null)
        {
            alle.Add($"Cookie: {cookie}");
        }

        var nenntInhaltstyp = kopfzeilen.Any(zeile => zeile.StartsWith("Content-Type:", StringComparison.OrdinalIgnoreCase));
        if (rumpf is not null && !nenntInhaltstyp)
        {
            alle.Add("Content-Type: application/json");
        }

        alle.AddRange(kopfzeilen);
        return instanz.Instanz.SendeRohMitMethodeAsync(methode, pfad, alle, rumpf, kopfAlsUtf8);
    }

    public IReadOnlyList<string> Konsolenausgabe() => instanz.Konsolenausgabe();

    public async Task<bool> ProtokollenthaeltAbweisungenAsync(int mindestens)
    {
        var frist = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < frist)
        {
            if (instanz.Instanz.Konsolenprotokoll().Count(zeile => zeile.Ereignis == "anfrage.abgewiesen") >= mindestens)
            {
                return true;
            }

            await Task.Delay(100);
        }

        return false;
    }

    public async Task ErwarteUnklareAbfragenAbgewiesenAsync(string alt)
    {
        foreach (var abfrage in new[] { "?neu=kx&neu=gw", "?neu=", "" })
        {
            var antwort = await instanz.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, $"/api/anwendungen/{alt}/kuerzel-folgen{abfrage}",
                Cookie: Superadmin));
            Assert.That(antwort.Status, Is.EqualTo(400), $"„{abfrage}“");
        }

        // ASP.NET liest Abfrageschlüssel ohne Groß/Klein: „NEU=kx“ ist derselbe Wert wie „neu=kx“, es zählt nie für einen anderen Wert.
        var gross = await instanz.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, $"/api/anwendungen/{alt}/kuerzel-folgen?NEU=kx", Cookie: Superadmin));
        var klein = await instanz.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, $"/api/anwendungen/{alt}/kuerzel-folgen?neu=kx", Cookie: Superadmin));
        Assert.That((gross.Status, gross.Inhalt), Is.EqualTo((klein.Status, klein.Inhalt)));
    }

    public async Task ErwarteUngeeignetenWechselkoerperAsync(string alt, string inhalt, string typ, int status, string code)
    {
        var antwort = await _api.SendeKuerzelwechselAsync(Superadmin, alt, inhalt, typ);
        Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((status, $"{{\"fehler\":\"{code}\"}}")));
    }

    public async Task ErwartePrivateAntwortenUndProtokollOhneFremdtextAsync(Anwendungszeile anwendung, string marke, string mi)
    {
        var falscheForm = marke + "!";
        await PruefeAntwortpaarAsync(Superadmin, anwendung.Kuerzel, falscheForm, 400, "anwendung.kuerzel-ungueltig");
        await PruefeAntwortpaarAsync(mi, anwendung.Kuerzel, marke, 403, "recht.fehlt");
        await PruefeAntwortpaarAsync(Superadmin, "zz", marke, 404, "anwendung.unbekannt");
        await PruefeAntwortpaarAsync(Superadmin, anwendung.Kuerzel, Gitreview.Kuerzel, 409, "anwendung.kuerzel-vergeben");
        await PruefeAntwortpaarAsync(Superadmin, anwendung.Kuerzel, marke, 200, null);

        const string ereignis = "anwendung.kuerzel-geaendert";
        var protokolliert = await instanz.ProtokollEnthaeltBinnenSekundenAsync(zeile => zeile.Ereignis == ereignis, 10);
        Assert.That(protokolliert, Is.True);
        var erfolg = instanz.Konsolenausgabe().Single(zeile => zeile.Contains(ereignis, StringComparison.Ordinal));
        Assert.That(erfolg, Does.Contain("anwendungId=").And.Contain("benutzerId="));
        Assert.That(instanz.Konsolenausgabe(), Has.None.Contains(marke));
    }

    private async Task PruefeAntwortpaarAsync(string cookie, string bisher, string neu, int status, string? code)
    {
        var folgen = await _api.LiesKuerzelfolgenAsync(cookie, bisher, neu);
        var wechsel = await _api.WechsleKuerzelAsync(cookie, bisher, neu, "true");
        foreach (var antwort in new[] { folgen, wechsel })
        {
            Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
            ErwartePrivateJsonantwort(antwort);
            if (code is not null)
            {
                Assert.That(antwort.Inhalt, Is.EqualTo($"{{\"fehler\":\"{code}\"}}"));
            }
        }
    }

    public async Task ErwarteKeinKuerzelrechtAsync(string cookie, string ziel)
    {
        ErwarteAbweisung(await _api.LiesKuerzelfolgenAsync(cookie, ziel, "x1"), 403, "recht.fehlt");
        ErwarteAbweisung(await _api.WechsleKuerzelAsync(cookie, ziel, "x1", "true"), 403, "recht.fehlt");
    }

    public async Task ErwarteSitzungspflichtBeimKuerzelwechselAsync(string ziel)
    {
        var key = await _api.HoleKeyAsync(Superadmin);
        ErwarteAbweisung(await _api.LiesKuerzelfolgenAsync(null, ziel, "kx", key), 403, "anmeldung.sitzung-erforderlich");
        ErwarteAbweisung(await _api.WechsleKuerzelAsync(null, ziel, "kx", "true", key), 403, "anmeldung.sitzung-erforderlich");
        ErwarteAbweisung(await _api.LiesKuerzelfolgenAsync(null, ziel, "kx"), 401, "anmeldung.erforderlich");
        ErwarteAbweisung(await _api.WechsleKuerzelAsync(null, ziel, "kx", "true"), 401, "anmeldung.erforderlich");
    }

    public async Task ErwarteKeineRueckkehrZumAbgeloestenKuerzelAsync(string aktuell, string abgeloest)
    {
        ErwarteAbweisung(await _api.LiesKuerzelfolgenAsync(Superadmin, aktuell, abgeloest), 409, "anwendung.kuerzel-vergeben");
        ErwarteAbweisung(await _api.WechsleKuerzelAsync(Superadmin, aktuell, abgeloest, "true"), 409, "anwendung.kuerzel-vergeben");
    }

    public async Task ErwarteKeineAufloesungEinesKuerzelsAsync(string abgeloest)
    {
        ErwarteAbweisung(await _api.LiesKuerzelfolgenAsync(Superadmin, abgeloest, "ky"), 404, "anwendung.unbekannt");
        ErwarteAbweisung(await _api.WechsleKuerzelAsync(Superadmin, abgeloest, "ky", "true"), 404, "anwendung.unbekannt");
        ErwarteAbweisung(await _api.AendereAsync(Superadmin, new(abgeloest, "Nicht gespeichert", null)), 404, "anwendung.unbekannt");
        await ErwarteUnbekanntBeimEntfernenAsync(abgeloest);
    }

    public async Task ErwarteKeineWarnungZuNeuemKuerzelAsync(string bisher, string neu)
    {
        var code = "anwendung.kuerzel-ungueltig";
        if (bisher == neu)
        {
            code = "kuerzel.unveraendert";
        }

        ErwarteAbweisung(await _api.LiesKuerzelfolgenAsync(Superadmin, bisher, neu), 400, code);
        ErwarteAbweisung(await _api.WechsleKuerzelAsync(Superadmin, bisher, neu, "true"), 400, code);
    }

    public async Task EntferneAsync(string kuerzel) =>
        Assert.That((await _api.EntferneAsync(Superadmin, kuerzel)).Status, Is.EqualTo(204));

    public Task ErwarteRegisterAsync(params Anwendungszeile[] erwartet) => ErwarteRegisterMitSitzungAsync(Superadmin, erwartet);

    public Task ErwarteRegisterVonMiAsync(string cookie, params Anwendungszeile[] erwartet) =>
        ErwarteRegisterMitSitzungAsync(cookie, erwartet);

    private async Task ErwarteRegisterMitSitzungAsync(string cookie, Anwendungszeile[] erwartet) =>
        Assert.That(await _api.LiesAsync(cookie), Is.EqualTo(erwartet));

    public async Task ErwarteUnbekanntBeimEntfernenAsync(string kuerzel) =>
        ErwarteAbweisung(await _api.EntferneAsync(Superadmin, kuerzel), 404, "anwendung.unbekannt");

    public async Task ErwarteEintragsfehlerAsync(Anwendungszeile anwendung, string code) =>
        ErwarteAbweisung(await _api.LegeAnAsync(Superadmin, anwendung), 400, code);

    public async Task ErwarteLesesperreOhneSitzungAsync() =>
        ErwarteAbweisung(await _api.ListeAsync(null), 401, "anmeldung.erforderlich");

    public Task PruefeLesevertragAsync() => _api.PruefeVertragAsync(Superadmin);

    public async Task ErwartePflegeverboteAsync(string mi, Anwendungszeile vorhanden)
    {
        ErwarteAbweisung(await _api.LegeAnAsync(mi, Gitreview), 403, "recht.fehlt");
        ErwarteAbweisung(await _api.AendereAsync(mi, vorhanden with { Name = "Nicht erlaubt" }), 403, "recht.fehlt");
        ErwarteAbweisung(await _api.EntferneAsync(mi, vorhanden.Kuerzel), 403, "recht.fehlt");
        await ErwarteRegisterVonMiAsync(mi, vorhanden);
    }

    public async Task ErwarteKonflikteAsync(Anwendungszeile vorhanden)
    {
        ErwarteAbweisung(await _api.LegeAnAsync(Superadmin, vorhanden with { Name = "Anderer Name" }),
            409, "anwendung.kuerzel-vergeben");
        ErwarteAbweisung(await _api.LegeAnAsync(Superadmin, vorhanden with { Kuerzel = "kd2", Name = vorhanden.Name.ToUpperInvariant() }),
            409, "anwendung.name-vergeben");
    }

    public async Task ErwarteGenauEineAnlageBeiGleichzeitigkeitAsync(Anwendungszeile anwendung)
    {
        var antworten = await Task.WhenAll(_api.LegeAnAsync(Superadmin, anwendung), _api.LegeAnAsync(Superadmin, anwendung));
        Assert.That(antworten.Select(antwort => antwort.Status), Is.EquivalentTo(new[] { 201, 409 }));
        ErwarteGespeichert(antworten.Single(antwort => antwort.Status == 201), 201, anwendung);
        ErwarteAbweisung(antworten.Single(antwort => antwort.Status == 409), 409, "anwendung.kuerzel-vergeben");
        await ErwarteRegisterAsync(anwendung);
    }

    public async Task ErwarteVollesRegisterAsync(Anwendungszeile anwendung) =>
        ErwarteAbweisung(await _api.LegeAnAsync(Superadmin, anwendung), 409, "anwendung.zu-viele");

    public async Task ErwarteKoerpergrenzenAsync(string kuerzel)
    {
        foreach (var pfadkuerzel in new[] { null, kuerzel })
        {
            ErwarteAbweisung(await _api.SendeAsync(Superadmin, pfadkuerzel, new string('x', 16385)), 413, "anfrage.zu-gross");
            ErwarteAbweisung(await _api.SendeAsync(Superadmin, pfadkuerzel, new string('x', 1024 * 1024), gestueckelt: true),
                413, "anfrage.zu-gross");
            ErwarteAbweisung(await _api.SendeAsync(Superadmin, pfadkuerzel, "{}", "text/plain"), 415, "anfrage.kein-json");
            ErwarteAbweisung(await _api.SendeAsync(Superadmin, pfadkuerzel, """{"name":"Neu","fremd":true}"""), 400, "anfrage.ungueltig");
        }

        ErwarteAbweisung(await _api.SendeAsync(Superadmin, kuerzel, """{"kuerzel":"neu","name":"Neu"}"""), 400, "anfrage.ungueltig");
    }

    public async Task PruefeProtokollAsync(Anwendungszeile markierteAnwendung)
    {
        foreach (var ereignis in new[] { "anwendung.angelegt", "anwendung.geaendert", "anwendung.entfernt" })
        {
            var protokolliert = await instanz.ProtokollEnthaeltBinnenSekundenAsync(
                zeile => zeile.Ereignis == ereignis && zeile.Text("kuerzel") == markierteAnwendung.Kuerzel, 10);
            Assert.That(protokolliert, Is.True, ereignis);
        }

        var kontrollmarke = new Anwendungszeile("logprobe", "Protokollkontrolle", null);
        await TrageEinAsync(kontrollmarke);
        var kontrolliert = await instanz.ProtokollEnthaeltBinnenSekundenAsync(
            zeile => zeile.Ereignis == "anwendung.angelegt" && zeile.Text("kuerzel") == kontrollmarke.Kuerzel, 10);
        Assert.That(kontrolliert, Is.True);
        var protokoll = instanz.Konsolenausgabe();
        Assert.That(protokoll, Has.Some.Contains(kontrollmarke.Kuerzel));
        Assert.That(protokoll, Has.None.Contains(markierteAnwendung.Name));
        Assert.That(protokoll, Has.None.Contains(markierteAnwendung.Repository!));
        var abweisungen = instanz.Instanz.Konsolenprotokoll()
            .Where(zeile => zeile.Ereignis == "anwendung.abgewiesen" && zeile.Text("grund") == "recht.fehlt");
        Assert.That(abweisungen.Count(), Is.EqualTo(3));
    }

    public async Task PruefeRepositorytextOhneVerbindungAsync(bool auchImBrowser = false)
    {
        using var socket = new Repositorysocket();
        var kd = KanbanD with { Repository = $"ssh://127.0.0.1:{socket.Port}/kanbanD" };
        var gw = Gitreview with { Repository = $"http://127.0.0.1:{socket.Port}/gitreviewA" };
        await TrageEinAsync(kd);
        await TrageEinAsync(gw);
        var geaendert = kd with { Repository = $"git@127.0.0.1:{socket.Port}" };
        await AendereAsync(geaendert);
        await ErwarteRegisterAsync(gw, geaendert);
        if (auchImBrowser)
        {
            await using var browser = await MeldeImBrowserAnAsync(false, 1024);
            await browser.Anwendungen.OeffneUeberKontoAsync();
            await browser.Anwendungen.PruefeReinenTextAsync(gw);
            await browser.Anwendungen.PruefeReinenTextAsync(geaendert);
            await socket.PruefeNurDieKontrollverbindungAsync();
            return;
        }

        await socket.PruefeNurDieKontrollverbindungAsync();
    }

    public async Task<Anmeldeseite> MeldeImBrowserAnAsync(bool dunkel, int breite)
    {
        var seite = await instanz.Instanz.StarteAnmeldeseiteAsync(new Darstellung(breite < 600, dunkel));
        try
        {
            await seite.Klassen.StellBreiteEinAsync(breite);
            await seite.OeffneAsync("/");
            await seite.MeldeAnAsync(BenutzerAnlegen.Superadmin, SuperadminFestlegen.Beispielpasswort);
            return seite;
        }
        catch
        {
            await seite.DisposeAsync();
            throw;
        }
    }

    private static void ErwarteAbweisung(Apiantwort antwort, int status, string code)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        Assert.That(BenutzerAnlegen.FehlercodeAus(antwort), Is.EqualTo(code));
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await instanz.Instanz.BeendeGeordnetAsync();
        }
        finally
        {
            await instanz.DisposeAsync();
        }
    }
}
