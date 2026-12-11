using System.Text;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00049 K1–K3 über den API-Treiber gegen das echte Programm (B0572, B0576, B0577); Zeilen der Angriffsmatrix I0105 im Namen.
[TestFixture]
[Category("Akzeptanz")]
public sealed class KommentareUeberDieApiTests
{
    private const string Marke = "Marke-Kommentar-105";

    [Test]
    public async Task K1_M1_M2_M3_U4_Wenn_mi_und_der_Superadmin_kommentieren_dann_beide_in_Eingangsreihenfolge_Stand_bleibt_je_Board_je_Kommentar_eine_Meldung()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var antworten = new List<Apiantwort>();
        var beiEntwicklung = new List<Stromrahmen?>();
        var beiPersonal = new List<Stromrahmen?>();
        var bestandVorher = await fall.KommentarbestandVonAsync(fall.Rechnung);

        await fall.LiesStromAsync(mi, "entwicklung", async liesEntwicklung =>
        {
            await fall.LiesStromAsync(fall.Superadmin, "personal", async liesPersonal =>
            {
                antworten.Add(await fall.WennKommentiertWirdAsync(mi, fall.Rechnung, "Erster " + Marke));
                antworten.Add(await fall.WennKommentiertWirdAsync(fall.Superadmin, fall.Rechnung, "Zweiter **fett**"));
                for (var nummer = 0; nummer < 2; nummer++)
                {
                    beiEntwicklung.Add(await liesEntwicklung());
                    beiPersonal.Add(await liesPersonal());
                }
            });
        });

        var erster = AufgabeLesen.DannIstAngehaengt(antworten[0], "Erster " + Marke, "mi");
        Assert.That(erster.GetProperty("person").GetProperty("name").GetString(), Is.EqualTo("Mira Imhof"));
        AufgabeLesen.DannIstAngehaengt(antworten[1], "Zweiter **fett**", "sa");
        var seite = AufgabeLesen.DannIstDieSeite(await fall.WennKommentareGelesenWerdenAsync(mi, fall.Rechnung.ToString()));
        Assert.That((seite.Anzahl, seite.Texte, seite.Frueher), Is.EqualTo((2, new[] { "Erster " + Marke, "Zweiter **fett**" }, (string?)null)));
        Assert.That(await fall.KommentarbestandVonAsync(fall.Rechnung), Is.EqualTo(bestandVorher[..^1] + "2"), "Version und GeaendertAm bleiben (U4)");
        AufgabeLesen.DannIstGespeichert(await fall.WennBeschreibungGespeichertWirdAsync(mi, fall.Rechnung, "neu", 1), "neu", 2);
        var miId = await fall.BenutzerIdAsync("mi");
        Assert.That(await fall.KommentarzeilenVonAsync(fall.Rechnung), Does.Match($@"^Erster {Marke}\|{miId}\|\d+~Zweiter \*\*fett\*\*\|\d+\|\d+$"));
        foreach (var rahmen in beiEntwicklung.Concat(beiPersonal))
        {
            Assert.That(rahmen?.Art, Is.EqualTo("aufgabe.kommentiert"));
            using var daten = JsonDocument.Parse(rahmen!.Daten);
            Assert.That(AufgabeLesen.Felder(daten.RootElement), Is.EqualTo(new[] { "art", "aufgabe", "board", "id", "zeit" }));
            Assert.That(daten.RootElement.GetProperty("aufgabe").GetString(), Is.EqualTo(fall.Rechnung.ToString()));
            Assert.That(rahmen.Daten, Does.Not.Contain("Marke").And.Not.Contain("fett").And.Not.Contain("mi\""), "nur die Kennung (M2)");
        }
    }

    [Test]
    public async Task K2_C5_D1_D2_D3_D5_B8_Wenn_der_Koerper_leer_ungueltig_zu_lang_oder_mit_fremdem_Feld_kommt_dann_400_413_und_nichts_geschrieben()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var login = fall.Login.ToString();
        AufgabeLesen.DannIstAngehaengt(await fall.WennKommentiertWirdAsync(mi, fall.Login, "Erster"), "Erster", "mi");
        var bestand = await fall.KommentarbestandVonAsync(fall.Login);
        var zuLang = JsonSerializer.Serialize(new { text = new string('a', 20_001) });
        (string Koerper, string Code)[] abweisungen =
        [
            ("{\"text\":\"\"}", "kommentar.leer"), ("{\"text\":\"   \"}", "kommentar.leer"), ("{\"text\":\"\\n\\t \"}", "kommentar.leer"),
            ("{\"text\":\" \\u3000\"}", "kommentar.leer"), ("{\"text\":\"\\u200b\"}", "kommentar.leer"), ("{}", "kommentar.leer"),
            ("{\"text\":null}", "kommentar.leer"), ("{\"text\":5}", "kommentar.ungueltig"), ("{\"text\":true}", "kommentar.ungueltig"),
            ("{\"text\":[]}", "kommentar.ungueltig"), ("{\"text\":{}}", "kommentar.ungueltig"), ("{\"text\":\"a\\u0000\"}", "kommentar.ungueltig"),
            // Ersatzzeichen ohne Partner weist seit ADR-0052 die JSON-Tür vor jedem Feldzugriff als anfrage.ungueltig ab.
            ("{\"text\":\"\\ud83d\"}", "anfrage.ungueltig"), ("{\"text\":\"a\\ude00\"}", "anfrage.ungueltig"),
            ("{\"text\":\"\\ude00\\ud83d\"}", "anfrage.ungueltig"), (zuLang, "kommentar.zu-lang"),
            ("{\"text\":\"x\",\"zeitpunkt\":\"2026-01-01T00:00:00Z\"}", "anfrage.ungueltig")
        ];
        string[] fremdeFelder = ["person", "personId", "benutzerId", "kuerzel", "id", "aufgabe", "aufgabeId", "version", "nachgetragen"];

        foreach (var (koerper, code) in abweisungen)
        {
            AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohKommentiertWirdAsync(mi, login, koerper), 400, code);
        }

        foreach (var feld in fremdeFelder)
        {
            AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohKommentiertWirdAsync(mi, login, $"{{\"text\":\"x\",\"{feld}\":1}}"), 400, "anfrage.ungueltig");
        }

        var kopfZuGross = await fall.WennEinKommentarkoerperAngekuendigtWirdAsync(mi, fall.Login, 262_145);

        Assert.That(kopfZuGross, Does.StartWith("HTTP/1.1 413 "));
        Assert.That(await fall.KommentarbestandVonAsync(fall.Login), Is.EqualTo(bestand), "nichts geschrieben");
        var lachende = string.Concat(Enumerable.Repeat("\\ud83d\\ude00", 20_000));
        AufgabeLesen.DannIstAngehaengt(await fall.WennRohKommentiertWirdAsync(mi, login, $"{{\"text\":\"{lachende}\"}}"),
            string.Concat(Enumerable.Repeat("😀", 20_000)), "mi");
        AufgabeLesen.DannIstAngehaengt(await fall.WennKommentiertWirdAsync(mi, fall.Login, "."), ".", "mi");
        AufgabeLesen.DannIstAngehaengt(await fall.WennKommentiertWirdAsync(mi, fall.Login, "    code"), "    code", "mi");
        AufgabeLesen.DannIstAngehaengt(await fall.WennKommentiertWirdAsync(mi, fall.Login, "a\r\nb"), "a\nb", "mi");
        Assert.That(AufgabeLesen.DannIstDieSeite(await fall.WennKommentareGelesenWerdenAsync(mi, login)).Anzahl, Is.EqualTo(5));
    }

    [Test]
    public async Task K3_L1_B1_B2_A1_A3_Wenn_120_Kommentare_von_mi_jb_unsichtbar_unbekannt_ohne_Sitzung_und_fremd_gelesen_oder_kommentiert_werden()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        var login = fall.Login.ToString();
        await fall.GegebenDieKommentareAsync(fall.Login, "mi", "K", 120);
        await fall.GegebenDieKommentareAsync(fall.Gehalt, "superadmin", "Marke-T3-105 ", 3);

        var erste = AufgabeLesen.DannIstDieSeite(await fall.WennKommentareGelesenWerdenAsync(mi, login, "?limit=50"));
        var zweite = AufgabeLesen.DannIstDieSeite(await fall.WennKommentareGelesenWerdenAsync(jb, login, "?limit=50&frueher=" + erste.Frueher));
        var dritte = AufgabeLesen.DannIstDieSeite(await fall.WennKommentareGelesenWerdenAsync(mi, login, "?frueher=" + zweite.Frueher));

        Assert.That(erste.Texte, Is.EqualTo(AufgabeLesen.Nummerntexte("K", 71, 50)));
        Assert.That(zweite.Texte, Is.EqualTo(AufgabeLesen.Nummerntexte("K", 21, 50)));
        Assert.That(dritte.Texte, Is.EqualTo(AufgabeLesen.Nummerntexte("K", 1, 20)));
        Assert.That(new[] { erste.Anzahl, zweite.Anzahl, dritte.Anzahl }, Is.All.EqualTo(120));
        Assert.That(dritte.Frueher, Is.Null);
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennKommentiertWirdAsync(jb, fall.Login, Marke), 403, "recht.fehlt");
        var unsichtbar = new[]
        {
            await fall.WennKommentareGelesenWerdenAsync(mi, fall.Gehalt.ToString()),
            await fall.WennKommentiertWirdAsync(mi, fall.Gehalt, "x"),
            await fall.WennKommentareGelesenWerdenAsync(mi, fall.Gehalt.ToString().ToUpperInvariant(), "?limit=1"),
            await fall.WennKommentareGelesenWerdenAsync(mi, fall.Gehalt.ToString(), "?frueher=999999")
        };
        var unbekannt = Guid.NewGuid();
        var unbekannte = new[]
        {
            await fall.WennKommentareGelesenWerdenAsync(mi, unbekannt.ToString()),
            await fall.WennKommentiertWirdAsync(mi, unbekannt, "x"),
            await fall.WennKommentareGelesenWerdenAsync(mi, unbekannt.ToString(), "?limit=1"),
            await fall.WennKommentareGelesenWerdenAsync(mi, unbekannt.ToString(), "?frueher=999999")
        };
        for (var index = 0; index < unsichtbar.Length; index++)
        {
            AufgabeLesen.DannWurdeAbgewiesen(unsichtbar[index], 404, "aufgabe.nicht-gefunden");
            Assert.That(AufgabeLesen.VergleichbareKopfzeilen(unsichtbar[index]), Is.EqualTo(AufgabeLesen.VergleichbareKopfzeilen(unbekannte[index])));
            Assert.That(AufgabeLesen.Koerper(unsichtbar[index]), Is.EqualTo(AufgabeLesen.Koerper(unbekannte[index])));
        }

        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennKommentareGelesenWerdenAsync(null, login), 401, "anmeldung.erforderlich");
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennKommentiertWirdAsync(null, fall.Login, "x"), 401, "anmeldung.erforderlich");
        var fremd = await fall.WennRohKommentiertWirdAsync(mi, login, "{\"text\":\"x\"}", herkunft: "https://boese.example");
        Assert.That((fremd.Status, fremd.Inhalt), Is.EqualTo((403, "{\"fehler\":\"herkunft.unzulaessig\"}")));
        Assert.That(await fall.KommentarbestandVonAsync(fall.Login), Does.EndWith("|120"));
        var lesezeilen = await fall.KommentarzeilenImProtokollAsync(zeilen => zeilen.Count(zeile => zeile.Ereignis == "kommentare.gelesen") >= 3);
        var abfragen = lesezeilen.Where(zeile => zeile.Ereignis == "kommentare.gelesen" && zeile.Text("ergebnis") == "gelesen")
            .Select(zeile => zeile.Text("abfragen")).Distinct();
        Assert.That(abfragen.Count(), Is.EqualTo(1), "gleiche Zahl der Abfragen bei 50 und 20 Kommentaren (L5)");
    }

    [Test]
    public async Task M5_Wenn_ein_Kommentar_mit_Marke_ueber_jeden_Ausgang_kommt_dann_steht_er_nie_im_Protokoll_nur_Aufgabe_Id_und_Laenge()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        var login = fall.Login.ToString();
        var zwanzigtausend = string.Concat(Enumerable.Repeat("😀", 20_000 - Marke.Length)) + Marke;

        var angehaengt = await fall.WennKommentiertWirdAsync(mi, fall.Login, zwanzigtausend);
        await fall.WennKommentiertWirdAsync(mi, fall.Login, Marke + new string('a', 20_001));
        await fall.WennKommentiertWirdAsync(mi, fall.Login, Marke + "\u0000");
        await fall.WennKommentiertWirdAsync(jb, fall.Login, Marke);
        await fall.WennKommentiertWirdAsync(mi, fall.Gehalt, Marke);
        await fall.WennKommentiertWirdAsync(null, fall.Login, Marke);
        await fall.WennRohKommentiertWirdAsync(mi, login, JsonSerializer.Serialize(new { text = Marke }), "text/plain");

        AufgabeLesen.DannIstAngehaengt(angehaengt, zwanzigtausend, "mi");
        var id = JsonDocument.Parse(angehaengt.Inhalt).RootElement.GetProperty("id").GetInt64();
        var zeilen = await fall.KommentarzeilenImProtokollAsync(gelesen => gelesen.Count(zeile => zeile.Ereignis.StartsWith("kommentar.", StringComparison.Ordinal)) >= 6);
        var erfolg = zeilen.Single(zeile => zeile.Ereignis == "kommentar.angehaengt");
        Assert.That((erfolg.Text("aufgabeid"), erfolg.Text("kommentarid"), erfolg.Text("laenge")),
            Is.EqualTo((login, id.ToString(), "20000")));
        Assert.That(fall.GanzesProtokoll().Where(zeile => zeile.Contains(Marke[..8], StringComparison.Ordinal) || zeile.Contains("Kommentar-105", StringComparison.Ordinal)),
            Is.Empty, "nie der Text im Protokoll");
    }

    [Test]
    public async Task A2_A4_A5_A6_A8_C1_C2_C4_C6_Wenn_Ausweis_Reihenfolge_Methode_Inhaltstyp_Groesse_oder_Form_nicht_stimmen_dann_abgewiesen_ohne_zu_schreiben()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var login = fall.Login.ToString();
        var erster = AufgabeLesen.DannIstAngehaengt(await fall.WennKommentiertWirdAsync(mi, fall.Login, "Erster"), "Erster", "mi");
        var id = erster.GetProperty("id").GetInt64();
        var key = await fall.GegebenMiHatEinenKeyAsync();
        var pflicht = await fall.GegebenJbStehtUnterPasswortpflichtAsync();
        var bestand = await fall.KommentarbestandVonAsync(fall.Login);
        var einMiB = new string('a', 1024 * 1024);

        AufgabeLesen.DannAntwortetDerKeyWieDieSitzung(await fall.WennRohKommentiertWirdAsync(null, login, "{", autorisierung: key),
            await fall.WennRohKommentiertWirdAsync(mi, login, "{"), "I0031: kaputter Körper mit Key wie mit der Sitzung");
        AufgabeLesen.DannAntwortetDerKeyWieDieSitzung(await fall.WennKommentareGelesenWerdenAsync(null, login, autorisierung: key),
            await fall.WennKommentareGelesenWerdenAsync(mi, login), "I0031: Kommentare lesen mit Key wie mit der Sitzung");
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennKommentiertWirdAsync(pflicht, fall.Login, "x"), 403, "passwort.wechsel-erforderlich");
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohKommentiertWirdAsync(null, "abc", einMiB), 401, "anmeldung.erforderlich");
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohKommentiertWirdAsync(mi, "abc", einMiB), 400, "aufgabe.ungueltig");
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennKommentareGelesenWerdenAsync(mi, "abc"), 400, "aufgabe.ungueltig");
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohKommentiertWirdAsync(mi, fall.Gehalt.ToString(), "{\"text\":\"\"}"), 400, "kommentar.leer");
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohKommentiertWirdAsync(mi, Guid.NewGuid().ToString(), "{\"text\":\"\"}"), 400, "kommentar.leer");
        foreach (var inhaltstyp in new[] { "text/plain", "application/x-www-form-urlencoded", "application/json; charset=utf-16", "text/json" })
        {
            AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohKommentiertWirdAsync(mi, login, "{\"text\":\"x\"}", inhaltstyp), 415, "anfrage.kein-json");
        }

        foreach (var koerper in new[] { "[]", "\"x\"", "null", "", new string('[', 300), "{\"text\":\"x\",}", "{/* */\"text\":\"x\"}",
                     "{\"text\":\"a\",\"text\":\"b\"}", "{\"Text\":\"a\"}", "{\"TEXT\":\"a\"}", "{\"text \":\"a\"}", "{\"text\\u0000\":\"a\"}",
                     "{\"\\ud83d\":\"a\",\"text\":\"b\"}", "{\"te\\udc00xt\":\"a\"}" })
        {
            AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohKommentiertWirdAsync(mi, login, koerper), 400, "anfrage.ungueltig");
        }

        var methoden = new List<Rohantwort>();
        foreach (var ziel in new[] { KommentarApi.Weg(fall.Login), KommentarApi.Weg(fall.Login) + "/" + id })
        {
            foreach (var methode in new[] { "PUT", "PATCH", "DELETE" })
            {
                methoden.Add(await fall.WennDerKommentarwegRohGerufenWirdAsync(methode, mi, ziel, ["Content-Type: application/json"], "{\"text\":\"x\"}"));
            }
        }

        methoden.Add(await fall.WennDerKommentarwegRohGerufenWirdAsync("POST", mi, KommentarApi.Weg(fall.Login) + "/" + id, ["Content-Type: application/json"], "{\"text\":\"x\"}"));
        methoden.Add(await fall.WennDerKommentarwegRohGerufenWirdAsync("GET", mi, KommentarApi.Weg(fall.Login) + "/" + id));
        var ueberschrieben = new[]
        {
            await fall.WennDerKommentarwegRohGerufenWirdAsync("POST", mi, KommentarApi.Weg(fall.Login), ["Content-Type: application/json", "X-HTTP-Method-Override: DELETE"], "{}"),
            await fall.WennDerKommentarwegRohGerufenWirdAsync("POST", mi, KommentarApi.Weg(fall.Login), ["Content-Type: application/json", "X-Method-Override: PATCH"], "{}"),
            await fall.WennDerKommentarwegRohGerufenWirdAsync("POST", mi, KommentarApi.Weg(fall.Login) + "?_method=DELETE", ["Content-Type: application/json"], "{}")
        };
        var kopfZuGross = await fall.WennEinKommentarkoerperAngekuendigtWirdAsync(mi, fall.Login, 10 * 1024 * 1024);
        var chunkZuGross = await fall.WennEinUnendlicherKommentarChunkKommtAsync(mi, fall.Login, 1024 * 1024);

        Assert.That(methoden.Select(antwort => antwort.Status), Is.All.AnyOf(404, 405), "kein Weg ändert oder löscht (A6, US-2)");
        Assert.That(ueberschrieben.Select(antwort => (antwort.Status, AufgabeLesen.Text(antwort))), Is.All.EqualTo((400, "{\"fehler\":\"kommentar.leer\"}")),
            "ein Override macht aus POST kein Löschen");
        Assert.That(kopfZuGross, Does.StartWith("HTTP/1.1 413 "), "Content-Length über 256 KiB ohne Lesen (C1)");
        Assert.That(chunkZuGross, Does.StartWith("HTTP/1.1 413 "), "chunked 1 MiB (C2)");
        Assert.That(await fall.KommentarbestandVonAsync(fall.Login), Is.EqualTo(bestand), "nichts geschrieben");
        Assert.That(await fall.KommentarzeilenVonAsync(fall.Login), Does.StartWith("Erster|"), "„Erster“ byte-gleich (U1)");
    }

    [Test]
    public async Task L3_L4_L8_B9_Wenn_Cursor_Limit_oder_fremde_Parameter_und_Koepfe_kommen_dann_400_mit_Code_oder_ohne_Wirkung()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var login = fall.Login.ToString();
        await fall.GegebenDieKommentareAsync(fall.Login, "mi", "K", 3);
        string[] ungueltig =
        [
            "?frueher=0", "?frueher=-1", "?frueher=%2B5", "?frueher=%205", "?frueher=5%20", "?frueher=05", "?frueher=1e3", "?frueher=0x10",
            "?frueher=5.0", "?frueher=%D9%A5", "?frueher=%EF%BC%95", "?frueher=9223372036854775808", "?frueher=" + new string('9', 30),
            "?frueher=", "?frueher=5&frueher=7", "?frueher[]=5", "?limit=0", "?limit=201", "?limit=-1", "?limit=50.0", "?limit=5e1",
            "?limit=%2050", "?limit=%EF%BC%92%EF%BC%90%EF%BC%90", "?limit=", "?limit=1&limit=2", "?limit=999999999999", "?limit=x"
        ];

        foreach (var abfrage in ungueltig)
        {
            var antwort = await fall.WennKommentareGelesenWerdenAsync(mi, login, abfrage);
            Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((400, "{\"fehler\":\"anfrage.ungueltig\"}")), abfrage);
        }

        var ohne = AufgabeLesen.DannIstDieSeite(await fall.WennKommentareGelesenWerdenAsync(mi, login));
        var groesster = AufgabeLesen.DannIstDieSeite(await fall.WennKommentareGelesenWerdenAsync(mi, login, "?frueher=9223372036854775807"));
        var eins = AufgabeLesen.DannIstDieSeite(await fall.WennKommentareGelesenWerdenAsync(mi, login, "?limit=1"));
        var zweihundert = AufgabeLesen.DannIstDieSeite(await fall.WennKommentareGelesenWerdenAsync(mi, login, "?limit=200"));
        var fremde = AufgabeLesen.DannIstDieSeite(await fall.WennKommentareGelesenWerdenAsync(mi, login, $"?nach=5&aufgabe={fall.Gehalt}&sort=desc&_=123&board=personal&superadmin=true",
            zusatzkoepfe: [new("X-KanbanE-Wer", "sa"), new("X-Forwarded-User", "sa")]));

        Assert.That(ohne.Texte, Is.EqualTo(new[] { "K1", "K2", "K3" }));
        Assert.That(groesster.Texte, Is.EqualTo(ohne.Texte));
        Assert.That((eins.Texte, eins.Frueher is not null), Is.EqualTo((new[] { "K3" }, true)));
        Assert.That(zweihundert.Texte, Is.EqualTo(ohne.Texte));
        Assert.That(fremde.Texte, Is.EqualTo(ohne.Texte), "unbekannte Parameter und Köpfe ohne Wirkung");
        var alsSa = await fall.WennRohKommentiertWirdAsync(mi, login, "{\"text\":\"wer\"}", zusatzkoepfe: [new("X-KanbanE-Wer", "sa")]);
        AufgabeLesen.DannIstAngehaengt(alsSa, "wer", "mi");
    }

    [Test]
    public async Task B6_Wenn_alle_Akteure_alle_Aufgaben_lesen_aendern_und_kommentieren_dann_gilt_eine_Regel_darfBearbeiten_PATCH_POST()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var akteure = new[] { ("mi", await fall.MiAsync()), ("jb", await fall.JbAsync()), ("sa", fall.Superadmin) };
        var zellen = new List<string>();

        foreach (var (name, cookie) in akteure)
        {
            foreach (var aufgabe in new[] { fall.Login, fall.Rechnung, fall.Gehalt })
            {
                var gelesen = await fall.WennGelesenWirdAsync(cookie, aufgabe.ToString());
                var darf = "404";
                if (gelesen.Status == 200)
                {
                    darf = JsonDocument.Parse(gelesen.Inhalt).RootElement.GetProperty("darfBearbeiten").GetBoolean().ToString();
                }

                var geaendert = await fall.WennBeschreibungGespeichertWirdAsync(cookie, aufgabe, "b-" + name);
                var kommentiert = await fall.WennKommentiertWirdAsync(cookie, aufgabe, "k-" + name);
                zellen.Add($"{name}|{darf}|{geaendert.Status}|{kommentiert.Status}");
            }
        }

        Assert.That(zellen, Is.EqualTo(new[]
        {
            "mi|True|200|201", "mi|True|200|201", "mi|404|404|404",
            "jb|False|403|403", "jb|False|403|403", "jb|404|404|404",
            "sa|True|200|201", "sa|True|200|201", "sa|True|200|201"
        }));
    }

    [Test]
    public async Task A7_C3_Wenn_Pfadvarianten_oder_widerspruechliche_Laengen_kommen_dann_nie_Schreiben_oder_Lesen_einer_fremden_Aufgabe_und_nie_500()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        await fall.GegebenDieKommentareAsync(fall.Gehalt, "superadmin", "Marke-T3-105 ", 2);
        var gehalt = fall.Gehalt.ToString();
        string[] varianten =
        [
            $"//api/aufgaben/{gehalt}/kommentare", $"/API/AUFGABEN/{gehalt.ToUpperInvariant()}/KOMMENTARE", $"/api/aufgaben/{gehalt}/kommentare/",
            $"/api/aufgaben/{gehalt}/kommentare.json", $"/api/aufgaben/{gehalt}%2fkommentare", $"/api/./aufgaben/{gehalt}/kommentare",
            $"/api/boards/x/../../aufgaben/{gehalt}/kommentare", $"/api/aufgaben/{gehalt}/kommentare%00"
        ];
        var antworten = new List<(string Weg, string Methode, int Status, string Text)>();

        foreach (var weg in varianten)
        {
            foreach (var cookie in new[] { null, mi })
            {
                var lesen = await fall.WennDerKommentarwegRohGerufenWirdAsync("GET", cookie, weg);
                var schreiben = await fall.WennDerKommentarwegRohGerufenWirdAsync("POST", cookie, weg, ["Content-Type: application/json"], "{\"text\":\"x\"}");
                antworten.Add((weg, "GET", lesen.Status, AufgabeLesen.Text(lesen)));
                antworten.Add((weg, "POST", schreiben.Status, AufgabeLesen.Text(schreiben)));
            }
        }

        var widerspruechlich = new[]
        {
            await fall.WennDerKommentarwegRohGerufenWirdAsync("POST", mi, KommentarApi.Weg(fall.Login),
                ["Content-Type: application/json", "Content-Length: 12", "Transfer-Encoding: chunked"], "{\"text\":\"x\"}"),
            await fall.WennDerKommentarwegRohGerufenWirdAsync("POST", mi, KommentarApi.Weg(fall.Login),
                ["Content-Type: application/json", "Content-Length: 12", "Content-Length: 13"], "{\"text\":\"x\"}")
        };

        Assert.That(antworten.Where(antwort => antwort.Status is >= 200 and < 300 or >= 500).ToArray(), Is.Empty,
            "keine Variante liest oder schreibt an der unsichtbaren Aufgabe, keine endet in 500");
        Assert.That(antworten.Where(antwort => antwort.Text.Contains("Marke", StringComparison.Ordinal)), Is.Empty);
        var punktantworten = antworten.Where(antwort => System.Text.RegularExpressions.Regex.IsMatch(antwort.Weg, @"/(\.|%2[eE]){1,2}(/|$)")).ToArray();
        Assert.That(punktantworten, Has.Length.EqualTo(8), "Positivkontrolle: zwei Punktziele × zwei Zugänge × GET und POST");
        Assert.That(punktantworten.Select(antwort => (antwort.Status, antwort.Text)), Is.All.EqualTo((400, "{\"fehler\":\"pfad.ungueltig\"}")), "ein Punktsegment erreicht nie den Kommentarweg");
        Assert.That(widerspruechlich.Select(antwort => antwort.Status), Is.All.EqualTo(400), "nie halber Kommentar, nie 500");
        Assert.That(await fall.KommentarbestandVonAsync(fall.Login), Does.EndWith("|0"));
        Assert.That(await fall.KommentarbestandVonAsync(fall.Gehalt), Does.EndWith("|2"));
    }
}
