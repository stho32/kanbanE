using System.Text;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00171 (Angriffsmatrix I0096 K1, K4, A1, A2, A5, A7, B1, B2, B6, B8, C3, C7): die Tür des Wegs POST /api/aufgaben/mehrere über HTTP gegen das echte Programm.
// Wo der Einzelweg das Orakel ist, steht er daneben.
[TestFixture]
[Category("Akzeptanz")]
public sealed class ListeAnlegenWegTests
{
    private const string Marke = "ZZ-Marke-I0096";

    [Test]
    public async Task K1_Wenn_mi_drei_Zeilen_sendet_dann_201_mit_der_Form_der_Antwort_und_Nummern_in_Zeilenfolge()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var vorher = await fall.AufgabenGesamtAsync();

        var antwort = await fall.WennEineListeGesendetWirdAsync(mi, AufgabeLesen.Liste("entwicklung", "A", "B", "C"));

        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(json.RootElement.EnumerateObject().Select(feld => feld.Name).Order(), Is.EqualTo(new[] { "aufgaben", "board", "spalte" }), "nur die erlaubten Felder (B8)");
        Assert.That(json.RootElement.GetProperty("board").GetString(), Is.EqualTo("entwicklung"));
        Assert.That(json.RootElement.GetProperty("spalte").EnumerateObject().Select(feld => feld.Name).Order(), Is.EqualTo(new[] { "id", "name" }));
        var zeilen = json.RootElement.GetProperty("aufgaben").EnumerateArray().ToArray();
        Assert.That(zeilen.Select(zeile => zeile.GetProperty("titel").GetString()), Is.EqualTo(new[] { "A", "B", "C" }));
        Assert.That(zeilen.Select(zeile => zeile.GetProperty("neu").GetBoolean()), Is.All.True);
        Assert.That(zeilen[0].EnumerateObject().Select(feld => feld.Name).Order(), Is.EqualTo(new[] { "id", "neu", "nummer", "titel" }));
        var nummern = zeilen.Select(zeile => zeile.GetProperty("nummer").GetProperty("nummer").GetInt64()).ToArray();
        Assert.That(nummern[1], Is.EqualTo(nummern[0] + 1));
        Assert.That(nummern[2], Is.EqualTo(nummern[0] + 2));
        Assert.That(antwort.Kopfzeilen.Any(zeile => zeile.Equals("cache-control: no-store", StringComparison.OrdinalIgnoreCase)), Is.True, "Cache-Control: no-store");
        Assert.That(await fall.AufgabenGesamtAsync(), Is.EqualTo(vorher + 3));
    }

    [Test]
    public async Task K4_Wenn_der_Superadmin_sendet_dann_wie_am_Einzelweg()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var einzel = await fall.WennEineAufgabeEinzelAngelegtWirdAsync(fall.Superadmin, "Einzel");

        var liste = await fall.WennEineListeGesendetWirdAsync(fall.Superadmin, AufgabeLesen.Liste("entwicklung", "A"));

        Assert.That(einzel.Status, Is.EqualTo(201), einzel.Inhalt);
        Assert.That(liste.Status, Is.EqualTo(einzel.Status), liste.Inhalt);
    }

    [Test]
    public async Task A1_Wenn_kein_Ausweis_kommt_dann_401_byte_gleich_dem_Einzelweg_und_nichts_entsteht()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var vorher = await fall.AufgabenGesamtAsync();
        var einzel = await fall.WennEineAufgabeEinzelAngelegtWirdAsync(null, "x");

        var ohne = await fall.WennEineListeGesendetWirdAsync(null, AufgabeLesen.Liste("entwicklung", "A"));
        var kaputt = await fall.WennEineListeGesendetWirdAsync(null, "{kaputt", autorisierung: "Bearer ");
        var erfunden = await fall.WennEineListeGesendetWirdAsync(null, AufgabeLesen.Liste("entwicklung", "A"), autorisierung: "Bearer kanbane_erfunden");

        Assert.That(einzel.Status, Is.EqualTo(401));
        Assert.That(new[] { ohne, kaputt, erfunden }.Select(antwort => (antwort.Status, antwort.Inhalt)), Is.All.EqualTo((einzel.Status, einzel.Inhalt)));
        Assert.That(await fall.AufgabenGesamtAsync(), Is.EqualTo(vorher));
    }

    [TestCase("text/plain")]
    [TestCase("application/xml")]
    [TestCase("application/json; charset=latin1")]
    [TestCase(null)]
    public async Task A5_Wenn_der_Inhaltstyp_nicht_Json_ist_dann_415_und_nichts_entsteht(string? inhaltstyp)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var vorher = await fall.AufgabenGesamtAsync();

        var antwort = await fall.WennEineListeGesendetWirdAsync(mi, AufgabeLesen.Liste("entwicklung", Marke), inhaltstyp);

        Assert.That(antwort.Status, Is.EqualTo(415), antwort.Inhalt);
        Assert.That(await fall.AufgabenGesamtAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task A5_Wenn_der_Inhaltstyp_utf8_genannt_ist_dann_201()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();

        var antwort = await fall.WennEineListeGesendetWirdAsync(await fall.MiAsync(), AufgabeLesen.Liste("entwicklung", "A"), "application/json;charset=utf-8");

        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
    }

    [Test]
    public async Task B1_B2_Wenn_das_Recht_fehlt_dann_ist_die_Antwort_fuer_jede_Zeilenvariante_byte_gleich_dem_Einzelweg()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var jb = await fall.JbAsync();
        var mi = await fall.MiAsync();
        var vorher = await fall.AufgabenGesamtAsync();
        var einzelEingeladen = await fall.WennEineAufgabeEinzelAngelegtWirdAsync(jb, "x");
        var einzelUnsichtbar = await fall.WennEineAufgabeEinzelAngelegtWirdAsync(mi, "x", "personal");
        var einzelUnbekannt = await fall.WennEineAufgabeEinzelAngelegtWirdAsync(mi, "x", "gibt-es-nicht");
        var varianten = new[]
        {
            "\"A\"", "\"" + new string('x', 201) + "\"", "42", "{\"titel\":\"A\",\"key\":\"x\"}", "{\"titel\":\"A\",\"klasse\":\"nie\"}", "{\"titel\":\"A\",\"zustaendige\":[\"nobody\"]}"
        };

        foreach (var zeile in varianten)
        {
            var eingeladen = await fall.WennEineListeGesendetWirdAsync(jb, $"{{\"board\":\"entwicklung\",\"spalte\":999,\"aufgaben\":[{zeile}]}}");
            var unsichtbar = await fall.WennEineListeGesendetWirdAsync(mi, $"{{\"board\":\"personal\",\"spalte\":999,\"aufgaben\":[{zeile}]}}");
            var unbekannt = await fall.WennEineListeGesendetWirdAsync(mi, $"{{\"board\":\"gibt-es-nicht\",\"spalte\":999,\"aufgaben\":[{zeile}]}}");
            Assert.That((eingeladen.Status, eingeladen.Inhalt), Is.EqualTo((einzelEingeladen.Status, einzelEingeladen.Inhalt)), zeile);
            Assert.That((unsichtbar.Status, unsichtbar.Inhalt), Is.EqualTo((einzelUnsichtbar.Status, einzelUnsichtbar.Inhalt)), zeile);
            Assert.That((unbekannt.Status, unbekannt.Inhalt), Is.EqualTo((einzelUnbekannt.Status, einzelUnbekannt.Inhalt)), zeile);
        }

        Assert.That(einzelEingeladen.Status, Is.EqualTo(403));
        Assert.That(new[] { einzelUnsichtbar.Status, einzelUnbekannt.Status }, Is.All.EqualTo(404));
        Assert.That(await fall.AufgabenGesamtAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task A2_Wenn_jb_unter_Passwortpflicht_sendet_dann_wie_am_Einzelweg_und_nichts_entsteht()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var jb = await fall.GegebenJbStehtUnterPasswortpflichtAsync();
        var vorher = await fall.AufgabenGesamtAsync();

        var einzel = await fall.WennEineAufgabeEinzelAngelegtWirdAsync(jb, "x");
        var liste = await fall.WennEineListeGesendetWirdAsync(jb, AufgabeLesen.Liste("entwicklung", "A"));

        Assert.That(einzel.Inhalt, Does.Contain("passwort.wechsel-erforderlich"));
        Assert.That((liste.Status, liste.Inhalt), Is.EqualTo((einzel.Status, einzel.Inhalt)));
        Assert.That(await fall.AufgabenGesamtAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task B5_Wenn_ein_Key_sendet_dann_gilt_er_wie_die_Sitzung_seines_Benutzers()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var jbKey = await fall.GegebenJbHatEinenKeyAsync();
        var vorher = await fall.AufgabenGesamtAsync();

        var eingeladen = await fall.WennEineListeGesendetWirdAsync(null, AufgabeLesen.Liste("entwicklung", "A"), autorisierung: jbKey);
        var einzel = await fall.WennEineAufgabeEinzelAngelegtWirdAsync(null, "x", autorisierung: jbKey);

        Assert.That(einzel.Status, Is.EqualTo(403));
        Assert.That((eingeladen.Status, eingeladen.Inhalt), Is.EqualTo((einzel.Status, einzel.Inhalt)));
        Assert.That(await fall.AufgabenGesamtAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task A3_Wenn_der_Pfad_mit_anderer_Methode_oder_Override_gerufen_wird_dann_legt_nur_POST_an()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var vorher = await fall.AufgabenGesamtAsync();
        var koerper = AufgabeLesen.Liste("entwicklung", Marke);

        foreach (var methode in new[] { HttpMethod.Put, HttpMethod.Delete, HttpMethod.Patch })
        {
            var antwort = await fall.WennEineListeGesendetWirdAsync(mi, koerper, methode: methode);
            Assert.That(antwort.Status, Is.Not.EqualTo(201).And.Not.EqualTo(200).And.Not.EqualTo(500), methode.Method);
        }

        var override_ = await fall.WennEineListeGesendetWirdAsync(mi, koerper, zusatzkoepfe: [new("X-HTTP-Method-Override", "PATCH")]);
        Assert.That(override_.Status, Is.EqualTo(201), "der Kopf ist ohne Wirkung: POST bleibt das Anlegen");
        Assert.That(await fall.AufgabenGesamtAsync(), Is.EqualTo(vorher + 1), "genau die eine Anlage des POST");
    }

    [Test]
    public async Task C3_Wenn_der_Koerper_ueber_8_MiB_kommt_dann_413_und_nichts_entsteht()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var vorher = await fall.AufgabenGesamtAsync();
        var gross = Liste8MiB();

        var antwort = await fall.Instanz.LiefereKoerperAsync(Koerpertransport.Gestueckelt(AufgabeLesen.Listenpfad, mi, $"{gross.Length:x}\r\n{gross}\r\n0\r\n\r\n", methode: "POST"));

        Assert.That(antwort.Status, Is.EqualTo(413), antwort.RohAntwort.Length > 400 ? antwort.RohAntwort[..400] : antwort.RohAntwort);
        Assert.That(antwort.Koerper.Trim(), Is.EqualTo("""{"fehler":"anfrage.zu-gross"}"""));
        Assert.That(await fall.AufgabenGesamtAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task C1_Wenn_5001_Zeilen_kommen_dann_400_sammel_zu_gross_ohne_eintrag_und_wenn_leer_sammel_leer()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();

        var zuViele = await fall.WennEineListeGesendetWirdAsync(mi, "{\"board\":\"entwicklung\",\"aufgaben\":[" + string.Join(',', Enumerable.Repeat("0", 5001)) + "]}");
        var leer = await fall.WennEineListeGesendetWirdAsync(mi, "{\"board\":\"entwicklung\",\"aufgaben\":[]}");

        Assert.That((zuViele.Status, zuViele.Inhalt.Trim()), Is.EqualTo((400, """{"fehler":"sammel.zu-gross"}""")));
        Assert.That((leer.Status, leer.Inhalt.Trim()), Is.EqualTo((400, """{"fehler":"sammel.leer"}""")));
    }

    [Test]
    public async Task C1_Wenn_Zeile_3_fehlerhaft_ist_dann_400_mit_dem_Index_2_und_nichts_entsteht()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var vorher = await fall.AufgabenGesamtAsync();

        var antwort = await fall.WennEineListeGesendetWirdAsync(await fall.MiAsync(), "{\"board\":\"entwicklung\",\"aufgaben\":[\"A\",\"B\",42,\"D\"]}");

        Assert.That((antwort.Status, antwort.Inhalt.Trim()), Is.EqualTo((400, """{"fehler":"anfrage.ungueltig","eintrag":2}""")));
        Assert.That(await fall.AufgabenGesamtAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task C7_Wenn_die_Endpunkte_gelesen_werden_dann_nennt_der_Weg_seine_Fehler_und_die_Beschreibung_bleibt_unter_den_Grenzen()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();

        var key = await fall.GegebenJbHatEinenKeyAsync();
        var kurz = await fall.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/endpunkte", Autorisierung: key, KoerperbytesLesen: true));
        var voll = await fall.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/endpunkte?format=voll", Autorisierung: key, KoerperbytesLesen: true));

        TestContext.Out.WriteLine($"Messung Kurzform {kurz.Koerperbytes.Length} Byte, Vollform {voll.Koerperbytes.Length} Byte (Grenzen 24576 und 49152; Meldeschwelle 46000)");
        Assert.That(kurz.Koerperbytes.Length, Is.LessThanOrEqualTo(Endpunktgrenzen.Kurzformschwelle));
        Assert.That(voll.Koerperbytes.Length, Is.LessThanOrEqualTo(Endpunktgrenzen.Vollform));
        var dokument = await fall.Instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/openapi.json", Autorisierung: key, KoerperbytesLesen: true));
        using var json = JsonDocument.Parse(dokument.Inhalt);
        var weg = json.RootElement.GetProperty("paths").GetProperty("/api/aufgaben/mehrere").GetProperty("post").GetRawText();
        Assert.That(weg, Does.Contain("sammel.zu-gross").And.Contain("sammel.leer").And.Contain("Eintragsfehler"));
        Assert.That(json.RootElement.GetProperty("paths").GetProperty("/api/aufgaben/mehrere").GetProperty("post").GetProperty("summary").GetString()!.Length, Is.LessThanOrEqualTo(170));
    }

    [Test]
    public async Task A6_Wenn_die_Herkunft_fremd_ist_dann_403_herkunft_unzulaessig_wie_am_Einzelweg_und_nichts_entsteht()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var vorher = await fall.AufgabenGesamtAsync();

        foreach (var herkunft in new[] { "https://boese.example", "null", "https://localhost:1" })
        {
            var einzel = await fall.WennEineAufgabeEinzelMitHerkunftAngelegtWirdAsync(mi, "x", herkunft);
            var liste = await fall.WennEineListeGesendetWirdAsync(mi, AufgabeLesen.Liste("entwicklung", Marke), herkunft: herkunft);

            Assert.That(einzel.Status, Is.EqualTo(403), $"{herkunft}: Positivkontrolle, der Einzelweg weist ab");
            Assert.That((liste.Status, liste.Inhalt), Is.EqualTo((einzel.Status, einzel.Inhalt)), herkunft);
        }

        Assert.That(await fall.AufgabenGesamtAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task A7_Wenn_zwei_Fehler_zugleich_vorliegen_dann_gewinnt_der_fruehere_der_Reihenfolge()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        var vorher = await fall.AufgabenGesamtAsync();
        var formfehler = "{\"board\":\"entwicklung\",\"aufgaben\":[42]}";

        var ohneAusweisUndKeinJson = await fall.WennEineListeGesendetWirdAsync(null, formfehler, "text/plain");
        var keinJsonUndZuViele = await fall.WennEineListeGesendetWirdAsync(mi, "{\"aufgaben\":[" + string.Join(',', Enumerable.Repeat("0", 5001)) + "]}", "text/plain");
        var wurzelUndKeinRecht = await fall.WennEineListeGesendetWirdAsync(jb, "{\"board\":\"entwicklung\",\"unbekannt\":1,\"aufgaben\":[\"A\"]}");
        var zuVieleUndKeinRecht = await fall.WennEineListeGesendetWirdAsync(jb, "{\"board\":\"entwicklung\",\"aufgaben\":[" + string.Join(',', Enumerable.Repeat("0", 5001)) + "]}");
        var keinRechtUndFormfehler = await fall.WennEineListeGesendetWirdAsync(jb, formfehler);
        var formfehlerAllein = await fall.WennEineListeGesendetWirdAsync(mi, formfehler);

        Assert.That(ohneAusweisUndKeinJson.Status, Is.EqualTo(401), "401 vor 415");
        Assert.That(keinJsonUndZuViele.Status, Is.EqualTo(415), "415 vor der Zählung");
        Assert.That(wurzelUndKeinRecht.Inhalt, Does.Contain("anfrage.ungueltig"), "die Wurzel hängt nur vom eigenen Körper ab (E3)");
        Assert.That(zuVieleUndKeinRecht.Inhalt, Does.Contain("sammel.zu-gross"), "die Zählung vor dem Recht");
        Assert.That(keinRechtUndFormfehler.Status, Is.EqualTo(403), "das Recht vor der Form der Zeilen");
        Assert.That(formfehlerAllein.Inhalt.Trim(), Is.EqualTo("""{"fehler":"anfrage.ungueltig","eintrag":0}"""));
        Assert.That(await fall.AufgabenGesamtAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task H1_Wenn_Listen_angelegt_und_abgewiesen_werden_dann_nennt_das_Protokoll_Art_und_Zahlen_aber_nie_einen_Titel()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();

        var gut = await fall.WennEineListeGesendetWirdAsync(mi, AufgabeLesen.Liste("entwicklung", $"{Marke}-Zebrafink-1", $"{Marke}-Zebrafink-2"));
        var ungueltig = await fall.WennEineListeGesendetWirdAsync(mi, $"{{\"board\":\"entwicklung\",\"aufgaben\":[\"{Marke}-Zebrafink-3\",{{\"titel\":\"{Marke}-Zebrafink-4\",\"klasse\":\"{Marke}-Zebrafink\"}}]}}");
        var ohneRecht = await fall.WennEineListeGesendetWirdAsync(jb, AufgabeLesen.Liste("entwicklung", $"{Marke}-Zebrafink-5"));
        var kaputt = await fall.WennEineListeGesendetWirdAsync(mi, $"{{\"board\":\"entwicklung\",\"aufgaben\":[\"{Marke}-Zebrafink-6\"");

        Assert.That((gut.Status, ungueltig.Status, ohneRecht.Status, kaputt.Status), Is.EqualTo((201, 400, 403, 400)));
        var alle = fall.GanzesProtokoll();
        Assert.That(alle.Any(zeile => zeile.Contains("sammel.geschrieben", StringComparison.Ordinal) && zeile.Contains("anlegen", StringComparison.Ordinal)), Is.True, "Positivkontrolle: die Zeile der Anlage");
        Assert.That(alle.Any(zeile => zeile.Contains("sammel.abgewiesen", StringComparison.Ordinal)), Is.True, "Positivkontrolle: die Abweisung");
        Assert.That(alle.Where(zeile => zeile.Contains("Zebrafink", StringComparison.OrdinalIgnoreCase) || zeile.Contains(Marke, StringComparison.OrdinalIgnoreCase)), Is.Empty,
            "kein Wert aus dem Körper steht irgendwo im Protokoll");
    }

    private static string Liste8MiB()
    {
        var zeile = "\"" + new string('a', 190) + "\",";
        var rumpf = new StringBuilder("{\"board\":\"entwicklung\",\"aufgaben\":[");
        while (rumpf.Length <= 8 * 1024 * 1024)
        {
            rumpf.Append(zeile);
        }

        rumpf.Append("\"z\"]}");
        return rumpf.ToString();
    }
}
