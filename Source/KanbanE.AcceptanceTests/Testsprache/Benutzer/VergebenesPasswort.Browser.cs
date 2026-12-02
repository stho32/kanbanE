using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Benutzer;

// Pflichtseite im Browser (Kriterien „Pflichtseite“ und „Eintritt und Austritt“, Angriffsmatrix I0017 K5–K10).
internal sealed partial class VergebenesPasswort
{
    private static string[] ErlaubteAnfragenUnterDerPflicht =>
        ["GET /api/instanz", "GET /api/wer", "POST /api/sitzung", "PUT /api/wer/passwort", "DELETE /api/sitzung"];

    public Task<Anmeldeseite> OeffneDieOberflaecheAsync(Darstellung? darstellung = null) => instanz.StarteAnmeldeseiteAsync(darstellung);

    public static async Task JbMeldetSichImBrowserAnAsync(Anmeldeseite seite, string adresse)
    {
        await seite.OeffneAsync("/" + adresse);
        await seite.MeldeAnAsync(Jb, Vergebenes);
    }

    public static void DannGingKeineAnfrageAnEinenGesperrtenWeg(Anmeldeseite seite)
    {
        var gesperrt = seite.ApiAnfragen.Where(anfrage => !ErlaubteAnfragenUnterDerPflicht.Contains(anfrage)).ToArray();
        Assert.That(gesperrt, Is.Empty, "Bis zum Wechsel ruft die Oberfläche keinen gesperrten Weg.");
        Assert.That(seite.ApiAnfragen, Does.Contain("GET /api/wer"), "Positivkontrolle: der Zähler sieht die Anfragen der Seite.");
    }

    public static void DannRiefDieOberflaecheGesperrteWege(Anmeldeseite seite)
    {
        Assert.That(seite.ApiAnfragen.Any(anfrage => !ErlaubteAnfragenUnterDerPflicht.Contains(anfrage)), Is.True,
            "Positivkontrolle: ohne Pflicht entstehen Anfragen an andere Wege.");
    }

    public async Task DannSiehtJbJedeAdresseAlsPflichtseiteAsync(Anmeldeseite seite)
    {
        await seite.NeuLadenAsync();
        await seite.PruefePflichtseiteAsync(Jb);
        Assert.That(new Uri(seite.Adresse).Fragment, Is.EqualTo("#/board/entwicklung"));
        foreach (var adresse in new[] { "#/konto/passwort", "#/", "#/benutzer", "#/gibt-es-nicht" })
        {
            await seite.OeffneAdresseOhneLadenAsync(adresse);
            await seite.PruefePflichtseiteAsync(Jb);
            Assert.That(new Uri(seite.Adresse).Fragment, Is.EqualTo(adresse == "#/" ? "#/" : adresse));
        }

        await seite.ZurueckAsync();
        await seite.PruefePflichtseiteAsync(Jb);
        await seite.OeffneAsync("/#/board/entwicklung");
        await seite.PruefePflichtseiteAsync(Jb);
        DannGingKeineAnfrageAnEinenGesperrtenWeg(seite);
        Assert.That(await PflichtVonAsync(Jb), Is.EqualTo(1));
    }

    public async Task DannFuehrtJederFehlerZuEinerMeldungAmFeldAsync(Anmeldeseite seite)
    {
        await seite.TippePflichtAsync("Startpasswort-2027", EigenesVonJb, EigenesVonJb);
        await seite.SendePflichtAsync();
        await seite.PruefePflichtfehlerAsync("bisheriges", "Das bisherige Passwort stimmt nicht.");
        await seite.PruefePflichteingabenAsync("Startpasswort-2027", EigenesVonJb, EigenesVonJb);

        var vorher = seite.Pflichtwechsel;
        await seite.LassePflichtwechselAntwortenAsync(Task.CompletedTask);
        foreach (var (neues, wiederholung, feld, meldung) in new[]
        {
            ("kurz-pw-011", "kurz-pw-011", "neues", "Verwende mindestens 12 Zeichen."),
            (new string('L', 129), new string('L', 129), "neues", "Verwende höchstens 128 Zeichen."),
            (EigenesVonJb, "jb-eigenes-passwort-4712", "wiederholung", "Die Wiederholung stimmt nicht mit dem neuen Passwort überein.")
        })
        {
            await seite.TippePflichtAsync(Vergebenes, neues, wiederholung);
            await seite.SendePflichtAsync();
            await seite.PruefePflichtfehlerAsync(feld, meldung);
            await seite.PruefePflichteingabenAsync(Vergebenes, neues, wiederholung);
        }

        Assert.That(seite.Pflichtwechsel, Is.EqualTo(vorher), "Lokale Fehler senden keine Anfrage.");
        await seite.HebeAbfangenDesWechselsAufAsync();
        await seite.TippePflichtAsync(Vergebenes, Vergebenes, Vergebenes);
        await seite.SendePflichtAsync();
        await seite.PruefePflichtfehlerAsync("neues", "Wähle ein anderes Passwort als das vergebene.");
        await seite.PruefePflichteingabenAsync(Vergebenes, Vergebenes, Vergebenes);
        Assert.That(await PflichtVonAsync(Jb), Is.EqualTo(1));
    }

    public async Task DannZeigenAusfaelleNichtGeklapptAsync(Anmeldeseite seite)
    {
        foreach (var (status, fehler, abbruch) in new (int?, string?, bool)[]
        {
            (503, "passwort.ueberlastet", false), (429, "passwort.warten", false), (null, null, true), (500, null, false)
        })
        {
            await seite.LassePflichtwechselAntwortenAsync(Task.CompletedTask, status, fehler, abbruch);
            await seite.TippePflichtAsync(Vergebenes, EigenesVonJb, EigenesVonJb);
            await seite.SendePflichtAsync();
            await seite.PruefePflichtausfallAsync();
            await seite.PruefePflichteingabenAsync(Vergebenes, EigenesVonJb, EigenesVonJb);
            await seite.HebeAbfangenDesWechselsAufAsync();
        }

        Assert.That(await PflichtVonAsync(Jb), Is.EqualTo(1));
    }

    public async Task DannSendetDoppeltesSendenGenauEinmalAsync(Anmeldeseite seite)
    {
        var freigabe = new TaskCompletionSource();
        var vorher = seite.Pflichtwechsel;
        await seite.LassePflichtwechselAntwortenAsync(freigabe.Task);
        await seite.TippePflichtAsync(Vergebenes, EigenesVonJb, EigenesVonJb);
        await seite.SendePflichtDoppeltAsync();
        await seite.PruefePflichtSendetAsync();
        Assert.That(seite.Pflichtwechsel - vorher, Is.EqualTo(1), "Doppelklick und doppeltes Enter senden genau eine Anfrage.");
        freigabe.SetResult();
        await seite.PruefeNachDemWechselAsync("#/board/entwicklung");
    }

    public async Task DannErscheintNachDemWechselDieGewaehlteAdresseAsync(Anmeldeseite seite)
    {
        await seite.PruefeNachDemWechselAsync("#/board/entwicklung");
        await seite.PruefeFokusAufBoardflaecheAsync();
        Assert.That(await PflichtVonAsync(Jb), Is.Zero);
        Assert.That(await seite.SpeicherinhaltAsync(), Does.Not.Contain(EigenesVonJb).And.Not.Contain(Vergebenes));
    }

    public async Task DannFuehrtAbmeldenAufDerPflichtseiteZurAnmeldungAsync(Anmeldeseite seite)
    {
        await seite.KlickePflichtAbmeldenAsync();
        Assert.That(await seite.ZustandAsync(), Is.EqualTo("abgemeldet"));
        await seite.MeldeAnAsync(Jb, Vergebenes);
        await seite.PruefePflichtseiteAsync(Jb);
    }

    public async Task DannZeigtDerZentraleHakenDiePflichtseiteAsync(Anmeldeseite seite, string adresse, string gesperrteAnfrage)
    {
        await seite.LasseWerOhnePflichtAntwortenAsync(Jb);
        await seite.OeffneAdresseOhneLadenAsync(adresse);
        seite.VergissApiAnfragen();
        await seite.NeuLadenAsync();
        await seite.PruefePflichtseiteAsync(Jb);
        Assert.That(seite.ApiAnfragen, Does.Contain(gesperrteAnfrage),
            "Positivkontrolle: die Oberfläche glaubte sich frei und rief einen gesperrten Weg.");
        Assert.That(await seite.ZustandAsync(), Is.EqualTo("passwortpflicht-eingabe"));
    }

    // Pflicht greift, während jb die Seite „Eigene API-Keys“ offen hat: das Anlegen läuft in die Sperre des Servers.
    public async Task DannFuehrtDasAnlegenEinesKeysUnterDerPflichtAufDiePflichtseiteAsync(Anmeldeseite seite)
    {
        await seite.OeffneAdresseOhneLadenAsync(Keymaske.Route);
        var keys = seite.Keys;
        await Microsoft.Playwright.Assertions.Expect(keys.Seite).ToBeVisibleAsync();
        await Microsoft.Playwright.Assertions.Expect(keys.NeuKnopf).ToBeVisibleAsync();
        await DieTestumgebungSetztDiePflichtOhneSitzungenZuLoeschenAsync(Jb);
        seite.VergissApiAnfragen();

        await keys.NeuKnopf.ClickAsync();
        await keys.Namensfeld.FillAsync("Pflichtprobe");
        await keys.AnlegenKnopf.ClickAsync();

        await seite.PruefePflichtseiteAsync(Jb);
        Assert.That(seite.ApiAnfragen, Does.Contain("POST /api/wer/keys"), "Positivkontrolle: die Oberfläche sendete das Anlegen.");
        await Microsoft.Playwright.Assertions.Expect(keys.Dialog).ToBeHiddenAsync();
        await Microsoft.Playwright.Assertions.Expect(keys.Seite).ToBeHiddenAsync();
    }

    public Task DieTestumgebungSetztDiePflichtOhneSitzungenZuLoeschenAsync(string anmeldename) =>
        ZaehleAsync($"UPDATE dbo.Benutzer SET MussPasswortAendern = 1 WHERE Anmeldename = N'{anmeldename}'; SELECT @@ROWCOUNT;");
}
