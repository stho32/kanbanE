using System.Globalization;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using Microsoft.Data.SqlClient;

namespace KanbanE.AcceptanceTests.Testsprache.Keys;

// R00107 K9–K12 (I0238, B1064): 401 byte-gleich über alle Gründe, Reihenfolge der Abweisungen, gemeinsame Plätze.
internal sealed partial class KeyAufrufe
{
    // K9, K10, A1, A3, A5, A6, B1: jede falsche Weise des Ausweises ist am Strom dieselbe 401 wie ohne Ausweis; kein Zustand ändert sich.
    public async Task DannAntwortetDerStromAufFalscheAusweiseImmerGleichMit401Async()
    {
        var mi = await MiAsync();
        var widerrufener = await LegeKeyUndWiderrufeAsync("alt");
        var geloeschter = await LegeKeyDesGeloeschtenAsync();
        var gueltig = Schluessel(Factory);
        var falsche = await FalscheAusweiseAsync();
        var zustand = await ZustandAsync();
        var referenz = await RufeAsync("GET", StromPfad);
        PruefeAusweis401(referenz, "ohne Ausweis");

        var faelle = falsche.Concat(
        [
            (widerrufener, null), (geloeschter, null), (widerrufener, mi), (geloeschter, mi), ("Bearer", mi)
        ]);
        foreach (var (bearer, cookie) in faelle)
        {
            var antwort = await RufeAsync("GET", StromPfad, bearer, cookie);
            PruefeAusweis401(antwort, $"{bearer} / {cookie}");
            PruefeGleich(antwort, referenz, $"{bearer} / {cookie}");
        }

        foreach (var anhang in new[] { $"&key={gueltig}", $"&access_token={gueltig}", $"&authorization=Bearer%20{gueltig}" })
        {
            PruefeGleich(await RufeAsync("GET", StromPfad + anhang), referenz, anhang[..8]);
        }

        PruefeGleich(await RufeAsync("GET", StromPfad, cookie: $"Authorization=Bearer {gueltig}"), referenz, "Cookie Authorization");
        PruefeGleich(await RufeAsync("GET", StromPfad, zusatzkoepfe: [new("X-Api-Key", gueltig)]), referenz, "X-Api-Key");

        foreach (var ohneBoard in new[] { "/api/ereignisse", "/api/ereignisse?board=a&board=b", "/api/ereignisse?board[]=a" })
        {
            PruefeGleich(await RufeAsync("GET", ohneBoard, ErfundenerKey), referenz, "erfundener Key vor 400: " + ohneBoard);
            ApiKeyApi.PruefeAbgewiesen(await RufeAsync("GET", ohneBoard, Factory), 400, "board.ungueltig");
        }

        PruefeGleich(await RufeAsync("GET", "/api/ereignisse?board=gibt-es-nicht", ErfundenerKey), referenz, "erfundener Key vor 404");
        ApiKeyApi.PruefeAbgewiesen(await RufeAsync("GET", "/api/ereignisse?board=gibt-es-nicht", Factory), 404, "board.nicht-gefunden");

        foreach (var (erster, zweiter) in new[] { (Factory, Factory), (Factory, ErfundenerKey), (ErfundenerKey, Factory), (Factory, Admin) })
        {
            var roh = await Instanz.SendeRohMitMethodeAsync("GET", StromPfad, [$"Authorization: {erster}", $"Authorization: {zweiter}"], null);
            Assert.That(roh.Status, Is.EqualTo(401), "zwei Authorization-Zeilen sind nie ein Ausweis");
            Assert.That(System.Text.Encoding.UTF8.GetString(roh.Koerper), Is.EqualTo(Ausweis401));
        }

        foreach (var methode in new[] { "POST", "PUT", "DELETE", "PATCH" })
        {
            var antwort = await RufeAsync(methode, StromPfad, Factory);
            Assert.That(antwort.Status, Is.Not.EqualTo(200), methode);
            Assert.That(antwort.Kopfzeilen, Has.None.StartWith("content-type: text/event-stream"), methode);
        }

        foreach (var abrufstelle in new[] { "same-site", "cross-site" })
        {
            var fremd = await RufeAsync("GET", StromPfad, Factory, zusatzkoepfe: [new("Sec-Fetch-Site", abrufstelle)]);
            ApiKeyApi.PruefeAbgewiesen(fremd, 403, "herkunft.unzulaessig");
        }

        var fremderOrigin = await RufeAsync("GET", StromPfad, Factory, herkunft: "https://boese.example");
        ApiKeyApi.PruefeAbgewiesen(fremderOrigin, 403, "herkunft.unzulaessig");

        Assert.That(await ZustandAsync(), Is.EqualTo(zustand), "keine Abweisung ändert Zustand (Key-Zeilen, Sitzungen, Rechte)");
    }

    // I1: der Takt ist nur beim Start setzbar. Eine Anfrage, die einen kürzeren Takt verlangt, ändert ihn nicht (Takt 30 s: in fünf Sekunden kommt nichts).
    public async Task DannLaesstSichDerTaktNichtVonAussenSetzenAsync()
    {
        foreach (var anhang in new[] { "&herzschlag=1", "&takt=1", "&herzschlag=1&takt=1" })
        {
            using var strom = await OeffneStromAsync(Factory, null, StromPfad + anhang);
            var lesung = strom.LiesNaechstenAsync();
            var erster = await Task.WhenAny(lesung, Task.Delay(TimeSpan.FromSeconds(5)));
            Assert.That(erster, Is.Not.SameAs(lesung), $"{anhang}: der Takt bleibt der des Starts");
            strom.Dispose();
            await lesung.ContinueWith(_ => { }, TaskScheduler.Default);
        }

        var endpunkte = await RufeAsync("GET", "/api/endpunkte");
        Assert.That(endpunkte.Inhalt, Does.Not.Contain("\"herzschlag\"").And.Not.Contain("\"takt\""), "die Endpunktliste kennt keinen Parameter für den Takt");
    }

    // K11, C1–C5: ein Key ohne Recht ist wie ein unbekanntes Board (404, dieselben Bytes), die Passwortpflicht kommt vor der Sichtbarkeit,
    // der Superadmin-Key sieht, was der Superadmin sieht.
    public async Task DannGiltAmStromDieReihenfolgeAusweisPasswortpflichtSichtbarkeitAsync()
    {
        var ohneRecht = await LegeBenutzerOhneRechtMitKeyAnAsync("kb");
        var unbekannt = await RufeAsync("GET", "/api/ereignisse?board=gibt-es-nicht", ohneRecht);
        ApiKeyApi.PruefeAbgewiesen(unbekannt, 404, "board.nicht-gefunden");
        Assert.That(unbekannt.Inhalt, Is.EqualTo(AufgabeAnlegen.NichtGefunden));
        PruefeGleich(await RufeAsync("GET", StromPfad, ohneRecht), unbekannt, "Key von kb ohne Recht auf Entwicklung");
        PruefeGleich(await RufeAsync("GET", "/api/ereignisse?board=personal", Factory), unbekannt, "factory ohne Recht auf Personal");
        PruefeGleich(await RufeAsync("GET", "/api/ereignisse?board=gibt-es-nicht", Factory), unbekannt, "factory, unbekanntes Board");
        PruefeGleich(await RufeAsync("GET", StromPfad, cookie: await AngemeldetAlsAsync("kb")), unbekannt, "Sitzung von kb");
        PruefeGleich(await RufeAsync("GET", "/api/ereignisse?board=personal", Factory, Superadmin), unbekannt, "B2: Cookie des Superadmin und Key von mi: nur die Rechte des Key");

        var pflichtEntwicklung = await RufeAsync("GET", StromPfad, Pflicht);
        ApiKeyApi.PruefeAbgewiesen(pflichtEntwicklung, 403, "passwort.wechsel-erforderlich");
        PruefeGleich(await RufeAsync("GET", "/api/ereignisse?board=gibt-es-nicht", Pflicht), pflichtEntwicklung, "Pflicht vor Sichtbarkeit");

        foreach (var slug in new[] { Personal, "entwicklung" })
        {
            using var mitAdmin = await OeffneStromAsync(Admin, null, $"/api/ereignisse?board={slug}");
            Assert.That(mitAdmin.IstOffen, Is.True, $"der Key des Superadmin öffnet {slug}");
        }

        ApiKeyApi.PruefeAbgewiesen(await RufeAsync("GET", "/api/ereignisse?board=gibt-es-nicht", Admin), 404, "board.nicht-gefunden");
    }

    // K12, G1, G2, G4: zehn Plätze je Benutzer gemeinsam für Sitzung und Key; nichts wird verdrängt; ein erfundener Key bekommt nie 503.
    public async Task DannTeilenKeyUndSitzungDieZehnPlaetzeAsync()
    {
        var mi = await MiAsync();
        var offene = new List<Stromoeffnung>();
        try
        {
            for (var nummer = 0; nummer < 9; nummer++)
            {
                offene.Add(await OeffneStromAsync(null, mi));
            }

            var keyStrom = await OeffneStromAsync(Factory, null);
            offene.Add(keyStrom);
            Assert.That(offene.Select(strom => strom.Status), Is.All.EqualTo(200), "9 + 1 = 10");

            using var elfterMitKey = await OeffneStromAsync(Factory, null);
            using var elfterMitSitzung = await OeffneStromAsync(null, mi);
            Assert.That((elfterMitKey.Status, elfterMitKey.Inhalt), Is.EqualTo((503, """{"fehler":"strom.zu-viele"}""")));
            Assert.That(elfterMitKey.Kopfzeilen, Does.Contain("retry-after: 2"));
            Assert.That((elfterMitSitzung.Status, elfterMitSitzung.Inhalt, OhneDatum(elfterMitSitzung.Kopfzeilen)),
                Is.EqualTo((elfterMitKey.Status, elfterMitKey.Inhalt, OhneDatum(elfterMitKey.Kopfzeilen))), "byte-gleich über beide Zugänge");
            PruefeAusweis401(await RufeAsync("GET", StromPfad, ErfundenerKey), "erfundener Key bei voller Belegung");

            await LiesHerzschlagAsync(keyStrom);
            await LiesHerzschlagAsync(offene[0]);
            await WiderrufeAsync("factory");
            await LiesBisZumEndeAsync(keyStrom);
            Assert.That(await _welt.HatDerServerStroemeBeendetAsync(1), Is.True);

            using var wieder = await OeffneStromAsync(null, mi);
            Assert.That(wieder.Status, Is.EqualTo(200), "9 + 1 = 10: der Platz des Key-Stroms ist frei");
        }
        finally
        {
            offene.ForEach(strom => strom.Dispose());
        }
    }
}
