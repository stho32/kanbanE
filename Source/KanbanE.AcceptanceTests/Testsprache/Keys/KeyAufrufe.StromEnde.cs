using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Keys;

// R00107 K3–K8 (I0238, B1063): der offene Key-Strom endet mit dem Ausweis; Zeiten sind Mechanismus (Herzschläge vor dem Ende), nie eine Pause.
internal sealed partial class KeyAufrufe
{
    // K3, D1, D2, D9, G3: Widerruf beendet den Strom höchstens einen Herzschlag nach der Antwort, ohne Rahmen; der Platz ist frei.
    public async Task DannEndetDerStromNachWiderrufAmHerzschlagOhneSchlussrahmenAsync()
    {
        var mi = await MiAsync();
        var referenz = await RufeAsync("GET", StromPfad, ErfundenerKey);
        using var strom = await OeffneStromAsync(Factory, null);
        await LiesHerzschlagAsync(strom);

        await WiderrufeAsync("factory");

        ApiKeyApi.PruefeAbgewiesen(await RufeAsync("GET", "/api/boards", Factory), 401, "anmeldung.erforderlich");
        var rest = await LiesBisZumEndeAsync(strom);
        Assert.That(rest.Select(teil => teil.Art), Is.All.EqualTo(Herzschlag), "nach dem Widerruf kommt nie ein Rahmen");
        Assert.That(rest.Count, Is.LessThanOrEqualTo(1), "höchstens der Herzschlag des schon laufenden Takts");
        var wieder = await RufeAsync("GET", StromPfad, Factory);
        PruefeAusweis401(wieder, "Wiederöffnen");
        PruefeGleich(wieder, referenz, "Wiederöffnen gegen erfundenen Key");

        Assert.That(await _welt.HatDerServerStroemeBeendetAsync(1), Is.True, "der Server hat den Strom beendet");
        var offene = new List<Stromoeffnung>();
        try
        {
            for (var nummer = 0; nummer < 10; nummer++)
            {
                offene.Add(await OeffneStromAsync(null, mi));
                Assert.That(offene[^1].Status, Is.EqualTo(200), $"Strom {nummer + 1} von 10: der Platz des Key-Stroms ist frei");
            }
        }
        finally
        {
            offene.ForEach(strom => strom.Dispose());
        }
    }

    // K4, D7: Rechteentzug beendet den Strom sofort (Takt 30 s) mit dem Schlussrahmen; der Key gilt weiter.
    public async Task DannBeendetDerRechteentzugDenStromSofortMitSchlussrahmenAsync()
    {
        using var strom = await OeffneStromAsync(Factory, null);

        var entzug = await Instanz.SendeAsync(RechteApi.Entziehe(AufgabeAnlegen.Board, "mi", Superadmin));
        Assert.That(entzug.Status, Is.InRange(200, 299), entzug.Inhalt);

        Assert.That(await strom.LiesNaechstenAsync(), Is.EqualTo(new Stromteil("zugriff.beendet", """{"grund":"recht"}""")),
            "der nächste Rahmen ist der Schlussrahmen, vor jedem Herzschlag");
        Assert.That(await strom.LiesNaechstenAsync(), Is.Null, "danach Ende");
        Assert.That((await RufeAsync("GET", "/api/wer", Factory)).Status, Is.EqualTo(200), "der Key gilt weiter");
        ApiKeyApi.PruefeAbgewiesen(await RufeAsync("GET", StromPfad, Factory), 404, "board.nicht-gefunden");
    }

    // K5, D5: ein gelöschter Benutzer beendet den Strom am Herzschlag, ohne Rahmen; Wiederöffnen ist 401.
    public async Task DannEndetDerStromNachLoeschenDesBenutzersAmHerzschlagAsync()
    {
        var referenz = await RufeAsync("GET", StromPfad, ErfundenerKey);
        using var strom = await OeffneStromAsync(Factory, null);
        await LiesHerzschlagAsync(strom);

        var geloescht = await Instanz.SendeAsync(BenutzerverwaltungApi.Loeschen("mi", Superadmin));
        Assert.That(geloescht.Status, Is.EqualTo(200), geloescht.Inhalt);

        var rest = await LiesBisZumEndeAsync(strom);
        Assert.That(rest.Select(teil => teil.Art), Is.All.EqualTo(Herzschlag));
        Assert.That(rest.Count, Is.LessThanOrEqualTo(1));
        PruefeGleich(await RufeAsync("GET", StromPfad, Factory), referenz, "Wiederöffnen nach dem Löschen");
    }

    // K6, D6: ein neu gesetztes Passwort beendet den Strom am Herzschlag; der Key bleibt, das Öffnen verlangt zuerst den Wechsel.
    public async Task DannEndetDerStromNachNeuemPasswortAmHerzschlagAsync()
    {
        using var strom = await OeffneStromAsync(Factory, null);
        await LiesHerzschlagAsync(strom);

        var neu = await Instanz.SendeAsync(new Apianfrage(HttpMethod.Put, "/api/benutzer/mi/passwort", """{"neues":"mi-neu-gesetzt-2026"}""",
            Json, Superadmin));
        Assert.That(neu.Status, Is.EqualTo(204), neu.Inhalt);

        var rest = await LiesBisZumEndeAsync(strom);
        Assert.That(rest.Select(teil => teil.Art), Is.All.EqualTo(Herzschlag));
        Assert.That(rest.Count, Is.LessThanOrEqualTo(1));
        Assert.That(await _welt.Anmeldung.ProtokollEnthaeltBinnenSekundenAsync(
            zeile => zeile.Ereignis == "strom.beendet" && zeile.Text("grund") == "passwortpflicht", 10), Is.True);
        ApiKeyApi.PruefeAbgewiesen(await RufeAsync("GET", StromPfad, Factory), 403, "passwort.wechsel-erforderlich");
    }

    // K7, D3: Widerruf und danach Rechteentzug (Takt 30 s) — der tote Ausweis bekommt nie einen Rahmen.
    public async Task DannBekommtEinWiderrufenerKeyNachEntzugKeinenSchlussrahmenAsync()
    {
        using var strom = await OeffneStromAsync(Factory, null);
        await WiderrufeAsync("factory");

        var entzug = await Instanz.SendeAsync(RechteApi.Entziehe(AufgabeAnlegen.Board, "mi", Superadmin));
        Assert.That(entzug.Status, Is.InRange(200, 299), entzug.Inhalt);

        Assert.That(await strom.LiesNaechstenAsync(), Is.Null, "der Entzug löst die Prüfung aus, der Ausweis ist tot: Ende ohne einen Rahmen");
    }

    // D4, B3: der Herzschlag folgt der KeyId — ein zweiter Key desselben Benutzers rettet den Strom nicht, und das Cookie gehört dem Cookie-Strom.
    public async Task DannFolgtDerHerzschlagDemKeyUndNieDemBenutzerOderDemCookieAsync()
    {
        var mi = await MiAsync();
        var zweit = "Bearer " + BenutzerAnlegen.TextfeldAus(await LegeKeyAnAsync("zweit", mi), "schluessel");
        using var mitFactory = await OeffneStromAsync(Factory, null);
        using var mitZweit = await OeffneStromAsync(zweit, null);
        using var mitCookie = await OeffneStromAsync(null, mi);
        foreach (var strom in new[] { mitFactory, mitZweit, mitCookie })
        {
            await LiesHerzschlagAsync(strom);
        }

        await WiderrufeAsync("factory");

        var rest = await LiesBisZumEndeAsync(mitFactory);
        Assert.That(rest.Select(teil => teil.Art), Is.All.EqualTo(Herzschlag));
        Assert.That(rest.Count, Is.LessThanOrEqualTo(1), "factory endet, obwohl „zweit“ von mi gilt");
        await LiesHerzschlagAsync(mitZweit);
        await LiesHerzschlagAsync(mitZweit);

        var abmeldung = await Instanz.SendeAsync(new Apianfrage(HttpMethod.Delete, "/api/sitzung", Cookie: mi));
        Assert.That(abmeldung.Status, Is.EqualTo(204));
        var restCookie = await LiesBisZumEndeAsync(mitCookie);
        Assert.That(restCookie.Select(teil => teil.Art), Is.All.EqualTo(Herzschlag));
        await LiesHerzschlagAsync(mitZweit);
    }

    // J1 (K8): das Öffnen vermerkt die Nutzung, der Herzschlag nie. Der Beweis ist der Mechanismus: nach dem Öffnen wird der Vermerk
    // auf einen alten Wert zurückgesetzt; vermerkte ein Herzschlag, stünde danach wieder die laufende Minute dort.
    public async Task DannVermerktNurDasOeffnenDieNutzungAsync()
    {
        Assert.That(await LiesNutzungAsync("factory"), Is.Null, "Ausgang: nie benutzt");
        using var strom = await OeffneStromAsync(Factory, null);
        var vermerkt = await LiesNutzungAsync("factory");
        Assert.That(vermerkt, Is.Not.Null, "das Öffnen vermerkt");
        Assert.That(vermerkt!.Value.Second, Is.Zero, "auf die Minute abgeschnitten");
        Assert.That(vermerkt.Value, Is.GreaterThan(DateTimeOffset.UtcNow.AddMinutes(-5)));

        var alt = new DateTimeOffset(2020, 1, 1, 0, 0, 0, TimeSpan.Zero);
        await SetzeNutzungAsync("factory", alt);
        for (var takt = 0; takt < 3; takt++)
        {
            await LiesHerzschlagAsync(strom);
        }

        Assert.That(await LiesNutzungAsync("factory"), Is.EqualTo(alt), "drei Herzschläge vermerken nichts");
        Assert.That((await RufeAsync("GET", "/api/wer", Factory)).Status, Is.EqualTo(200));
        Assert.That(await LiesNutzungAsync("factory"), Is.GreaterThan(alt), "Positivkontrolle: ein Aufruf vermerkt wieder");
    }
}
