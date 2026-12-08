using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00043 K8–K10 über den API-Treiber gegen das echte Programm (B0494, B0498, B0499); Zeilen der Angriffsmatrix I0102 im Namen.
[TestFixture]
[Category("Akzeptanz")]
public sealed class BeschreibungAendernTests
{
    private const string Marke = "Marke-Beschreibung-102";

    [Test]
    public async Task K8_F2_F3_F4_Wenn_mi_mit_Stand_1_speichert_dann_Stand_2_eine_Historienzeile_und_je_Board_eine_Meldung_nur_mit_der_Kennung()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        Apiantwort? gespeichert = null;
        Stromrahmen? beiEntwicklung = null;
        Stromrahmen? beiPersonal = null;

        await fall.LiesStromAsync(mi, "entwicklung", async liesEntwicklung =>
        {
            await fall.LiesStromAsync(fall.Superadmin, "personal", async liesPersonal =>
            {
                gespeichert = await fall.WennBeschreibungGespeichertWirdAsync(mi, fall.Rechnung, "## Plan " + Marke, 1);
                beiEntwicklung = await liesEntwicklung();
                beiPersonal = await liesPersonal();
            });
        });

        AufgabeLesen.DannIstGespeichert(gespeichert!, "## Plan " + Marke, 2);
        var miId = await fall.BenutzerIdAsync("mi");
        Assert.That(await fall.HistorieVonAsync(fall.Rechnung), Does.Match($@"^## Plan {Marke}\|<null>\|{miId}\|\d+\|mi$"), "eine Zeile, Person per Primärschlüssel");
        foreach (var rahmen in new[] { beiEntwicklung, beiPersonal })
        {
            Assert.That(rahmen?.Art, Is.EqualTo("aufgabe.geaendert"));
            using var daten = JsonDocument.Parse(rahmen!.Daten);
            Assert.That(AufgabeLesen.Felder(daten.RootElement), Is.EqualTo(new[] { "art", "aufgabe", "board", "id", "zeit" }));
            Assert.That(daten.RootElement.GetProperty("aufgabe").GetString(), Is.EqualTo(fall.Rechnung.ToString()));
            Assert.That(rahmen.Daten, Does.Not.Contain(Marke).And.Not.Contain("Plan"));
        }

        Assert.That(beiPersonal!.Daten, Does.Contain("\"board\":\"personal\""));
    }

    [Test]
    public async Task K8_E1_C10_Wenn_derselbe_Aufruf_wiederholt_der_Text_gleich_der_Stand_fehlt_oder_leer_ist_dann_rechnet_das_Rechenbeispiel()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();

        AufgabeLesen.DannIstGespeichert(await fall.WennBeschreibungGespeichertWirdAsync(mi, fall.Login, "## Plan", 1), "## Plan", 2);
        var nochmal = await fall.WennBeschreibungGespeichertWirdAsync(mi, fall.Login, "## Plan", 1);
        var gleich = await fall.WennBeschreibungGespeichertWirdAsync(mi, fall.Login, "## Plan", 2);
        var leeresObjekt = await fall.WennGeaendertWirdAsync(mi, fall.Login.ToString(), "{}");
        var nurVeralteterStand = await fall.WennGeaendertWirdAsync(mi, fall.Login.ToString(), """{"version":1}""");
        var bestandNachAbweisung = await fall.BestandVonAsync(fall.Login);
        var ohneStand = await fall.WennBeschreibungGespeichertWirdAsync(mi, fall.Login, "Anders");
        var leer = await fall.WennBeschreibungGespeichertWirdAsync(mi, fall.Login, "", 3);

        AufgabeLesen.DannWurdeAbgewiesen(nochmal, 409, "aufgabe.veraltet");
        AufgabeLesen.DannIstGespeichert(gleich, "## Plan", 2);
        AufgabeLesen.DannIstGespeichert(leeresObjekt, "## Plan", 2);
        AufgabeLesen.DannWurdeAbgewiesen(nurVeralteterStand, 409, "aufgabe.veraltet");
        Assert.That(bestandNachAbweisung, Is.EqualTo("2|## Plan|1"));
        AufgabeLesen.DannIstGespeichert(ohneStand, "Anders", 3);
        AufgabeLesen.DannIstGespeichert(leer, "", 4);
        Assert.That(await fall.BestandVonAsync(fall.Login), Is.EqualTo("4|<keine>|3"));
    }

    [Test]
    public async Task K9_D1_D2_D3_Wenn_die_Beschreibung_an_der_Grenze_ungueltig_oder_mit_CRLF_kommt_dann_prueft_der_Server_in_Codepunkten()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var zwanzigtausendMaskiert = string.Concat(Enumerable.Repeat("\\ud83d\\ude00", 20_000));
        var kennung = fall.Login.ToString();

        var zuLang = await fall.WennGeaendertWirdAsync(mi, kennung, $$"""{"beschreibung":"{{zwanzigtausendMaskiert}}a","version":1}""");
        var nul = await fall.WennGeaendertWirdAsync(mi, kennung, """{"beschreibung":"a\u0000b","version":1}""");
        var einzeln = await fall.WennGeaendertWirdAsync(mi, kennung, """{"beschreibung":"\ud83d","version":1}""");
        var vertauscht = await fall.WennGeaendertWirdAsync(mi, kennung, """{"beschreibung":"\ude00\ud83d","version":1}""");
        Assert.That(await fall.BestandVonAsync(fall.Login), Is.EqualTo("1|<keine>|0"), "in jedem Abweisfall bleibt Stand 1");
        var grenze = await fall.WennGeaendertWirdAsync(mi, kennung, $$"""{"beschreibung":"{{zwanzigtausendMaskiert}}","version":1}""");
        var zeilenenden = await fall.WennGeaendertWirdAsync(mi, kennung, """{"beschreibung":"a\r\nb\rc","version":2}""");

        AufgabeLesen.DannWurdeAbgewiesen(zuLang, 400, "beschreibung.zu-lang");
        AufgabeLesen.DannWurdeAbgewiesen(nul, 400, "beschreibung.ungueltig");
        AufgabeLesen.DannWurdeAbgewiesen(einzeln, 400, "anfrage.ungueltig");
        AufgabeLesen.DannWurdeAbgewiesen(vertauscht, 400, "anfrage.ungueltig");
        AufgabeLesen.DannIstGespeichert(grenze, string.Concat(Enumerable.Repeat("😀", 20_000)), 2);
        AufgabeLesen.DannIstGespeichert(zeilenenden, "a\nb\nc", 3);
    }

    [Test]
    public async Task K9_C1_C2_C6_C7_C8_C9_B8_Wenn_Koerper_Typ_Form_oder_Felder_nicht_stimmen_dann_abgewiesen_ohne_zu_schreiben()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var kennung = fall.Login.ToString();
        (string Koerper, string Code)[] formfehler =
        [
            ("[]", "anfrage.ungueltig"), ("\"x\"", "anfrage.ungueltig"), ("null", "anfrage.ungueltig"), ("", "anfrage.ungueltig"),
            (new string('[', 300), "anfrage.ungueltig"), ("""{"beschreibung":"a" /* k */}""", "anfrage.ungueltig"), ("""{"beschreibung":"a",}""", "anfrage.ungueltig"),
            ("""{"nummer":1}""", "anfrage.ungueltig"), ("""{"id":"x","beschreibung":"a"}""", "anfrage.ungueltig"), ("""{"spalte":1}""", "anfrage.ungueltig"),
            ("""{"darfBearbeiten":true}""", "anfrage.ungueltig"), ("""{"Beschreibung":"a"}""", "anfrage.ungueltig"),
            ("""{"beschreibung\u0000":"a"}""", "anfrage.ungueltig"),
            ("""{"\ud83d":"a"}""", "anfrage.ungueltig"), ("""{"beschreibung":"a","\ude00":1}""", "anfrage.ungueltig"),
            ("""{"\ude00\ud83d":1}""", "anfrage.ungueltig"), ("""{"version":1,"Feldmarke-102\ud83d":"a"}""", "anfrage.ungueltig"),
            ("""{"\ud83d\ude00":1}""", "anfrage.ungueltig"),
            ("""{"beschreibung":"a","beschreibung":"b"}""", "anfrage.ungueltig"), ("""{"version":1,"version":7}""", "anfrage.ungueltig"),
            ("""{"beschreibung":5}""", "beschreibung.ungueltig"), ("""{"beschreibung":true}""", "beschreibung.ungueltig"),
            ("""{"beschreibung":[]}""", "beschreibung.ungueltig"), ("""{"beschreibung":{}}""", "beschreibung.ungueltig"),
            ("""{"version":"1"}""", "version.ungueltig"), ("""{"version":1.0}""", "version.ungueltig"), ("""{"version":1e0}""", "version.ungueltig"),
            ("""{"version":0}""", "version.ungueltig"), ("""{"version":-1}""", "version.ungueltig"), ("""{"version":2147483648}""", "version.ungueltig"),
            ("""{"version":null}""", "version.ungueltig"), ("""{"version":true}""", "version.ungueltig")
        ];

        var abweichungen = new List<string>();
        foreach (var (koerper, code) in formfehler)
        {
            var antwort = await fall.WennGeaendertWirdAsync(mi, kennung, koerper);
            var istRichtig = antwort.Status == 400 && antwort.Inhalt == $"{{\"fehler\":\"{code}\"}}";
            if (!istRichtig)
            {
                abweichungen.Add($"{koerper[..Math.Min(40, koerper.Length)]}: {antwort.Status} {antwort.Inhalt}");
            }
        }

        var textPlain = await fall.WennGeaendertWirdAsync(mi, kennung, """{"beschreibung":"x"}""", "text/plain");
        var formular = await fall.WennGeaendertWirdAsync(mi, kennung, """{"beschreibung":"x"}""", "application/x-www-form-urlencoded");
        var mergePatch = await fall.WennGeaendertWirdAsync(mi, kennung, """{"beschreibung":"x"}""", "application/merge-patch+json");
        var utf16 = await fall.WennGeaendertWirdAsync(mi, kennung, """{"beschreibung":"x"}""", "application/json; charset=utf-16");
        var kopfZuGross = await fall.WennNurDerKopfAngekuendigtWirdAsync(mi, fall.Login, 262_145);
        var chunkZuGross = await fall.WennEinUnendlicherChunkKommtAsync(mi, fall.Login);
        var nullEntfernt = await fall.WennGeaendertWirdAsync(mi, kennung, """{"beschreibung":null,"version":1}""");

        Assert.That(abweichungen, Is.Empty);
        AufgabeLesen.DannWurdeAbgewiesen(textPlain, 415, "anfrage.kein-json");
        AufgabeLesen.DannWurdeAbgewiesen(formular, 415, "anfrage.kein-json");
        AufgabeLesen.DannWurdeAbgewiesen(mergePatch, 415, "anfrage.kein-json");
        AufgabeLesen.DannWurdeAbgewiesen(utf16, 415, "anfrage.kein-json");
        Assert.That(kopfZuGross, Does.StartWith("HTTP/1.1 413 "), "Content-Length über 256 KiB ohne Lesen");
        Assert.That(chunkZuGross, Does.StartWith("HTTP/1.1 413 "), "chunked über 256 KiB");
        Assert.That(await fall.BestandVonAsync(fall.Login), Is.EqualTo("1|<keine>|0"));
        AufgabeLesen.DannIstGespeichert(nullEntfernt, "", 1);
        var gelungen = await fall.WennGeaendertWirdAsync(mi, kennung, """{"beschreibung":"x","version":1}""");
        AufgabeLesen.DannIstGespeichert(gelungen, "x", 2);
        await fall.AenderungszeilenAsync(1);
        Assert.That(fall.GanzesProtokoll().Where(zeile => zeile.Contains("Feldmarke", StringComparison.Ordinal)
            || zeile.Contains("anfrage.fehlgeschlagen", StringComparison.Ordinal)), Is.Empty, "kein Feldname und kein Serverfehler im Protokoll");
    }

    [Test]
    public async Task K10_A1_A2_A5_A7_B1_B2_F6_Wenn_ohne_Recht_unsichtbar_ohne_Sitzung_mit_Key_oder_fremder_Herkunft_geaendert_wird_dann_abgewiesen_ohne_Text_im_Protokoll()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        var key = await fall.GegebenMiHatEinenKeyAsync();
        var gueltig = AufgabeLesen.Koerper(Marke, 1);
        var unbekannt = Guid.NewGuid().ToString();

        var jbOhneRecht = new[]
        {
            await fall.WennGeaendertWirdAsync(jb, fall.Login.ToString(), gueltig),
            await fall.WennGeaendertWirdAsync(jb, fall.Login.ToString(), AufgabeLesen.Koerper(Marke, 99)),
            await fall.WennGeaendertWirdAsync(jb, fall.Login.ToString(), AufgabeLesen.Koerper("", null))
        };
        string[] koerper = [gueltig, AufgabeLesen.Koerper("x", 99), "{}", AufgabeLesen.Koerper("", null)];
        var unsichtbar = new List<Apiantwort>();
        foreach (var inhalt in koerper)
        {
            foreach (var aufgabe in new[] { fall.Gehalt.ToString(), unbekannt, fall.Gehalt.ToString().ToUpperInvariant() })
            {
                unsichtbar.Add(await fall.WennGeaendertWirdAsync(mi, aufgabe, inhalt));
            }
        }

        var ohneSitzung = await fall.WennGeaendertWirdAsync(null, "abc", gueltig);
        var mitKey = await fall.WennGeaendertWirdAsync(null, "abc", gueltig, autorisierung: key);
        var fremdeHerkunft = await fall.WennGeaendertWirdAsync(mi, fall.Login.ToString(), gueltig, herkunft: "https://boese.example");
        var querSeitig = await fall.WennGeaendertWirdAsync(mi, fall.Login.ToString(), gueltig,
            zusatzkoepfe: [new("Sec-Fetch-Site", "cross-site")]);
        var abc = await fall.WennGeaendertWirdAsync(mi, "abc", "kein json", "text/plain");

        foreach (var antwort in jbOhneRecht)
        {
            AufgabeLesen.DannWurdeAbgewiesen(antwort, 403, "recht.fehlt");
        }

        foreach (var antwort in unsichtbar)
        {
            AufgabeLesen.DannWurdeAbgewiesen(antwort, 404, "aufgabe.nicht-gefunden");
            Assert.That(AufgabeLesen.VergleichbareKopfzeilen(antwort), Is.EqualTo(AufgabeLesen.VergleichbareKopfzeilen(unsichtbar[0])), "byte-gleich");
            Assert.That(antwort.Koerperbytes.ToArray(), Is.EqualTo(unsichtbar[0].Koerperbytes.ToArray()));
        }

        AufgabeLesen.DannWurdeAbgewiesen(ohneSitzung, 401, "anmeldung.erforderlich");
        AufgabeLesen.DannAntwortetDerKeyWieDieSitzung(mitKey, abc, "I0031: der Key kommt durch die Tür, die Kennungsform weist ab wie bei der Sitzung");
        // Die Herkunftsprüfung antwortet global vor dem Weg (Bestand) und setzt kein no-store: nur Status und Code.
        AufgabeAnlegen.DannWurdeAbgewiesen(fremdeHerkunft, 403, "herkunft.unzulaessig");
        AufgabeAnlegen.DannWurdeAbgewiesen(querSeitig, 403, "herkunft.unzulaessig");
        AufgabeLesen.DannWurdeAbgewiesen(abc, 400, "aufgabe.ungueltig");
        Assert.That(await fall.BestandVonAsync(fall.Login), Is.EqualTo("1|<keine>|0"));
        Assert.That(await fall.BestandVonAsync(fall.Gehalt), Is.EqualTo("1|<keine>|0"));
        var gelungen = await fall.WennBeschreibungGespeichertWirdAsync(mi, fall.Rechnung, Marke, 1);
        AufgabeLesen.DannIstGespeichert(gelungen, Marke, 2);
        Assert.That(gelungen.Inhalt, Does.Contain(Marke), "Positivkontrolle: die Marke steht im gesendeten Wert");
        var zeilen = await fall.AenderungszeilenAsync(1);
        Assert.That(zeilen.Count(zeile => zeile.Ereignis == "aufgabe.geaendert"), Is.EqualTo(1));
        Assert.That(zeilen.Single(zeile => zeile.Ereignis == "aufgabe.geaendert").Roh,
            Does.Contain($"\"aufgabeid\":\"{fall.Rechnung}\"").And.Contain("\"feld\":\"beschreibung\"").And.Contain("\"version\":2")
                .And.Contain("\"laenge\":22"));
        Assert.That(fall.GanzesProtokoll().Where(zeile => zeile.Contains("Marke-Beschr", StringComparison.Ordinal)), Is.Empty, "nie der Text im Protokoll");
    }
}
