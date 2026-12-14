using System.Text;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Agenten;
using KanbanE.AcceptanceTests.Testumgebung;

namespace KanbanE.AcceptanceTests.Testfaelle.Reservierung;

// Angriffsmatrix I0037 (L2: das echte Programm): Form des Kopfes (A), Fremd freigeben (B), Sicht vor Recht vor Kopf (C), Zeit von außen (E12), Protokoll (F),
// Körper und Übertragung (G), Methode und Pfad (H). Jede Zeile prüft Zeile, Historie, Version, „unverändert“ in der Datenbank; die Positivkontrolle K1 läuft
// im selben Lauf. Besitz ist das Paar (Benutzer, Kennung): „factory“ gehört mi, „admin“ dem Superadmin.
[TestFixture]
[Category("Akzeptanz")]
public sealed class ReservierungAngriffsmatrixApiTests
{
    private const string Marke = "zqx7marke";

    [Test]
    public async Task A_Formen_des_Instanzkopfs_Kontrolle_Grenzen_Zeichen_und_Mehrfachkoepfe()
    {
        await using var fall = await AlsAgent.GegebenAsync();

        var kontrolle = await fall.ReserviereAsync(await fall.NeueAufgabeAsync(), fall.Factory, "entw", "lauf-7");
        Assert.That(kontrolle.Status, Is.EqualTo(200), "K1/A1 Kontrolle");
        foreach (var laenge in new[] { 1, 64 })
        {
            var aufgabe = await fall.NeueAufgabeAsync();
            var antwort = await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", new string('a', laenge));
            Assert.That(antwort.Status, Is.EqualTo(200), $"A4 Länge {laenge}");
            Assert.That(await fall.LiesTextAsync($"SELECT Instanz FROM dbo.AufgabeReservierung WHERE AufgabeId = '{aufgabe}'"), Is.EqualTo(new string('a', laenge)));
        }

        var frei = await fall.NeueAufgabeAsync();
        var stand = await fall.LiesStandAsync(frei);
        AlsAgent.PruefeAbgewiesen(await fall.ReserviereAsync(frei, fall.Factory, "entw"), 400, "instanz.fehlt", "A2");
        foreach (var (name, werte) in new (string, string[])[]
        {
            ("A3 leer", [""]), ("A4 65", [new string('a', 65)]), ("A4 9000", [new string('a', 9000)]), ("A5 zweimal gleich", ["lauf-7", "lauf-7"]),
            ("A6 erste leer", ["", "lauf-7"]), ("A7 Komma", ["lauf-7, lauf-8"]), ("A8 Leerzeichen", ["lauf 7"]), ("A8 Tab", ["lauf\t7"]),
            ("A12 Prozent", ["lauf%2D7"]), ("A10 Punkt", ["lauf+7"]), ("A10 Doppelpunkt", ["lauf:7"])
        })
        {
            var antwort = await fall.ReserviereAsync(frei, fall.Factory, "entw", werte);
            AlsAgent.PruefeAbgewiesen(antwort, 400, "instanz.ungueltig", name);
        }

        // HttpClient fasst zwei Werte desselben Kopfes zu einer Zeile mit Komma zusammen: zwei echte Kopfzeilen gehen nur roh.
        foreach (var methode in new[] { "POST", "DELETE" })
        {
            foreach (var zweiteZeile in new[] { "X-KanbanE-Instanz: lauf-7", "X-KanbanE-Instanz: lauf-8", "x-kanbane-instanz: lauf-7" })
            {
                var (status, inhalt) = await fall.RohAsync(methode, frei, fall.Factory, null, null, "X-KanbanE-Instanz: lauf-7", zweiteZeile, "X-KanbanE-Wer: entw");
                Assert.That((status, inhalt), Is.EqualTo((400, "{\"fehler\":\"instanz.ungueltig\"}")), $"{methode} zwei Kopfzeilen {zweiteZeile}");
            }
        }

        Assert.That(await fall.LiesStandAsync(frei), Is.EqualTo(stand), "unverändert");
    }

    [Test]
    public async Task A10_nicht_ASCII_Zeichen_und_Aehnliche_werden_nie_mit_200_und_nie_mit_500_beantwortet()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var frei = await fall.NeueAufgabeAsync();
        var stand = await fall.LiesStandAsync(frei);

        foreach (var wert in new[] { "lаuf-7", "lauf-７", "lauf-٣", "ſauf-7", "lauf-K", "ıauf-7", "läuft", "lauf-7​" })
        {
            var (status, inhalt) = await fall.RohAsync("POST", frei, fall.Factory, null, null, $"X-KanbanE-Instanz: {wert}", "X-KanbanE-Wer: entw");
            Assert.That(status, Is.EqualTo(400), wert);
            Assert.That(inhalt, Is.EqualTo("{\"fehler\":\"instanz.ungueltig\"}"), wert);
        }

        Assert.That(await fall.LiesStandAsync(frei), Is.EqualTo(stand));
    }

    [Test]
    public async Task A9_A13_A14_A16_Rand_Kopfname_andere_Stellen_und_Einschmuggeln()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = await fall.NeueAufgabeAsync();

        var kleingeschrieben = await fall.RohAsync("POST", aufgabe, fall.Factory, null, null, "x-kanbane-instanz: lauf-7", "X-KanbanE-Wer: entw");
        Assert.That(kleingeschrieben.Status, Is.EqualTo(200), "A13 Kopfname ohne Groß/Klein");
        foreach (var kopf in new[] { "X-KanbanE-Instance: lauf-7", "X-KanbanE-Instanz-: lauf-7" })
        {
            var anderer = await fall.NeueAufgabeAsync();
            var (status, inhalt) = await fall.RohAsync("POST", anderer, fall.Factory, null, null, kopf, "X-KanbanE-Wer: entw");
            Assert.That((status, inhalt), Is.EqualTo((400, "{\"fehler\":\"instanz.fehlt\"}")), kopf);
        }

        var ohneKopf = await fall.NeueAufgabeAsync();
        var anfrage = await fall.Keys.RufeAsync("POST", fall.ReservierungsPfad(ohneKopf) + "?instanz=lauf-7", fall.Factory, zusatzkoepfe: AlsAgent.Koepfe("entw"));
        AlsAgent.PruefeAbgewiesen(anfrage, 400, "instanz.fehlt", "A14 Query");
        var mitCookie = await fall.RohAsync("POST", ohneKopf, fall.Factory, "instanz=lauf-7", null, "X-KanbanE-Wer: entw");
        Assert.That((mitCookie.Status, mitCookie.Inhalt), Is.EqualTo((400, "{\"fehler\":\"instanz.fehlt\"}")), "A14 Cookie");
        var mitKoerper = await fall.Keys.RufeAsync("POST", fall.ReservierungsPfad(ohneKopf), fall.Factory, inhalt: "{\"instanz\":\"lauf-7\"}",
            zusatzkoepfe: AlsAgent.Koepfe("entw"));
        AlsAgent.PruefeAbgewiesen(mitKoerper, 400, "anfrage.ungueltig", "A14 Körper");
        Assert.That(await fall.ZeilenAsync(ohneKopf), Is.Zero);

        var schmuggel = await fall.RohAsync("POST", ohneKopf, fall.Factory, null, null, "X-KanbanE-Instanz: lauf-7\nX-KanbanE-Instanz: lauf-8", "X-KanbanE-Wer: entw");
        Assert.That(schmuggel.Status, Is.EqualTo(400), "A16 zwei Köpfe");
        Assert.That(await fall.ZeilenAsync(ohneKopf), Is.Zero);
    }

    [Test]
    public async Task A11_Gross_Klein_sind_verschiedene_Instanzen_beim_Reservieren_und_beim_Freigeben()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = await fall.NeueAufgabeAsync();
        Assert.That((await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7")).Status, Is.EqualTo(200));
        var stand = await fall.LiesStandAsync(aufgabe);

        foreach (var abweichend in new[] { "Lauf-7", "LAUF-7" })
        {
            AlsAgent.PruefeAbgewiesen(await fall.ReserviereAsync(aufgabe, fall.Factory, "alt", abweichend), 409, "reservierung.vergeben", $"POST {abweichend}");
            AlsAgent.PruefeAbgewiesen(await fall.GibFreiAsync(aufgabe, fall.Factory, "alt", abweichend), 409, "reservierung.vergeben", $"DELETE {abweichend}");
        }

        Assert.That(await fall.LiesStandAsync(aufgabe), Is.EqualTo(stand), "unverändert");
    }

    [Test]
    public async Task A17_Die_Formpruefung_haengt_nie_von_Sicht_oder_Recht_ab_und_steht_hinter_der_Anmeldung()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var sichtbar = await fall.NeueAufgabeAsync();
        var unsichtbar = fall.Keys.FremdesBoard.Aufgabe;
        var unbekannt = Guid.NewGuid();

        var antworten = new List<string>();
        foreach (var aufgabe in new[] { sichtbar, unsichtbar, unbekannt })
        {
            var antwort = await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf 7");
            Assert.That(antwort.Status, Is.EqualTo(400));
            antworten.Add(antwort.Inhalt);
        }

        Assert.That(antworten.Distinct().Count(), Is.EqualTo(1), "byte-gleich für sichtbar, unsichtbar und unbekannt");
        Assert.That(antworten[0], Does.Not.Contain("lauf"), "kein Echo des Wertes");
        AlsAgent.PruefeAbgewiesen(await fall.ReserviereAsync(sichtbar, null, null, "lauf 7"), 401, "anmeldung.erforderlich", "A0 mit ungültigem Kopf");
    }

    [Test]
    public async Task B_Fremd_freigeben_Besitz_ist_das_Paar_und_die_Art_kommt_aus_der_handelnden_Person()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = await fall.NeueAufgabeAsync();
        var mi = await fall.SitzungVonMiAsync();
        await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");

        AlsAgent.PruefeAbgewiesen(await fall.GibFreiAsync(aufgabe, fall.Factory, "entw", "lauf-9"), 409, "reservierung.vergeben", "B2 andere Kennung");
        AlsAgent.PruefeAbgewiesen(await fall.GibFreiAsync(aufgabe, fall.Keys.Admin, "pk", "lauf-7"), 409, "reservierung.vergeben", "B3 gleiche Kennung, anderer Benutzer");
        AlsAgent.PruefeAbgewiesen(await fall.GibFreiAsync(aufgabe, fall.Keys.Admin, "pk", "lauf-9"), 409, "reservierung.vergeben", "B4 andere Kennung");
        AlsAgent.PruefeAbgewiesen(await fall.GibFreiAsync(aufgabe, fall.Keys.Admin, "pk"), 409, "reservierung.vergeben", "B4 ohne Kopf");
        AlsAgent.PruefeAbgewiesen(await fall.ReserviereAsync(aufgabe, fall.Keys.Admin, "pk", "lauf-7"), 409, "reservierung.vergeben", "B5 POST gleiche Kennung");
        AlsAgent.PruefeAbgewiesen(await fall.ReserviereAsync(aufgabe, fall.Keys.Admin, "pk", "lauf-9"), 409, "reservierung.vergeben", "B5 POST andere Kennung");
        AlsAgent.PruefeAbgewiesen(await fall.GibFreiAsync(aufgabe, fall.Factory, "entw", "lauf-7", "lauf-7"), 400, "instanz.ungueltig", "doppelter Kopf");
        AlsAgent.PruefeAbgewiesen(await fall.GibFreiAsync(aufgabe, fall.Factory, "alt", "lauf-9"), 409, "reservierung.vergeben", "B7 Key von mi mit Agent alt: die Art kommt aus alt");
        Assert.That(await fall.ZeilenAsync(aufgabe), Is.EqualTo(1));
        Assert.That(await fall.HistorieAsync(aufgabe, "aufgabe.freigegeben"), Is.Zero);
        AlsAgent.PruefeAbgewiesen(await fall.GibFreiAsync(aufgabe, fall.Keys.Admin, "mi", "lauf-9"), 403, "wer.keine-vertretung", "B9 kein anderer Mensch");

        var alsMenschMitWer = await fall.GibFreiAsync(aufgabe, fall.Factory, "mi", "lauf-9");
        Assert.That(alsMenschMitWer.Status, Is.EqualTo(204), "B8 eigene Person, Art Mensch");
        await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");
        var ohneWer = await fall.GibFreiAsync(aufgabe, fall.Factory, null, "lauf-9");
        Assert.That(ohneWer.Status, Is.EqualTo(204), "B6 Key eines Menschen ohne Wer gilt als dieser Mensch");
        await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");
        Assert.That((await fall.GibFreiAlsMenschAsync(aufgabe, mi)).Status, Is.EqualTo(204), "B11 Mensch in Sitzung ohne Kopf");
        var person = await fall.LiesTextAsync($"SELECT TOP 1 p.Kuerzel FROM dbo.AufgabeEreignis e JOIN dbo.Person p ON p.Id = e.PersonId WHERE e.AufgabeId = '{aufgabe}' AND e.Art = N'aufgabe.freigegeben' ORDER BY e.Nr DESC");
        Assert.That(person, Is.EqualTo("mi"), "die Historie nennt die handelnde Person");
        await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");
        AlsAgent.PruefeAbgewiesen(await fall.GibFreiAsync(aufgabe, fall.Keys.Admin, "pk", "lauf-7"), 409, "reservierung.vergeben", "Superadmin-Key mit Agent löst nie fremd");
        Assert.That((await fall.GibFreiAsync(aufgabe, fall.Keys.Admin, null)).Status, Is.EqualTo(204), "B12 Superadmin ohne Recht auf der Aufgabe, über den Durchgriff");
    }

    [Test]
    public async Task B1_B15_B16_B20_Zweimal_freigeben_ohne_Schloss_Sicht_vor_nichts_und_Koerper_vor_Sicht()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = await fall.NeueAufgabeAsync();
        var unsichtbar = fall.Keys.FremdesBoard.Aufgabe;
        await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");

        Assert.That((await fall.GibFreiAsync(aufgabe, fall.Factory, "entw", "lauf-7")).Status, Is.EqualTo(204));
        Assert.That((await fall.GibFreiAsync(aufgabe, fall.Factory, "entw", "lauf-7")).Status, Is.EqualTo(204), "B1 zweiter Aufruf");
        Assert.That(await fall.HistorieAsync(aufgabe, "aufgabe.freigegeben"), Is.EqualTo(1), "genau eine Historienzeile");

        var abgelaufen = await fall.NeueAufgabeAsync();
        await fall.ReserviereAsync(abgelaufen, fall.Factory, "entw", "lauf-7");
        await fall.SetzeBeginnVorStundenAsync(abgelaufen, 25);
        var stand = await fall.LiesStandAsync(abgelaufen);
        Assert.That((await fall.GibFreiAlsMenschAsync(abgelaufen, await fall.SitzungVonMiAsync())).Status, Is.EqualTo(204), "B15 abgelaufen");
        Assert.That(await fall.LiesStandAsync(abgelaufen), Is.EqualTo(stand), "B15 unverändert, die Zeile bleibt liegen");

        var antwortSichtbar = await fall.GibFreiAsync(unsichtbar, fall.Factory, "entw");
        AlsAgent.PruefeAbgewiesen(antwortSichtbar, 404, "aufgabe.nicht-gefunden", "B16 unsichtbar");
        foreach (var ziel in new[] { aufgabe, unsichtbar, Guid.NewGuid() })
        {
            var mitKoerper = await fall.Keys.RufeAsync("DELETE", fall.ReservierungsPfad(ziel), fall.Factory, inhalt: "x", typ: "text/plain", zusatzkoepfe: AlsAgent.Koepfe("entw"));
            AlsAgent.PruefeAbgewiesen(mitKoerper, 400, "anfrage.ungueltig", "B20 Körper vor Sicht");
        }
    }

    [Test]
    public async Task C_Raster_Sicht_vor_Recht_vor_Kopf_fehlt_fuer_Sitzung_und_Key()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var mi = await fall.SitzungVonMiAsync();
        var sichtbar = await fall.NeueAufgabeAsync();
        var unsichtbar = fall.Keys.FremdesBoard.Aufgabe;
        var unbekannt = Guid.NewGuid();

        foreach (var (name, bearer, cookie) in new (string, string?, string?)[] { ("Key mi", fall.Factory, null), ("Sitzung mi", null, mi) })
        {
            var unsichtbarOhneKopf = await fall.Keys.RufeAsync("POST", fall.ReservierungsPfad(unsichtbar), bearer, cookie);
            var unbekanntOhneKopf = await fall.Keys.RufeAsync("POST", fall.ReservierungsPfad(unbekannt), bearer, cookie);
            AlsAgent.PruefeAbgewiesen(unsichtbarOhneKopf, 404, "aufgabe.nicht-gefunden", $"{name} unsichtbar ohne Kopf");
            Assert.That(unbekanntOhneKopf.Inhalt, Is.EqualTo(unsichtbarOhneKopf.Inhalt), $"{name}: unbekannt gleicht unsichtbar");
            Assert.That(unbekanntOhneKopf.Status, Is.EqualTo(404));
            var mitKopf = await fall.Keys.RufeAsync("POST", fall.ReservierungsPfad(unsichtbar), bearer, cookie, zusatzkoepfe: AlsAgent.Koepfe(null, "lauf-7"));
            Assert.That((mitKopf.Status, mitKopf.Inhalt), Is.EqualTo((404, unsichtbarOhneKopf.Inhalt)), $"{name} unsichtbar mit Kopf");
            var sichtbarOhneKopf = await fall.Keys.RufeAsync("POST", fall.ReservierungsPfad(sichtbar), bearer, cookie);
            AlsAgent.PruefeAbgewiesen(sichtbarOhneKopf, 400, "instanz.fehlt", $"{name} sichtbar ohne Kopf");
        }

        Assert.That(await fall.ZeilenAsync(sichtbar), Is.Zero);
        foreach (var guid in new[] { "abc", "", new string('a', 37), "%27%20OR%201%3D1--", "%00", new string('a', 5000), "00000000-0000-0000-0000-00000000000g" })
        {
            var antwort = await fall.Keys.RufeAsync("POST", $"/api/aufgaben/{guid}/reservierung", fall.Factory, zusatzkoepfe: AlsAgent.Koepfe("entw", "lauf 7"));
            Assert.That(antwort.Status, Is.AnyOf(400, 404), $"C10 {guid[..Math.Min(8, guid.Length)]}");
            Assert.That(antwort.Status, Is.Not.EqualTo(500));
        }

        var kennungsform = await fall.Keys.RufeAsync("POST", "/api/aufgaben/abc/reservierung", fall.Factory, zusatzkoepfe: AlsAgent.Koepfe("entw", "lauf 7"));
        AlsAgent.PruefeAbgewiesen(kennungsform, 400, "aufgabe.ungueltig", "C10 Kennung vor Kopf");
        var grossKennung = await fall.Keys.RufeAsync("POST", $"/api/aufgaben/{unbekannt.ToString().ToUpperInvariant()}/reservierung", fall.Factory,
            zusatzkoepfe: AlsAgent.Koepfe("entw", "lauf-7"));
        Assert.That(grossKennung.Status, Is.EqualTo(404), "C3 Großschreibung ist dieselbe Kennung wie unbekannt");
    }

    [Test]
    public async Task E12_Zeit_von_aussen_hat_keine_Wirkung_auf_die_Frist()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = await fall.NeueAufgabeAsync();
        await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");
        var zukunft = DateTimeOffset.UtcNow.AddDays(3).ToString("R");

        foreach (var kopf in new[] { $"Date: {zukunft}", $"X-KanbanE-Jetzt: {zukunft}", "X-Forwarded-For: 10.0.0.1", "X-Forwarded-Proto: http", "Forwarded: for=10.0.0.1" })
        {
            var antwort = await fall.RohAsync("POST", aufgabe, fall.Keys.Admin, null, null, kopf, "X-KanbanE-Wer: pk", "X-KanbanE-Instanz: lauf-8");
            Assert.That(antwort.Status, Is.EqualTo(409), kopf);
        }

        var mitQuery = await fall.Keys.RufeAsync("POST", fall.ReservierungsPfad(aufgabe) + $"?jetzt={Uri.EscapeDataString(zukunft)}", fall.Keys.Admin,
            zusatzkoepfe: AlsAgent.Koepfe("pk", "lauf-8"));
        Assert.That(mitQuery.Status, Is.EqualTo(409), "?jetzt= wirkt nicht");
        Assert.That(await fall.ZeilenAsync(aufgabe), Is.EqualTo(1));
    }

    [Test]
    public async Task F_Protokoll_nennt_die_Kennung_nie_auch_nicht_in_Abweisungen_und_die_Leseantwort_hat_nur_die_vier_Felder()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = await fall.NeueAufgabeAsync();
        var unsichtbar = fall.Keys.FremdesBoard.Aufgabe;
        var gueltig = Marke + "-lauf";

        Assert.That((await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", gueltig)).Status, Is.EqualTo(200));
        Assert.That((await fall.ReserviereAsync(aufgabe, fall.Factory, "alt", gueltig)).Status, Is.EqualTo(200), "verlängert");
        Assert.That((await fall.ReserviereAsync(aufgabe, fall.Keys.Admin, "pk", gueltig)).Status, Is.EqualTo(409));
        Assert.That((await fall.GibFreiAsync(aufgabe, fall.Keys.Admin, "pk", gueltig)).Status, Is.EqualTo(409));
        Assert.That((await fall.ReserviereAsync(unsichtbar, fall.Factory, "entw", gueltig)).Status, Is.EqualTo(404));
        Assert.That((await fall.GibFreiAsync(aufgabe, fall.Factory, "entw", gueltig)).Status, Is.EqualTo(204));
        Assert.That((await fall.GibFreiAsync(aufgabe, fall.Factory, "entw", gueltig)).Status, Is.EqualTo(204), "ohne Schloss");
        foreach (var ungueltig in new[] { Marke + " lauf", Marke + "%0d%0aaufgabe.reserviert ergebnis=neu", Marke + "{AufgabeId}", Marke + "\",\"ergebnis\":\"neu", Marke + new string('x', 9000) })
        {
            var antwort = await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", ungueltig);
            AlsAgent.PruefeAbgewiesen(antwort, 400, "instanz.ungueltig", "F2");
        }

        var konsole = fall.Keys.Instanz.Konsolenausgabe();
        var datei = fall.Keys.Instanz.Dateiprotokoll();
        Assert.That(konsole, Has.None.Contains(Marke).IgnoreCase, "Konsole");
        Assert.That(datei.Select(zeile => zeile.Roh), Has.None.Contains(Marke).IgnoreCase, "Protokolldatei");
        var reserviert = fall.Keys.Instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "aufgabe.reserviert").ToList();
        Assert.That(reserviert, Has.Count.EqualTo(2), "Positivkontrolle: die Zeilen sind da");
        Assert.That(reserviert.Select(zeile => zeile.Zahl("instanzlaenge")), Is.All.EqualTo(gueltig.Length));
        var abgewiesen = fall.Keys.Instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "aufgabe.abgewiesen").Select(zeile => zeile.Text("grund")).ToList();
        Assert.That(abgewiesen, Has.Member("reservierung.vergeben").And.Member("instanz.ungueltig"));
    }

    [Test]
    public async Task F5_F3_Leseantwort_nennt_genau_die_vier_Felder_und_das_409_nennt_keinen_Inhaber()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = await fall.NeueAufgabeAsync();
        await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");

        foreach (var bearer in new[] { fall.Factory, fall.Keys.Admin })
        {
            var gelesen = await fall.LiesAufgabeAsync(aufgabe, bearer);
            var reservierung = gelesen.GetProperty("reservierung");
            Assert.That(reservierung.EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "person", "instanz", "beginn", "laeuftAb" }));
            Assert.That(reservierung.GetProperty("person").EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "kuerzel", "name" }));
            Assert.That(reservierung.GetRawText(), Does.Not.Contain("benutzer").IgnoreCase.And.Not.Contain("personId").IgnoreCase.And.Not.Contain("key").IgnoreCase);
        }

        var erstes = await fall.ReserviereAsync(aufgabe, fall.Keys.Admin, "pk", "lauf-8");
        var zweites = await fall.ReserviereAsync(aufgabe, fall.Keys.Admin, "zz", "lauf-9");
        Assert.That(erstes.Status, Is.EqualTo(409));
        Assert.That(erstes.Inhalt, Is.EqualTo("{\"fehler\":\"reservierung.vergeben\"}"));
        Assert.That(zweites.Status, Is.AnyOf(403, 409));
    }

    [Test]
    public async Task G_Koerper_und_Uebertragung_leer_gut_16_KiB_genau_400_darueber_413_und_chunked_ohne_Puffern()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = await fall.NeueAufgabeAsync();
        var kopf = new[] { "X-KanbanE-Wer: entw", "X-KanbanE-Instanz: lauf-7" };

        var leer = await fall.RohAsync("POST", aufgabe, fall.Factory, null, "", kopf);
        Assert.That(leer.Status, Is.EqualTo(200), "G1 Content-Length: 0");
        var chunkedLeer = await fall.RohAsync("POST", aufgabe, fall.Factory, null, "0\r\n\r\n", [.. kopf, "Transfer-Encoding: chunked"]);
        Assert.That(chunkedLeer.Status, Is.EqualTo(200), "G1 chunked 0");
        var einByte = await fall.RohAsync("POST", aufgabe, fall.Factory, null, "x", kopf);
        Assert.That((einByte.Status, einByte.Inhalt), Is.EqualTo((400, "{\"fehler\":\"anfrage.ungueltig\"}")), "G4");
        var grenze = await fall.RohAsync("POST", aufgabe, fall.Factory, null, new string('x', 16 * 1024), kopf);
        Assert.That(grenze.Status, Is.EqualTo(400), "G2 16384");
        var darueber = await fall.RohAsync("POST", aufgabe, fall.Factory, null, new string('x', 16 * 1024 + 1), kopf);
        Assert.That((darueber.Status, darueber.Inhalt), Is.EqualTo((413, "{\"fehler\":\"anfrage.zu-gross\"}")), "G2 16385");
        var stuecke = new StringBuilder();
        for (var index = 0; index < 256; index++)
        {
            stuecke.Append("1000\r\n").Append(new string('x', 4096)).Append("\r\n");
        }

        stuecke.Append("0\r\n\r\n");
        var chunked = await fall.RohAsync("POST", aufgabe, fall.Factory, null, stuecke.ToString(), [.. kopf, "Transfer-Encoding: chunked"]);
        Assert.That(chunked.Status, Is.EqualTo(413), "G3 chunked 1 MiB");
        var ohneAusweis = await fall.RohAsync("POST", aufgabe, null, null, new string('x', 100), "X-KanbanE-Instanz: lauf 7");
        Assert.That(ohneAusweis.Status, Is.EqualTo(401), "G7 ohne Konto zuerst 401");
        var vierteljahr = await fall.Keys.RufeAsync("DELETE", fall.ReservierungsPfad(aufgabe), fall.Factory, inhalt: "{}", zusatzkoepfe: AlsAgent.Koepfe("entw", "lauf-7"));
        AlsAgent.PruefeAbgewiesen(vierteljahr, 400, "anfrage.ungueltig", "G4 DELETE");
        Assert.That(await fall.ZeilenAsync(aufgabe), Is.EqualTo(1));
    }

    [Test]
    public async Task G11_Passwortpflicht_sperrt_beide_Wege_fuer_Key_und_der_Zustand_bleibt()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = await fall.NeueAufgabeAsync();
        var stand = await fall.LiesStandAsync(aufgabe);

        var post = await fall.Keys.RufeAsync("POST", fall.ReservierungsPfad(aufgabe), fall.Keys.Pflicht, zusatzkoepfe: AlsAgent.Koepfe(null, "lauf-7"));
        var delete = await fall.Keys.RufeAsync("DELETE", fall.ReservierungsPfad(aufgabe), fall.Keys.Pflicht, zusatzkoepfe: AlsAgent.Koepfe(null, "lauf-7"));

        Assert.That(post.Status, Is.EqualTo(403), post.Inhalt);
        Assert.That(delete.Status, Is.EqualTo(403), delete.Inhalt);
        Assert.That(await fall.LiesStandAsync(aufgabe), Is.EqualTo(stand));
    }

    [Test]
    public async Task H_Methoden_Pfadformen_und_Herkunft_kein_anderer_Weg_wirkt_und_nie_2xx_mit_Wirkung()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var aufgabe = await fall.NeueAufgabeAsync();
        var mi = await fall.SitzungVonMiAsync();
        await fall.ReserviereAsync(aufgabe, fall.Factory, "entw", "lauf-7");
        var stand = await fall.LiesStandAsync(aufgabe);

        foreach (var methode in new[] { "PUT", "PATCH", "OPTIONS" })
        {
            var antwort = await fall.Keys.RufeAsync(methode, fall.ReservierungsPfad(aufgabe), fall.Factory, zusatzkoepfe: AlsAgent.Koepfe("entw", "lauf-7"));
            Assert.That(antwort.Status, Is.AnyOf(404, 405, 401, 403), methode);
        }

        var get = await fall.Keys.RufeAsync("GET", fall.ReservierungsPfad(aufgabe), fall.Factory, zusatzkoepfe: AlsAgent.Koepfe("entw", "lauf-7"));
        // Direktweg #35 (ADR-0097) weist die Nummer ab; Director-Entscheidung 2026-12-15
        Assert.That(get.Status, Is.AnyOf(400, 404, 405));
        var ueberschrieben = await fall.Keys.RufeAsync("POST", fall.ReservierungsPfad(aufgabe), fall.Keys.Admin,
            zusatzkoepfe: [.. AlsAgent.Koepfe("pk", "lauf-8"), new KeyValuePair<string, string>("X-HTTP-Method-Override", "DELETE")]);
        Assert.That(ueberschrieben.Status, Is.EqualTo(409), "H2 POST bleibt POST");
        var ueberschriebenDelete = await fall.Keys.RufeAsync("DELETE", fall.ReservierungsPfad(aufgabe), fall.Keys.Admin,
            zusatzkoepfe: [.. AlsAgent.Koepfe("pk", "lauf-8"), new KeyValuePair<string, string>("X-HTTP-Method-Override", "POST")]);
        Assert.That(ueberschriebenDelete.Status, Is.EqualTo(409), "H2 DELETE bleibt DELETE");
        Assert.That(await fall.LiesStandAsync(aufgabe), Is.EqualTo(stand), "H1/H2 unverändert");

        var pfad = fall.ReservierungsPfad(aufgabe);
        foreach (var form in new[] { pfad + "/", pfad.Replace("/reservierung", "//reservierung"), pfad.Replace("reservierung", "Reservierung"), pfad + ".json",
            pfad.Replace("reservierung", "%72eservierung"), pfad + "%2F" })
        {
            var antwort = await fall.Keys.RufeAsync("DELETE", form, fall.Keys.Admin, zusatzkoepfe: AlsAgent.Koepfe("pk", "lauf-8"));
            Assert.That(antwort.Status, Is.Not.EqualTo(204).And.Not.EqualTo(500), form);
        }

        Assert.That(await fall.LiesStandAsync(aufgabe), Is.EqualTo(stand), "H3 unverändert");
        var fremdeHerkunft = await fall.Keys.RufeAsync("DELETE", fall.ReservierungsPfad(aufgabe), cookie: mi, herkunft: "https://fremd.example");
        Assert.That(fremdeHerkunft.Status, Is.EqualTo(403), "H5 Sitzung mit fremdem Origin");
        Assert.That(fremdeHerkunft.Inhalt, Does.Contain("herkunft.unzulaessig"));
        Assert.That(await fall.LiesStandAsync(aufgabe), Is.EqualTo(stand), "H5 unverändert");
        var cors = await fall.Keys.RufeRohAsync("OPTIONS", fall.ReservierungsPfad(aufgabe), null, "Origin: https://fremd.example", "Access-Control-Request-Method: DELETE");
        Assert.That(cors.Kopfzeilen.Any(zeile => zeile.StartsWith("access-control-allow", StringComparison.OrdinalIgnoreCase)), Is.False, "H6 kein CORS");
    }

    [Test]
    public async Task H3_Pfade_die_auf_eine_unsichtbare_Aufgabe_zielen_wirken_nie_und_antworten_nie_mit_2xx()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var sichtbar = await fall.NeueAufgabeAsync();
        var unsichtbar = fall.Keys.FremdesBoard.Aufgabe;
        var standUnsichtbar = await fall.LiesStandAsync(unsichtbar);
        var standSichtbar = await fall.LiesStandAsync(sichtbar);
        foreach (var methode in new[] { "POST", "DELETE" })
        {
            foreach (var pfad in new[]
            {
                $"/api/aufgaben/{sichtbar}/../{unsichtbar}/reservierung",
                $"/api/aufgaben/{sichtbar}%2f..%2f{unsichtbar}/reservierung",
                $"/api/aufgaben/{sichtbar}%252f..%252f{unsichtbar}/reservierung",
                $"/api/aufgaben/{sichtbar}/%2e%2e/{unsichtbar}/reservierung",
                $"/api/aufgaben/{unsichtbar}/reservierung/",
                $"/api/aufgaben//{unsichtbar}/reservierung",
                $"/api/aufgaben/{unsichtbar}%00/reservierung",
                $"/api/aufgaben/{sichtbar},{unsichtbar}/reservierung"
            })
            {
                var (status, _) = await fall.RohPfadAsync(methode, pfad, fall.Factory, "X-KanbanE-Instanz: lauf-7", "X-KanbanE-Wer: entw");
                Assert.That(status, Is.Not.InRange(200, 299).And.Not.EqualTo(500), $"{methode} {pfad}");
            }
        }

        Assert.That(await fall.LiesStandAsync(unsichtbar), Is.EqualTo(standUnsichtbar), "die unsichtbare Aufgabe bleibt unberührt");
        Assert.That(await fall.LiesStandAsync(sichtbar), Is.EqualTo(standSichtbar));
    }

    [Test]
    public async Task H8_Wegliste_nennt_beide_Wege_mit_Wirkung_Zugang_und_Kopfparameter_und_die_Groessen_halten_die_Grenzen()
    {
        await using var fall = await AlsAgent.GegebenAsync();

        var kurz = await fall.Keys.RufeAsync("GET", "/api/endpunkte", fall.Factory);
        var voll = await fall.Keys.RufeAsync("GET", "/api/endpunkte?format=voll", fall.Factory);
        var dokument = await fall.Keys.RufeAsync("GET", "/api/openapi.json", fall.Factory);

        Assert.That(kurz.Status, Is.EqualTo(200), kurz.Inhalt);
        using var kurzJson = JsonDocument.Parse(kurz.Inhalt);
        var meine = kurzJson.RootElement.GetProperty("endpunkte").EnumerateArray().Where(eintrag => eintrag.GetProperty("pfad").GetString() == "/api/aufgaben/{guid}/reservierung").ToList();
        Assert.That(meine.Select(eintrag => eintrag.GetProperty("methode").GetString()), Is.EquivalentTo(new[] { "POST", "DELETE" }));
        Assert.That(meine.Select(eintrag => eintrag.GetProperty("zugangsgrenze").GetString()), Is.All.EqualTo("auch-key"));
        Assert.That(meine.Select(eintrag => eintrag.GetProperty("wirkung").GetString()), Is.All.EqualTo("aufgabe/bearbeiten").Or.All.Not.Empty);
        using var vollJson = JsonDocument.Parse(voll.Inhalt);
        var meineVoll = vollJson.RootElement.GetProperty("endpunkte").EnumerateArray().Where(eintrag => eintrag.GetProperty("pfad").GetString() == "/api/aufgaben/{guid}/reservierung").ToList();
        TestContext.Out.WriteLine($"Messung Kurzform {kurz.Koerperbytes.Length} Byte, Vollform {voll.Koerperbytes.Length} Byte (Grenzen 24576 und 49152, Schwelle 22118); " +
            $"meine Einträge Kurz {string.Join(" + ", meine.Select(eintrag => eintrag.GetRawText().Length))} Byte, Voll {string.Join(" + ", meineVoll.Select(eintrag => eintrag.GetRawText().Length))} Byte");
        Assert.That(kurz.Koerperbytes.Length, Is.LessThanOrEqualTo(KanbanE.AcceptanceTests.Testsprache.Api.Endpunktgrenzen.Kurzformschwelle));
        Assert.That(voll.Koerperbytes.Length, Is.LessThanOrEqualTo(KanbanE.AcceptanceTests.Testsprache.Api.Endpunktgrenzen.Vollform));
        using var dokumentJson = JsonDocument.Parse(dokument.Inhalt);
        var post = dokumentJson.RootElement.GetProperty("paths").GetProperty("/api/aufgaben/{guid}/reservierung").GetProperty("post");
        var kopfparameter = post.GetProperty("parameters").EnumerateArray().Single(parameter => parameter.GetProperty("name").GetString() == "X-KanbanE-Instanz");
        Assert.That(kopfparameter.GetProperty("in").GetString(), Is.EqualTo("header"));
        Assert.That(kopfparameter.GetProperty("required").GetBoolean(), Is.True);
        var delete = dokumentJson.RootElement.GetProperty("paths").GetProperty("/api/aufgaben/{guid}/reservierung").GetProperty("delete");
        var deleteKopf = delete.GetProperty("parameters").EnumerateArray().Single(parameter => parameter.GetProperty("name").GetString() == "X-KanbanE-Instanz");
        var istPflicht = deleteKopf.TryGetProperty("required", out var pflicht) && pflicht.GetBoolean();
        Assert.That(istPflicht, Is.False, "beim DELETE ist der Kopf optional");
    }
}
