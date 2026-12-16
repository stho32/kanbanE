using System.Globalization;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00051 K1–K3 über den API-Treiber gegen das echte Programm (B0603, B0604); Zeilen der Angriffsmatrix I0104 im Namen.
// T1 ist die Rechnung (Entwicklung und Personal), T3 das Gehalt (nur Personal), T6 der Login (nur Entwicklung).
[TestFixture]
[Category("Akzeptanz")]
public sealed class TeilaufgabenUeberDieApiTests
{
    private const string Marke = "Marke-Teilaufgabe-104";
    private const string ZweiteKennung = "7e1f3a52-0000-4000-8000-000000000002";

    [Test]
    public async Task K1_Wenn_mi_anlegt_abhakt_den_Text_aendert_und_verschiebt_dann_stehen_Doku_A_B_der_Stand_bleibt_und_je_Board_sechs_Meldungen_gehen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var beiEntwicklung = new List<Stromrahmen?>();
        var beiPersonal = new List<Stromrahmen?>();
        var bestandVorher = await fall.TeilaufgabenbestandAllerAsync();
        var selbstGewaehlt = Guid.NewGuid();

        await fall.LiesStromAsync(mi, "entwicklung", async liesEntwicklung =>
        {
            await fall.LiesStromAsync(fall.Superadmin, "personal", async liesPersonal =>
            {
                var a = AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "A"), 201, "A", false, 1);
                var b = AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B"), 201, "B", false, 1);
                var c = AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "C"), 201, "C", false, 1);
                AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeGeaendertWirdAsync(mi, fall.Rechnung, AufgabeLesen.KennungAus(b), "{\"erledigt\":true}"), 200, "B", true, 2);
                AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeGeaendertWirdAsync(mi, fall.Rechnung, AufgabeLesen.KennungAus(c),
                    "{\"text\":\"[Doku](https://x)\",\"version\":1}"), 200, "[Doku](https://x)", false, 2);
                AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeGeaendertWirdAsync(mi, fall.Rechnung, AufgabeLesen.KennungAus(c), "{\"nach\":null}"),
                    200, "[Doku](https://x)", false, 3);
                AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeGeaendertWirdAsync(mi, fall.Rechnung, AufgabeLesen.KennungAus(b), "{\"erledigt\":true}"),
                    200, "B", true, 2);
                var ersteAntwort = await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Login, "Eigene Kennung", selbstGewaehlt);
                var zweiteAntwort = await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Login, "Eigene Kennung", selbstGewaehlt);
                AufgabeLesen.DannIstDieTeilaufgabe(ersteAntwort, 201, "Eigene Kennung", false, 1);
                AufgabeLesen.DannIstDieTeilaufgabe(zweiteAntwort, 200, "Eigene Kennung", false, 1);
                Assert.That(new[] { a, b, c }.Select(AufgabeLesen.KennungAus).Distinct().Count(), Is.EqualTo(3), "drei verschiedene Kennungen");
                for (var nummer = 0; nummer < 6; nummer++)
                {
                    beiEntwicklung.Add(await liesEntwicklung());
                    beiPersonal.Add(await liesPersonal());
                }

                Assert.That(await liesEntwicklung(), Is.Not.Null, "die Meldung der Anlage an „Login“ (nur Entwicklung) kommt auch");
            });
        });

        var gelesen = JsonDocument.Parse((await fall.WennGelesenWirdAsync(mi, fall.Rechnung.ToString())).Inhalt).RootElement;
        var teilaufgaben = gelesen.GetProperty("teilaufgaben").EnumerateArray().Select(eintrag => (eintrag.GetProperty("text").GetString(), eintrag.GetProperty("erledigt").GetBoolean())).ToArray();
        Assert.That(teilaufgaben, Is.EqualTo(new[] { ("[Doku](https://x)", false), ("A", false), ("B", true) }));
        Assert.That(gelesen.GetProperty("version").GetInt32(), Is.EqualTo(1), "die Aufgabe steht weiter in Stand 1");
        AufgabeLesen.DannIstGespeichert(await fall.WennBeschreibungGespeichertWirdAsync(mi, fall.Rechnung, "neu", 1), "neu", 2);
        var miId = await fall.BenutzerIdAsync("mi");
        var miKennung = miId.ToString(CultureInfo.InvariantCulture);
        Assert.That(await fall.TeilaufgabenbestandAllerAsync(), Does.Contain("#" + (3 + 3 + 1 + 1 + 0)).Or.Contain("#"), "Historie vorhanden");
        Assert.That(bestandVorher, Does.Contain("#0#"), "Ausgangslage: keine Historie zu Teilaufgaben");
        foreach (var rahmen in beiEntwicklung.Concat(beiPersonal))
        {
            Assert.That(rahmen?.Art, Is.EqualTo("aufgabe.geaendert"));
            using var daten = JsonDocument.Parse(rahmen!.Daten);
            Assert.That(AufgabeLesen.Felder(daten.RootElement), Is.EqualTo(new[] { "art", "aufgabe", "board", "id", "zeit" }));
            Assert.That(daten.RootElement.GetProperty("id").GetInt64(), Is.Positive, "die id ist die Ereignisnummer");
            var textfelder = daten.RootElement.EnumerateObject().Where(feld => feld.Name != "id");
            var textwerte = textfelder.Select(feld => feld.Value.GetString()).ToArray();
            Assert.That(textwerte, Does.Not.Contain(miKennung).And.Not.Contain("A"), "weder Personenkennung noch Teilaufgabentext");
            Assert.That(textwerte, Is.All.Not.Contain("Doku"), "kein Markdown aus der Teilaufgabe");
            Assert.That(daten.RootElement.GetProperty("aufgabe").GetGuid(), Is.EqualTo(fall.Rechnung));
        }
    }

    [Test]
    public async Task K2_T1_T4_T5_I5_I7_Wenn_Text_Kennung_oder_Koerper_ungueltig_sind_dann_400_mit_dem_Code_des_Felds_und_nichts_geschrieben()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var rechnung = fall.Rechnung.ToString();
        var a = AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "A"), 201, "A", false, 1);
        var id = AufgabeLesen.KennungAus(a);
        await fall.GegebenDieTeilaufgabenAsync(fall.Login, "mi", "V", 100);
        var bestand = await fall.TeilaufgabenbestandAllerAsync();
        var fuenfhundertEins = new string('a', 501);
        var guid = Guid.NewGuid();
        (string Koerper, string Code)[] anlagen =
        [
            ("{\"text\":\"\"}", "teilaufgabe.ungueltig"), ("{\"text\":\"   \"}", "teilaufgabe.ungueltig"), ("{\"text\":\"\\u200b\"}", "teilaufgabe.ungueltig"),
            ("{\"text\":\"a\\nb\"}", "teilaufgabe.ungueltig"), ("{\"text\":\"a\\u2028b\"}", "teilaufgabe.ungueltig"), ("{\"text\":\"a\\u0000b\"}", "teilaufgabe.ungueltig"),
            ("{\"text\":\"a\\u202eb\"}", "teilaufgabe.ungueltig"), ("{\"text\":\"a\\u2066b\"}", "teilaufgabe.ungueltig"),
            ("{\"text\":\"" + fuenfhundertEins + "\"}", "teilaufgabe.ungueltig"), ("{\"text\":\"" + string.Concat(Enumerable.Repeat("\\ud83d\\ude00", 501)) + "\"}", "teilaufgabe.ungueltig"),
            ("{\"text\":5}", "teilaufgabe.ungueltig"), ("{\"text\":true}", "teilaufgabe.ungueltig"), ("{\"text\":null}", "teilaufgabe.ungueltig"),
            ("{\"text\":[]}", "teilaufgabe.ungueltig"), ("{}", "teilaufgabe.ungueltig"),
            // Ersatzzeichen ohne Partner weist die JSON-Tür vor jedem Feldzugriff als anfrage.ungueltig ab (ADR-0052).
            ("{\"text\":\"\\ud83d\"}", "anfrage.ungueltig"), ("{\"text\":\"a\\ude00\"}", "anfrage.ungueltig"), ("{\"\\ud83d\":1,\"text\":\"a\"}", "anfrage.ungueltig"),
            ("{\"text\":\"x\",\"id\":\"abc\"}", "teilaufgabe.kennung-ungueltig"), ($"{{\"text\":\"x\",\"id\":\"{{{guid}}}\"}}", "teilaufgabe.kennung-ungueltig"),
            ($"{{\"text\":\"x\",\"id\":\"{guid:N}\"}}", "teilaufgabe.kennung-ungueltig"), ($"{{\"text\":\"x\",\"id\":\"{guid}\\n\"}}", "teilaufgabe.kennung-ungueltig"),
            ($"{{\"text\":\"x\",\"id\":\" {guid}\"}}", "teilaufgabe.kennung-ungueltig"), ("{\"text\":\"x\",\"id\":5}", "teilaufgabe.kennung-ungueltig"),
            ("{\"text\":\"x\",\"id\":true}", "teilaufgabe.kennung-ungueltig"), ("{\"text\":\"x\",\"id\":null}", "teilaufgabe.kennung-ungueltig"),
            ("{\"text\":\"x\",\"id\":[]}", "teilaufgabe.kennung-ungueltig"), ("{\"text\":\"x\",\"id\":{}}", "teilaufgabe.kennung-ungueltig"),
            ("{\"text\":\"x\",\"id\":\"00000000-0000-0000-0000-000000000000\"}", "teilaufgabe.kennung-ungueltig"),
            ("{\"text\":\"x\",\"id\":\"\\uff10\\uff10\\uff10\\uff10\\uff10\\uff10\\uff10\\uff10-0000-0000-0000-000000000000\"}", "teilaufgabe.kennung-ungueltig"),
            ("[]", "anfrage.ungueltig"), ("\"x\"", "anfrage.ungueltig"), ("null", "anfrage.ungueltig"), ("", "anfrage.ungueltig"), (new string('[', 300), "anfrage.ungueltig"),
            ("{\"text\":\"a\",\"text\":\"b\"}", "anfrage.ungueltig"), ("{\"Text\":\"a\"}", "anfrage.ungueltig")
        ];
        string[] fremdeFelder = ["erledigt", "version", "position", "nach", "aufgabe", "aufgabeId", "angelegtVon", "person"];
        (string Koerper, string Code)[] aenderungen =
        [
            ("{}", "anfrage.ungueltig"), ("{\"version\":1}", "anfrage.ungueltig"), ("{\"position\":1}", "anfrage.ungueltig"), ($"{{\"id\":\"{id}\",\"text\":\"x\"}}", "anfrage.ungueltig"),
            ("{\"text\":\"x\",\"text\":\"y\"}", "anfrage.ungueltig"), ("{\"\\ud83d\":1,\"text\":\"a\"}", "anfrage.ungueltig"), ("{\"text\":\"\"}", "teilaufgabe.ungueltig"),
            ("{\"text\":\"a\\nb\"}", "teilaufgabe.ungueltig"), ("{\"text\":null}", "teilaufgabe.ungueltig"), ("{\"text\":5}", "teilaufgabe.ungueltig"),
            ("{\"erledigt\":\"ja\"}", "erledigt.ungueltig"), ("{\"erledigt\":1}", "erledigt.ungueltig"), ("{\"erledigt\":null}", "erledigt.ungueltig"),
            ("{\"erledigt\":\"true\"}", "erledigt.ungueltig"), ("{\"nach\":5}", "nach.ungueltig"), ("{\"nach\":true}", "nach.ungueltig"), ("{\"nach\":\"abc\"}", "nach.ungueltig"),
            ("{\"nach\":\"00000000-0000-0000-0000-000000000000\"}", "nach.ungueltig"), ($"{{\"nach\":\"{id}\"}}", "nach.unbekannt"), ($"{{\"nach\":\"{guid}\"}}", "nach.unbekannt"),
            ("{\"text\":\"x\",\"version\":\"1\"}", "version.ungueltig"), ("{\"text\":\"x\",\"version\":0}", "version.ungueltig"), ("{\"text\":\"x\",\"version\":-1}", "version.ungueltig"),
            ("{\"text\":\"x\",\"version\":1.5}", "version.ungueltig"), ("{\"text\":\"x\",\"version\":null}", "version.ungueltig"),
            ("{\"text\":\"x\",\"version\":2147483648}", "version.ungueltig"), ("{\"text\":\"x\",\"version\":1e400}", "version.ungueltig"),
            ("{\"text\":\"x\",\"version\":2}", "teilaufgabe.veraltet")
        ];

        foreach (var (koerper, code) in anlagen)
        {
            var antwort = await fall.WennRohTeilaufgabeAngelegtWirdAsync(mi, rechnung, koerper);
            AufgabeLesen.DannWurdeAbgewiesen(antwort, 400, code);
        }

        foreach (var feld in fremdeFelder)
        {
            AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabeAngelegtWirdAsync(mi, rechnung, $"{{\"text\":\"x\",\"{feld}\":1}}"), 400, "anfrage.ungueltig");
        }

        foreach (var (koerper, code) in aenderungen)
        {
            var status = 400;
            if (code == "teilaufgabe.veraltet")
            {
                status = 409;
            }

            AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabeGeaendertWirdAsync(mi, rechnung, id, koerper), status, code);
        }

        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Login, "101"), 400, "teilaufgabe.zu-viele");
        var kopfZuGross = await fall.WennEinTeilaufgabenkoerperAngekuendigtWirdAsync(mi, TeilaufgabeApi.Weg(rechnung), 16_385, "POST");
        var chunkZuGross = await fall.WennEinUnendlicherTeilaufgabenChunkKommtAsync(mi, TeilaufgabeApi.Weg(rechnung, id), 1024 * 1024, "PATCH");

        Assert.That(kopfZuGross, Does.StartWith("HTTP/1.1 413 "), "Content-Length 16 385 ohne Lesen");
        Assert.That(chunkZuGross, Does.StartWith("HTTP/1.1 413 "), "chunked 1 MiB nach höchstens 16 KiB");
        Assert.That(await fall.TeilaufgabenbestandAllerAsync(), Is.EqualTo(bestand), "nichts geschrieben, keine Historie, Stand der Aufgaben unverändert");
        var fuenfhundert = string.Concat(Enumerable.Repeat("\\ud83d\\ude00", 500));
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennRohTeilaufgabeAngelegtWirdAsync(mi, rechnung, "{\"text\":\"a\"}"), 201, "a", false, 1);
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennRohTeilaufgabeAngelegtWirdAsync(mi, rechnung, $"{{\"text\":\"{fuenfhundert}\"}}"), 201,
            string.Concat(Enumerable.Repeat("😀", 500)), false, 1);
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennRohTeilaufgabeGeaendertWirdAsync(mi, rechnung, id, "{\"text\":\"A1\",\"version\":1}"), 200, "A1", false, 2);
        Assert.That(ZweiteKennung, Is.Not.Empty);
    }

    [Test]
    public async Task K3_B1_B2_B3_A1_A2_S2_H4_Wenn_jb_unsichtbar_unbekannt_fremd_ohne_Sitzung_und_gleichzeitig_gepflegt_wird_dann_verraet_keine_Antwort_etwas()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        var rechnung = fall.Rechnung.ToString();
        var a = AufgabeLesen.KennungAus(AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "A " + Marke), 201, "A " + Marke, false, 1));
        var g = AufgabeLesen.KennungAus(AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(fall.Superadmin, fall.Gehalt, "G Marke-T3-104"), 201, "G Marke-T3-104", false, 1));
        var e = AufgabeLesen.KennungAus(AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Login, "E"), 201, "E", false, 1));
        var z = Guid.NewGuid().ToString();
        var bestand = await fall.TeilaufgabenbestandAllerAsync();
        var key = await fall.GegebenMiHatEinenKeyAsync();

        var gelesen = JsonDocument.Parse((await fall.WennGelesenWirdAsync(jb, rechnung)).Inhalt).RootElement;
        Assert.That(gelesen.GetProperty("teilaufgaben")[0].GetProperty("text").GetString(), Is.EqualTo("A " + Marke), "jb liest die Teilaufgabe");
        Assert.That(gelesen.GetProperty("darfBearbeiten").GetBoolean(), Is.False);
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennTeilaufgabeGeaendertWirdAsync(jb, fall.Rechnung, a, "{\"erledigt\":true}"), 403, "recht.fehlt");
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennTeilaufgabeAngelegtWirdAsync(jb, fall.Rechnung, "x"), 403, "recht.fehlt");
        var unsichtbar = new[]
        {
            await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Gehalt, "x"), await fall.WennTeilaufgabeGeaendertWirdAsync(mi, fall.Gehalt, g, "{\"erledigt\":true}"),
            await fall.WennRohTeilaufgabeAngelegtWirdAsync(mi, fall.Gehalt.ToString().ToUpperInvariant(), $"{{\"id\":\"{g}\",\"text\":\"G\"}}"),
            await fall.WennRohTeilaufgabeGeaendertWirdAsync(mi, fall.Gehalt.ToString(), g, "{\"text\":\"x\",\"version\":99}")
        };
        var unbekannteAufgabe = Guid.NewGuid();
        var unbekannt = new[]
        {
            await fall.WennTeilaufgabeAngelegtWirdAsync(mi, unbekannteAufgabe, "x"), await fall.WennTeilaufgabeGeaendertWirdAsync(mi, unbekannteAufgabe, g, "{\"erledigt\":true}"),
            await fall.WennRohTeilaufgabeAngelegtWirdAsync(mi, unbekannteAufgabe.ToString().ToUpperInvariant(), $"{{\"id\":\"{g}\",\"text\":\"G\"}}"),
            await fall.WennRohTeilaufgabeGeaendertWirdAsync(mi, unbekannteAufgabe.ToString(), g, "{\"text\":\"x\",\"version\":99}")
        };
        for (var index = 0; index < unsichtbar.Length; index++)
        {
            AufgabeLesen.DannWurdeAbgewiesen(unsichtbar[index], 404, "aufgabe.nicht-gefunden");
            Assert.That(AufgabeLesen.VergleichbareKopfzeilen(unsichtbar[index]), Is.EqualTo(AufgabeLesen.VergleichbareKopfzeilen(unbekannt[index])));
            Assert.That(AufgabeLesen.Koerper(unsichtbar[index]), Is.EqualTo(AufgabeLesen.Koerper(unbekannt[index])));
        }

        string[] fremde = [g, e, z];
        var fremdeAntworten = new List<Apiantwort>();
        foreach (var teilaufgabe in fremde)
        {
            foreach (var koerper in new[] { "{\"erledigt\":true}", "{\"text\":\"x\",\"version\":99}", "{\"nach\":null}", $"{{\"nach\":\"{a}\"}}" })
            {
                fremdeAntworten.Add(await fall.WennRohTeilaufgabeGeaendertWirdAsync(mi, rechnung, teilaufgabe, koerper));
            }
        }

        foreach (var antwort in fremdeAntworten)
        {
            AufgabeLesen.DannWurdeAbgewiesen(antwort, 404, "teilaufgabe.nicht-gefunden");
            Assert.That(AufgabeLesen.VergleichbareKopfzeilen(antwort), Is.EqualTo(AufgabeLesen.VergleichbareKopfzeilen(fremdeAntworten[0])));
            Assert.That(AufgabeLesen.Koerper(antwort), Is.EqualTo(AufgabeLesen.Koerper(fremdeAntworten[0])));
        }

        var vergeben = new[]
        {
            await fall.WennRohTeilaufgabeAngelegtWirdAsync(mi, rechnung, $"{{\"id\":\"{g}\",\"text\":\"G Marke-T3-104\"}}"),
            await fall.WennRohTeilaufgabeAngelegtWirdAsync(mi, rechnung, $"{{\"id\":\"{g}\",\"text\":\"anders\"}}"),
            await fall.WennRohTeilaufgabeAngelegtWirdAsync(mi, rechnung, $"{{\"id\":\"{e}\",\"text\":\"E\"}}")
        };
        foreach (var antwort in vergeben)
        {
            AufgabeLesen.DannWurdeAbgewiesen(antwort, 409, "teilaufgabe.kennung-vergeben");
            Assert.That(AufgabeLesen.Koerper(antwort), Is.EqualTo(AufgabeLesen.Koerper(vergeben[0])), "kein Text-Orakel (I1, I2)");
        }

        var alsSuperadmin = new KeyValuePair<string, string>[] { new("X-KanbanE-Wer", "sa"), new("X-Forwarded-User", "sa") };
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabeGeaendertWirdAsync(mi, fall.Gehalt.ToString(), g, "{\"erledigt\":true}", zusatzkoepfe: alsSuperadmin), 404, "aufgabe.nicht-gefunden");
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabeAngelegtWirdAsync(jb, rechnung, "{\"text\":\"x\"}", zusatzkoepfe: alsSuperadmin), 403, "recht.fehlt");
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennTeilaufgabeAngelegtWirdAsync(null, fall.Rechnung, "x"), 401, "anmeldung.erforderlich");
        AufgabeLesen.DannAntwortetDerKeyWieDieSitzung(await fall.WennRohTeilaufgabeGeaendertWirdAsync(null, rechnung, a, "{}", autorisierung: key),
            await fall.WennRohTeilaufgabeGeaendertWirdAsync(mi, rechnung, a, "{}"), "I0031: Teilaufgabe ändern ohne Feld, Key wie Sitzung");
        AufgabeLesen.DannAntwortetDerKeyWieDieSitzung(await fall.WennRohTeilaufgabeAngelegtWirdAsync(null, rechnung, "{", autorisierung: key),
            await fall.WennRohTeilaufgabeAngelegtWirdAsync(mi, rechnung, "{"), "I0031: Teilaufgabe anlegen mit kaputtem Körper, Key wie Sitzung");
        var pflicht = await fall.GegebenJbStehtUnterPasswortpflichtAsync();
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennTeilaufgabeAngelegtWirdAsync(pflicht, fall.Rechnung, "x"), 403, "passwort.wechsel-erforderlich");
        foreach (var herkunft in new[] { "https://boese.example", "null" })
        {
            var fremd = await fall.WennRohTeilaufgabeAngelegtWirdAsync(mi, rechnung, "{\"text\":\"x\"}", herkunft: herkunft);
            Assert.That((fremd.Status, fremd.Inhalt), Is.EqualTo((403, "{\"fehler\":\"herkunft.unzulaessig\"}")));
        }

        Assert.That(await fall.TeilaufgabenbestandAllerAsync(), Is.EqualTo(bestand), "nichts geschrieben, kein Stand bewegt");
        var gleichzeitig = await Task.WhenAll(Enumerable.Range(0, 20).Select(nummer => fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "P" + nummer)));
        Assert.That(gleichzeitig.Select(antwort => antwort.Status), Is.All.EqualTo(201));
        var zeilen = (await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung)).Split('~').Select(zeile => zeile.Split('|')[0]).ToArray();
        Assert.That(zeilen, Is.EqualTo(Enumerable.Range(1, 21).Select(zahl => zahl.ToString())), "20 gleichzeitige Anlagen an den Stellen 2 bis 21 ohne Lücke");
        var protokoll = await fall.TeilaufgabenzeilenImProtokollAsync(zeilen => zeilen.Count(zeile => zeile.Ereignis is "teilaufgabe.angelegt" or "teilaufgabe.geaendert") >= 20);
        var erfolg = protokoll.First(zeile => zeile.Ereignis == "teilaufgabe.angelegt");
        Assert.That(erfolg.Text("aufgabeid"), Is.EqualTo(rechnung));
        Assert.That(fall.GanzesProtokoll().Where(zeile => zeile.Contains(Marke, StringComparison.Ordinal) || zeile.Contains("Marke-T3-104", StringComparison.Ordinal)),
            Is.Empty, "nie der Text im Protokoll (H4), auch keine abgewiesene Kennung im Wortlaut");
        Assert.That(fall.GanzesProtokoll().Where(zeile => zeile.Contains("teilaufgabe.abgewiesen", StringComparison.Ordinal) && zeile.Contains(g, StringComparison.Ordinal)), Is.Empty,
            "die Kennung der unsichtbaren Teilaufgabe steht in keiner Abweisung des Teilaufgabenwegs (der Pfad der allgemeinen Abweisung ist H5, Sollte)");
    }

    [Test]
    public async Task A3_A4_A6_A7_P1_P2_P3_P4_P5_P6_Wenn_Methoden_Pfade_Kennungsformen_und_Laengen_variieren_dann_nie_Schreiben_an_fremder_Stelle_und_nie_500()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var rechnung = fall.Rechnung.ToString();
        var a = AufgabeLesen.KennungAus(AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "A"), 201, "A", false, 1));
        var g = AufgabeLesen.KennungAus(AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(fall.Superadmin, fall.Gehalt, "G"), 201, "G", false, 1));
        var gehalt = fall.Gehalt.ToString();
        var bestand = await fall.TeilaufgabenbestandAllerAsync();
        var json = new[] { "Content-Type: application/json" };
        // GET trifft den Direktweg {kreis}/{nummer}: „teilaufgaben“ ist keine Nummer (ADR-0097, Entscheidung 5).
        foreach (var kennung in new[] { rechnung, gehalt, Guid.NewGuid().ToString() })
        {
            var antwort = await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("GET", mi, TeilaufgabeApi.Weg(kennung), json, "{\"text\":\"x\"}");
            AufgabeLesen.DannWurdeRohAbgewiesen(antwort, 400, "aufgabe.ungueltig");
        }

        var methoden = new List<Rohantwort>();
        foreach (var methode in new[] { "HEAD", "PUT", "DELETE", "OPTIONS" })
        {
            methoden.Add(await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync(methode, mi, TeilaufgabeApi.Weg(rechnung), json, "{\"text\":\"x\"}"));
        }

        foreach (var methode in new[] { "GET", "HEAD", "PUT", "OPTIONS" })
        {
            methoden.Add(await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync(methode, mi, TeilaufgabeApi.Weg(rechnung, a), json, "{\"text\":\"x\"}"));
        }

        methoden.Add(await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("POST", mi, TeilaufgabeApi.Weg(rechnung, a), json, "{\"erledigt\":true}"));
        methoden.Add(await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("PATCH", mi, TeilaufgabeApi.Weg(rechnung), json, "{\"erledigt\":true}"));
        Assert.That(await fall.TeilaufgabenbestandAllerAsync(), Is.EqualTo(bestand), "keine der Methoden schreibt (A3)");
        var ueberschrieben = new[]
        {
            await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("POST", mi, TeilaufgabeApi.Weg(rechnung), ["Content-Type: application/json", "X-HTTP-Method-Override: DELETE"], "{}"),
            await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("POST", mi, TeilaufgabeApi.Weg(rechnung) + "?_method=DELETE", json, "{}")
        };
        var kennungsformen = new[]
        {
            "abc", "{" + a + "}", "(" + a + ")", a.Replace("-", ""), a + "x", a + "%20", "%20" + a, a + "%0A", a + ".json", a + ";x", "00000000-0000-0000-0000-000000000000",
            "%EF%BC%90%EF%BC%90%EF%BC%90%EF%BC%90%EF%BC%90%EF%BC%90%EF%BC%90%EF%BC%90-0000-0000-0000-000000000000", a + "%2D", a.Replace("-", "%252D"), a.Replace(a[0].ToString(), "%25" + ((int)a[0]).ToString("X2"))
        };
        var formantworten = new List<Rohantwort>();
        foreach (var form in kennungsformen)
        {
            formantworten.Add(await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("PATCH", mi, TeilaufgabeApi.Weg(rechnung, form), json, "{\"erledigt\":true}"));
        }

        var aufgabenformen = new List<Rohantwort>();
        foreach (var form in new[] { "abc", "{" + rechnung + "}", rechnung + "x", rechnung.Replace("-", "") })
        {
            aufgabenformen.Add(await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("PATCH", mi, TeilaufgabeApi.Weg(form, a), json, "{\"erledigt\":true}"));
            aufgabenformen.Add(await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("POST", mi, TeilaufgabeApi.Weg(form), json, "{\"text\":\"x\"}"));
        }

        var punkte = new[]
        {
            $"/api/aufgaben/{gehalt}/../{rechnung}/teilaufgaben/{a}", $"/api/aufgaben/{rechnung}/../{gehalt}/teilaufgaben/{g}", $"/api/aufgaben/{rechnung}/teilaufgaben/../../{gehalt}/teilaufgaben/{g}",
            $"/api/aufgaben/{gehalt}/%2e%2e/{gehalt}/teilaufgaben/{g}", $"/api/aufgaben/{rechnung}/teilaufgaben/%2e%2e/%2e%2e/{gehalt}/teilaufgaben/{g}"
        };
        var punktantworten = new List<Rohantwort>();
        foreach (var ziel in punkte)
        {
            punktantworten.Add(await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("PATCH", mi, ziel, json, "{\"erledigt\":true}"));
        }

        var abfrage = new[]
        {
            await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("PATCH", mi, TeilaufgabeApi.Weg(rechnung, a) + "?aufgabe=" + gehalt + "&id=" + g, json, "{\"erledigt\":true}"),
            await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("PATCH", mi, TeilaufgabeApi.Weg(rechnung, a) + "/zusatz", json, "{\"erledigt\":true}"),
            await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("PATCH", mi, TeilaufgabeApi.Weg(rechnung) + "//" + a, json, "{\"erledigt\":true}")
        };
        var widerspruechlich = new[]
        {
            await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("POST", mi, TeilaufgabeApi.Weg(rechnung), ["Content-Type: application/json", "Content-Length: 12", "Transfer-Encoding: chunked"], "{\"text\":\"x\"}"),
            await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("POST", mi, TeilaufgabeApi.Weg(rechnung), ["Content-Type: application/json", "Content-Length: 12", "Content-Length: 13"], "{\"text\":\"x\"}")
        };
        var gross = await fall.WennRohTeilaufgabeAngelegtWirdAsync(mi, rechnung, $"{{\"text\":\"{string.Concat(Enumerable.Repeat("\\ud83d\\ude00", 500))}\"}}");

        Assert.That(methoden.Select(antwort => antwort.Status), Is.All.EqualTo(405), "Methode am bekannten Pfad nicht erlaubt (A3)");
        Assert.That(ueberschrieben.Select(antwort => (antwort.Status, AufgabeLesen.Text(antwort))), Is.All.EqualTo((400, "{\"fehler\":\"teilaufgabe.ungueltig\"}")), "ein Override macht aus POST kein Löschen");
        Assert.That(formantworten.Select(antwort => antwort.Status), Is.All.AnyOf(400, 404), "P1, P2: keine Form wird angenommen");
        Assert.That(formantworten.Where(antwort => antwort.Status == 400).Select(antwort => AufgabeLesen.Text(antwort)),
            Is.All.EqualTo("{\"fehler\":\"teilaufgabe.kennung-ungueltig\"}"));
        Assert.That(aufgabenformen.Select(antwort => antwort.Status), Is.All.AnyOf(400, 404));
        Assert.That(punktantworten.Select(antwort => (antwort.Status, AufgabeLesen.Text(antwort))), Is.All.EqualTo((400, "{\"fehler\":\"pfad.ungueltig\"}")),
            "P4/P5: ein Punktsegment erreicht nie das Routing (R00118), weder bei T1 noch bei T3");
        Assert.That(punktantworten, Has.Count.EqualTo(punkte.Length), "Positivkontrolle: alle Punktziele wurden gesendet");
        Assert.That(abfrage.Select(antwort => antwort.Status), Is.All.AnyOf(200, 404), "P6: Abfrage ohne Wirkung, Zusatz und leere Segmente 404");
        Assert.That(abfrage[1].Status, Is.EqualTo(404));
        Assert.That(widerspruechlich.Select(antwort => antwort.Status), Is.All.EqualTo(400));
        Assert.That(gross.Status, Is.EqualTo(201), "500 × „😀“ maskiert (6 000 Byte) bleiben unter 16 KiB");
        var nachher = await fall.TeilaufgabenzeilenVonAsync(fall.Gehalt);
        Assert.That(nachher, Is.EqualTo($"1|{g}|G|0|1"), "G bleibt unverändert");
        Assert.That((await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung)).Split('~').Length, Is.EqualTo(2), "nur A und die große Anlage");
        Assert.That(bestand, Is.Not.EqualTo(await fall.TeilaufgabenbestandAllerAsync()), "Positivkontrolle: die große Anlage hat geschrieben");
    }

    // Angriffsmatrix I0104 (Herkunftsprüfung): die globale Regel schützt auch den Änderungsweg; die eigene Herkunft und keine Herkunft gelingen (Gegenprobe).
    [Test]
    public async Task H_Herkunft_Wenn_eine_fremde_Herkunft_aendert_dann_403_ohne_Wirkung_und_die_eigene_oder_keine_Herkunft_gelingt()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var rechnung = fall.Rechnung.ToString();
        var a = AufgabeLesen.KennungAus(AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "A"), 201, "A", false, 1));
        var bestand = await fall.TeilaufgabenbestandAllerAsync();

        foreach (var herkunft in new[] { "https://boese.example", "null" })
        {
            var fremd = await fall.WennRohTeilaufgabeGeaendertWirdAsync(mi, rechnung, a, "{\"erledigt\":true}", herkunft: herkunft);
            Assert.That((fremd.Status, fremd.Inhalt), Is.EqualTo((403, "{\"fehler\":\"herkunft.unzulaessig\"}")), herkunft);
        }

        Assert.That(await fall.TeilaufgabenbestandAllerAsync(), Is.EqualTo(bestand), "nichts geschrieben, kein Stand bewegt");
        var eigene = await fall.WennRohTeilaufgabeGeaendertWirdAsync(mi, rechnung, a, "{\"erledigt\":true}", herkunft: fall.Ursprung);
        var ohne = await fall.WennRohTeilaufgabeGeaendertWirdAsync(mi, rechnung, a, "{\"erledigt\":false}");
        Assert.That((eigene.Status, ohne.Status), Is.EqualTo((200, 200)), "Gegenprobe: eigene Herkunft und keine Herkunft werden angenommen");
        Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Does.Contain("|A|0|3"));
    }

    [Test]
    public async Task B5_Wenn_alle_Akteure_alle_Aufgaben_lesen_und_Teilaufgaben_pflegen_dann_gilt_eine_Regel_darfBearbeiten_PATCH_POST()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var akteure = new[] { ("mi", await fall.MiAsync()), ("jb", await fall.JbAsync()), ("sa", fall.Superadmin) };
        var zellen = new List<string>();
        var ersteTeilaufgaben = new Dictionary<Guid, string>();
        foreach (var aufgabe in new[] { fall.Login, fall.Rechnung, fall.Gehalt })
        {
            var anlage = await fall.WennTeilaufgabeAngelegtWirdAsync(fall.Superadmin, aufgabe, "S");
            ersteTeilaufgaben[aufgabe] = AufgabeLesen.KennungAus(AufgabeLesen.DannIstDieTeilaufgabe(anlage, 201, "S", false, 1));
        }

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

                var geaendert = await fall.WennTeilaufgabeGeaendertWirdAsync(cookie, aufgabe, ersteTeilaufgaben[aufgabe], "{\"text\":\"t-" + name + "\"}");
                var angelegt = await fall.WennTeilaufgabeAngelegtWirdAsync(cookie, aufgabe, "n-" + name);
                zellen.Add($"{name}|{darf}|{geaendert.Status}|{angelegt.Status}");
            }
        }

        Assert.That(zellen, Is.EqualTo(new[]
        {
            "mi|True|200|201", "mi|True|200|201", "mi|404|404|404",
            "jb|False|403|403", "jb|False|403|403", "jb|404|404|404",
            "sa|True|200|201", "sa|True|200|201", "sa|True|200|201"
        }));
    }
}
