using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00042 K1 und K2 über den API-Treiber gegen das echte Programm; die Zeilen der Angriffsmatrix I0099 (A, B, C, E) stehen im Namen.
[TestFixture]
[Category("Akzeptanz")]
public sealed class AufgabeLesenTests
{
    private const string Marke = "Marke-Titel-99";

    [Test]
    public async Task K1_Wenn_mi_zwei_Aufgaben_liest_dann_nennt_die_Antwort_nur_Entwicklung_und_der_Superadmin_liest_beide_Boards()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();

        var eins = AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(mi, fall.Login.ToString()));
        var zweiAntwort = await fall.WennGelesenWirdAsync(mi, fall.Rechnung.ToString());
        var zwei = AufgabeLesen.DannIstGelesen(zweiAntwort);
        var zweiAlsSuperadmin = AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(fall.Superadmin, fall.Rechnung.ToString()));

        Assert.That(AufgabeLesen.Felder(eins), Is.EqualTo(new[] { "abhaengigkeiten", "ansichten", "beschreibung", "boards", "commits", "darfBearbeiten", "faellig", "fortschritt", "herkunft", "id", "klasse", "klassen", "labels", "nummer", "reservierung", "signale",
            "teilaufgaben", "titel", "version", "zustaendige" }), "B8, R00043 K3, R00045 (klasse, labels, faellig, klassen), R00047 B0538, R00050 B0588, R00051 B0602, R00145 B1487");
        Assert.That(eins.GetProperty("reservierung").ValueKind, Is.EqualTo(JsonValueKind.Null), "ohne Reservierung ausdrücklich null");
        Assert.That(eins.GetProperty("teilaufgaben").GetRawText(), Is.EqualTo("[]"), "ohne Teilaufgaben eine leere Liste");
        Assert.That(eins.GetProperty("herkunft").GetRawText(), Is.EqualTo("[]"), "ohne Herkunft eine leere Liste");
        Assert.That(eins.GetProperty("commits").GetRawText(), Is.EqualTo("[]"), "ohne Commit-Verweis eine leere Liste");
        Assert.That(eins.GetProperty("signale").GetRawText(), Is.EqualTo("[]"), "ohne Signal eine leere Liste");
        Assert.That(eins.GetProperty("id").GetString(), Is.EqualTo(fall.Login.ToString()));
        Assert.That(eins.GetProperty("nummer").GetRawText(), Is.EqualTo("{\"art\":\"eigen\",\"kreis\":\"entwicklung\",\"nummer\":1,\"anzeige\":\"entwicklung#1\"}"));
        Assert.That(eins.GetProperty("titel").GetString(), Is.EqualTo("Login reparieren"));
        Assert.That(eins.GetProperty("zustaendige").GetRawText(), Is.EqualTo("[{\"kuerzel\":\"mi\",\"name\":\"Mira Imhof\",\"stillgelegt\":false}]"));
        var board = eins.GetProperty("boards").EnumerateArray().Single();
        Assert.That(AufgabeLesen.Felder(board), Is.EqualTo(new[] { "slug", "spalte", "titel" }));
        Assert.That(AufgabeLesen.Felder(board.GetProperty("spalte")), Is.EqualTo(new[] { "id", "name" }));
        Assert.That((board.GetProperty("slug").GetString(), board.GetProperty("titel").GetString(), board.GetProperty("spalte").GetProperty("name").GetString()),
            Is.EqualTo(("entwicklung", "Entwicklung", "In Arbeit")));
        Assert.That(eins.GetProperty("ansichten").GetRawText(), Is.EqualTo("[\"inhalt\",\"zeiten\",\"details\",\"verlauf\"]"));
        Assert.That(zwei.GetProperty("boards").GetArrayLength(), Is.EqualTo(1));
        Assert.That(zwei.GetProperty("zustaendige").GetArrayLength(), Is.Zero);
        Assert.That(zweiAntwort.Inhalt, Does.Not.Contain("Personal").And.Not.Contain("personal"));
        var sichtbareBoards = zwei.GetProperty("boards").EnumerateArray();
        var sichtbareSpaltenIds = sichtbareBoards.Select(eintrag => eintrag.GetProperty("spalte").GetProperty("id").GetInt32()).ToArray();
        Assert.That(sichtbareSpaltenIds, Does.Not.Contain(fall.SpalteInArbeitVonPersonal), "keine Spalten-Id von Personal");
        Assert.That(zweiAlsSuperadmin.GetProperty("boards").EnumerateArray().Select(eintrag => eintrag.GetProperty("titel").GetString()),
            Is.EqualTo(new[] { "Entwicklung", "Personal" }));
        Assert.That(zweiAlsSuperadmin.GetProperty("boards")[1].GetProperty("spalte").GetProperty("id").GetInt32(), Is.EqualTo(fall.SpalteInArbeitVonPersonal),
            "Positivkontrolle der Spalten-Suche");
    }

    [Test]
    public async Task K2_B1_C2_C3_Wenn_jb_eine_fremde_und_eine_unbekannte_Aufgabe_liest_dann_sind_beide_404_Byte_fuer_Byte_gleich()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var jb = await fall.JbAsync();
        var mi = await fall.MiAsync();
        var unbekannt = Guid.NewGuid().ToString();
        string[] varianten =
        [
            fall.Gehalt.ToString(), unbekannt, fall.Gehalt.ToString().ToUpperInvariant(), unbekannt.ToUpperInvariant(),
            "00000000-0000-0000-0000-000000000000", "ffffffff-ffff-ffff-ffff-ffffffffffff"
        ];

        var antworten = new List<Apiantwort>();
        foreach (var leser in new[] { jb, mi })
        {
            foreach (var kennung in varianten)
            {
                antworten.Add(await fall.WennGelesenWirdAsync(leser, kennung));
            }
        }

        foreach (var antwort in antworten)
        {
            AufgabeLesen.DannWurdeAbgewiesen(antwort, 404, "aufgabe.nicht-gefunden");
            Assert.That(AufgabeLesen.Koerper(antwort), Is.EqualTo(AufgabeLesen.NichtGefunden));
            Assert.That(AufgabeLesen.VergleichbareKopfzeilen(antwort), Is.EqualTo(AufgabeLesen.VergleichbareKopfzeilen(antworten[0])));
        }

        var klein = AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(mi, fall.Login.ToString()));
        var gross = await fall.WennGelesenWirdAsync(mi, fall.Login.ToString().ToUpperInvariant());
        var gemischt = await fall.WennGelesenWirdAsync(mi, "" + fall.Login.ToString()[..18].ToUpperInvariant() + fall.Login.ToString()[18..]);
        Assert.That(gross.Inhalt, Is.EqualTo(klein.GetRawText()));
        Assert.That(gemischt.Inhalt, Is.EqualTo(klein.GetRawText()));
        AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(jb, fall.Login.ToString()));
    }

    [TestCase("abc")]
    [TestCase("ohne-bindestriche")]
    [TestCase("mit-klammern")]
    [TestCase("37-zeichen")]
    [TestCase("%20vorne")]
    [TestCase("hinten%0A")]
    [TestCase("vollbreite-ziffer")]
    [TestCase("lang")]
    public async Task K2_C1_Wenn_mi_eine_Kennung_anderer_Form_liest_dann_ist_es_400_ohne_Echo_und_ohne_Lesen(string variante)
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var kennung = variante switch
        {
            "abc" => "abc",
            "ohne-bindestriche" => fall.Login.ToString("N"),
            "mit-klammern" => Uri.EscapeDataString(fall.Login.ToString("B")),
            "37-zeichen" => fall.Login + "0",
            "%20vorne" => "%20" + fall.Login,
            "hinten%0A" => fall.Login + "%0A",
            "vollbreite-ziffer" => Uri.EscapeDataString(fall.Login.ToString()[..35] + "０"),
            "lang" => fall.Login + new string('a', 4000),
            _ => throw new ArgumentOutOfRangeException(nameof(variante))
        };

        var antwort = await fall.WennGelesenWirdAsync(mi, kennung);
        AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(mi, fall.Login.ToString()));

        AufgabeLesen.DannWurdeAbgewiesen(antwort, 400, "aufgabe.ungueltig");
        var lesezeilen = await fall.LesezeilenAsync(1);
        Assert.That(lesezeilen, Has.Count.EqualTo(1), "nur die Positivkontrolle liest; die ungültige Form erreicht die Datenbank nicht");
        Assert.That(lesezeilen[0].Text("ergebnis"), Is.EqualTo("gelesen"));
    }

    [Test]
    public async Task K2_A1_A3_A5_Wenn_ohne_Sitzung_mit_Key_oder_unter_Passwortpflicht_gelesen_wird_dann_kommt_die_Abweisung_vor_Form_und_Datenbank()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var key = await fall.GegebenMiHatEinenKeyAsync();
        var mi = await fall.MiAsync();
        var pflicht = await fall.GegebenJbStehtUnterPasswortpflichtAsync();
        var bestand = await fall.BestandAsync();
        string[] kennungen = [fall.Login.ToString(), Guid.NewGuid().ToString(), "abc"];

        foreach (var kennung in kennungen)
        {
            AufgabeLesen.DannWurdeAbgewiesen(await fall.WennGelesenWirdAsync(null, kennung), 401, "anmeldung.erforderlich");
            AufgabeLesen.DannWurdeAbgewiesen(await fall.WennGelesenWirdAsync("__Host-kanbanE-sitzung=kaputt", kennung), 401, "anmeldung.erforderlich");
            AufgabeLesen.DannWurdeAbgewiesen(await fall.WennGelesenWirdAsync(mi, kennung, "Bearer kE_erfunden"), 401, "anmeldung.erforderlich");
            AufgabeLesen.DannWurdeAbgewiesen(await fall.WennGelesenWirdAsync(pflicht, kennung), 403, "passwort.wechsel-erforderlich");
        }

        Assert.That(await fall.BestandAsync(), Is.EqualTo(bestand));
        Assert.That(fall.Lesezeilen(), Is.Empty, "keine Abweisung erreicht den Leseweg");
        foreach (var kennung in kennungen)
        {
            AufgabeLesen.DannAntwortetDerKeyWieDieSitzung(await fall.WennGelesenWirdAsync(null, kennung, key), await fall.WennGelesenWirdAsync(mi, kennung),
                $"I0031: Leseweg mit Key wie mit der Sitzung ({kennung})");
        }

        AufgabeLesen.DannIstGelesen(await fall.WennGelesenWirdAsync(mi, fall.Login.ToString()));
    }

    [Test]
    public async Task E1_E3_Wenn_gelesen_wird_dann_steht_je_Lesen_eine_Zeile_mit_Benutzer_Aufgabe_und_Ergebnis_aber_nie_der_Titel()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync(Marke);
        var superadmin = fall.Superadmin;
        var jb = await fall.JbAsync();

        var gelesen = await fall.WennGelesenWirdAsync(superadmin, fall.Gehalt.ToString());
        await fall.WennGelesenWirdAsync(jb, fall.Gehalt.ToString());
        await fall.WennGelesenWirdAsync(jb, "Marke-Pfad-99");

        Assert.That(gelesen.Inhalt, Does.Contain(Marke), "Positivkontrolle: die Marke steht im gelesenen Wert");
        var zeilen = await fall.LesezeilenAsync(2);
        Assert.That(zeilen.Select(zeile => (zeile.Text("aufgabeid"), zeile.Text("ergebnis"), zeile.Text("zugang"))), Is.EqualTo(new[]
        {
            (fall.Gehalt.ToString(), "gelesen", "sitzung"),
            (fall.Gehalt.ToString(), "nicht-gefunden", "sitzung")
        }));
        Assert.That(zeilen[1].Text("benutzerid"), Is.EqualTo((await fall.BenutzerIdAsync("jb")).ToString(System.Globalization.CultureInfo.InvariantCulture)));
        Assert.That(fall.GanzesProtokoll(), Has.None.Contains(Marke).And.None.Contains("Marke-Tit"));
    }

    [Test]
    public async Task A6_Wenn_eine_andere_Methode_die_Aufgabe_ruft_dann_ist_es_der_unbekannte_Weg_und_nichts_aendert_sich()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var bestand = await fall.BestandAsync();
        var anlage = JsonSerializer.Serialize(new { titel = "Per Pfad", board = "entwicklung" });

        // PATCH ist seit R00043 der Änderungsweg: ein Körper mit fremden Feldern ist dort 400, nie eine Änderung.
        var patch = await fall.WennMitMethodeGerufenWirdAsync(HttpMethod.Patch, mi, fall.Login.ToString(), anlage);
        AufgabeLesen.DannWurdeAbgewiesen(patch, 400, "anfrage.ungueltig");
        foreach (var methode in new[] { HttpMethod.Post, HttpMethod.Put, HttpMethod.Delete })
        {
            var antwort = await fall.WennMitMethodeGerufenWirdAsync(methode, mi, fall.Login.ToString(), anlage);
            Assert.That(antwort.Status, Is.EqualTo(405), $"{methode}: fremde Methoden sind 405 (R00066), nie 2xx");
            Assert.That(FalscheMethode.AllowVon(antwort), Is.EqualTo("GET, PATCH"), methode.Method);
            Assert.That(antwort.Inhalt, Does.Not.Contain("Login"), methode.Method);
            var ohneSitzung = await fall.WennMitMethodeGerufenWirdAsync(methode, null, fall.Login.ToString());
            Assert.That(ohneSitzung.Status, Is.EqualTo(401), $"{methode} ohne Sitzung");
        }

        var mitUeberschreibung = await fall.WennGelesenWirdAsync(mi, fall.Login.ToString() + "?_method=DELETE",
            zusatzkoepfe: [new("X-HTTP-Method-Override", "DELETE"), new("X-Method-Override", "DELETE")]);
        AufgabeLesen.DannIstGelesen(mitUeberschreibung);
        Assert.That(await fall.BestandAsync(), Is.EqualTo(bestand));
    }

    [Test]
    public async Task A7_A8_Wenn_der_Pfad_verbogen_wird_dann_liefert_keine_Variante_die_Aufgabe_ohne_Ausweis_oder_eine_fremde_Aufgabe()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync(Marke);
        var mi = (await fall.MiAsync()).Split(';')[0];
        string[] pfade(Guid t) =>
        [
            $"//api/aufgaben/{t}", $"/api//aufgaben/{t}", $"/api/aufgaben//{t}", $"/API/AUFGABEN/{t}", $"/api/aufgaben/{t}/",
            $"/api/aufgaben/{t}/.", $"/api/aufgaben/{t}/..", $"/api/aufgaben/{t}.json", $"/api/aufgaben/{t};x", $"/api/aufgaben/{t}%2f",
            $"/api/aufgaben/{t}%00", $"/%61pi/aufgaben/{t}", $"/api/./aufgaben/{t}", $"/api/boards/x/../../aufgaben/{t}",
            $"/api/aufgaben/%3C{t}%3E", $"/api/aufgaben/{t.ToString().Replace("-", "%2D", StringComparison.Ordinal)}"
        ];

        foreach (var pfad in pfade(fall.Gehalt))
        {
            var ohne = await fall.WennRohGelesenWirdAsync(pfad);
            var hatPunktsegment = System.Text.RegularExpressions.Regex.IsMatch(pfad, @"/\.{1,2}(/|$)");
            var erwartet = pfad.StartsWith("//", StringComparison.Ordinal) ? 404 : pfad.Contains("%00", StringComparison.Ordinal) ? 400 : 401;
            if (hatPunktsegment)
            {
                erwartet = 400;
                Assert.That(System.Text.Encoding.UTF8.GetString(ohne.Koerper), Is.EqualTo("{\"fehler\":\"pfad.ungueltig\"}"), pfad);
            }

            Assert.That(ohne.Status, Is.EqualTo(erwartet), pfad);
            Assert.That(System.Text.Encoding.UTF8.GetString(ohne.Koerper), Does.Not.Contain(Marke), pfad);
            var alsMi = await fall.WennRohGelesenWirdAsync(pfad, "Cookie: " + mi);
            Assert.That(alsMi.Status, Is.Not.EqualTo(200), pfad);
            if (hatPunktsegment)
            {
                Assert.That((alsMi.Status, System.Text.Encoding.UTF8.GetString(alsMi.Koerper)), Is.EqualTo((400, "{\"fehler\":\"pfad.ungueltig\"}")), pfad);
            }

            Assert.That(System.Text.Encoding.UTF8.GetString(alsMi.Koerper), Does.Not.Contain(Marke), pfad);
        }

        var positiv = await fall.WennRohGelesenWirdAsync($"/api/aufgaben/{fall.Login}", "Cookie: " + mi);
        Assert.That(positiv.Status, Is.EqualTo(200), "Positivkontrolle: derselbe Rohweg liest die sichtbare Aufgabe");
        Assert.That(fall.Lesezeilen().Count(zeile => zeile.Text("ergebnis") == "gelesen"), Is.EqualTo(1));
    }

    [Test]
    public async Task A9_A11_C4_Wenn_Herkunft_Abfrage_oder_Koerper_etwas_anderes_verlangen_dann_bleibt_die_Antwort_dieselbe()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var bezug = await fall.WennGelesenWirdAsync(mi, fall.Rechnung.ToString());
        AufgabeLesen.DannIstGelesen(bezug);
        string[] abfragen =
        [
            "?board=personal", "?boards=alle", "?alle=true", "?benutzer=sa", "?istSuperadmin=true", "?sichtbar=false", "?callback=f",
            $"?guid={fall.Gehalt}", $"?id={fall.Gehalt}"
        ];

        foreach (var abfrage in abfragen)
        {
            var antwort = await fall.WennGelesenWirdAsync(mi, fall.Rechnung + abfrage);
            Assert.That(antwort.Inhalt, Is.EqualTo(bezug.Inhalt), abfrage);
        }

        var fremd = await fall.WennGelesenWirdAsync(mi, fall.Rechnung.ToString(), herkunft: "https://boese.example", accept: "text/html",
            zusatzkoepfe: [new("Sec-Fetch-Site", "cross-site"), new("X-Forwarded-User", "sa")]);
        Assert.That(fremd.Inhalt, Is.EqualTo(bezug.Inhalt));
        Assert.That(fremd.Kopfzeilen, Has.None.StartsWith("access-control-"));
        Assert.That(fremd.Kopfzeilen, Has.Some.StartsWith("content-type: application/json"));
        Assert.That(fremd.Kopfzeilen, Has.Some.EqualTo("x-content-type-options: nosniff"));
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennGelesenWirdAsync(mi, $"{fall.Gehalt}?guid={fall.Login}"), 404, "aufgabe.nicht-gefunden");
    }
}
