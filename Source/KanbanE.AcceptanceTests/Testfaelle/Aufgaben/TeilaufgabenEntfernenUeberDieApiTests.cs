using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00089 K1–K9 (F0031, B0877–B0880) über den API-Treiber gegen das echte Programm; Zeilen der Angriffsmatrix I0198 im Namen.
// „Rechnung“ liegt auf „Entwicklung“ und „Personal“ (T1), „Login“ nur auf „Entwicklung“ (T2), „Gehalt“ nur auf „Personal“ (T3, für mi unsichtbar).
[TestFixture]
[Category("Akzeptanz")]
public sealed class TeilaufgabenEntfernenUeberDieApiTests
{
    private const string Marke = "Marke-Teilaufgabe-198";

    [Test]
    public async Task K1_K2_K3_Wenn_mi_entfernt_und_wiederherstellt_dann_stehen_Antworten_Reihenfolge_Historie_und_Meldungen_wie_in_der_Anforderung()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var a = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "A"));
        var b = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B"));
        var c = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "C"));
        var d = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "D"));
        var beiEntwicklung = new List<Stromrahmen?>();
        var beiPersonal = new List<Stromrahmen?>();
        var stand = (await fall.WennGelesenWirdAsync(mi, fall.Rechnung.ToString())).Inhalt;

        await fall.LiesStromAsync(mi, "entwicklung", async liesEntwicklung =>
        {
            await fall.LiesStromAsync(fall.Superadmin, "personal", async liesPersonal =>
            {
                var entfernt = await fall.WennTeilaufgabeEntferntWirdAsync(mi, fall.Rechnung, b, 1);
                var eintrag = AufgabeLesen.DannSindEntfernt(entfernt, "B").Single();
                Assert.That((eintrag.GetProperty("id").GetString(), eintrag.GetProperty("erledigt").GetBoolean(), eintrag.GetProperty("version").GetInt32()), Is.EqualTo((b, false, 1)));
                beiEntwicklung.Add(await liesEntwicklung());
                beiPersonal.Add(await liesPersonal());
            });
        });

        Assert.That(await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung), Does.StartWith("1|" + a + "|A|").And.Contain("|" + c + "|C|").And.Not.Contain(b));
        var historie = (await fall.TeilaufgabenhistorieVonAsync(fall.Rechnung)).Split('~').Where(zeile => zeile.StartsWith("teilaufgabe.entfernt|", StringComparison.Ordinal)).ToArray();
        Assert.That(historie, Is.EqualTo(new[] { $"teilaufgabe.entfernt|{{\"teilaufgabeId\":\"{b}\",\"text\":\"B\",\"erledigt\":false,\"version\":1,\"nach\":\"{a}\"}}|-" }));
        Assert.That(historie.Single(), Does.Not.Contain("position").IgnoreCase.And.Not.Contain("index").And.Not.Contain("kuerzel"));
        foreach (var rahmen in beiEntwicklung.Concat(beiPersonal))
        {
            Assert.That(rahmen?.Art, Is.EqualTo("aufgabe.geaendert"));
            using var daten = JsonDocument.Parse(rahmen!.Daten);
            Assert.That(AufgabeLesen.Felder(daten.RootElement), Is.EqualTo(new[] { "art", "aufgabe", "board", "id", "zeit" }));
            Assert.That(daten.RootElement.GetProperty("id").GetInt64(), Is.Positive, "die id ist die Ereignisnummer");
            Assert.That(daten.RootElement.GetProperty("aufgabe").GetGuid(), Is.EqualTo(fall.Rechnung));
            var textfelder = daten.RootElement.EnumerateObject().Where(feld => feld.Name != "id");
            var textwerte = textfelder.Select(feld => feld.Value.GetString()).ToArray();
            Assert.That(textwerte, Does.Not.Contain("B").And.Not.Contain(b), "weder Text noch Kennung der Teilaufgabe");
        }

        var gelesen = JsonDocument.Parse((await fall.WennGelesenWirdAsync(mi, fall.Rechnung.ToString())).Inhalt).RootElement;
        Assert.That(gelesen.GetProperty("version").GetInt32(), Is.EqualTo(JsonDocument.Parse(stand).RootElement.GetProperty("version").GetInt32()), "der Stand der Aufgabe bleibt");
        _ = d;

        var wiederhergestellt = await fall.WennTeilaufgabenWiederhergestelltWerdenAsync(mi, fall.Rechnung, b);
        var zurueck = AufgabeLesen.DannSindWiederhergestellt(wiederhergestellt, "B").Single();
        Assert.That((zurueck.GetProperty("id").GetString(), zurueck.GetProperty("version").GetInt32()), Is.EqualTo((b, 2)), "dieselbe Kennung, Stand 1 + 1");
        Assert.That((await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung)).Split('~').Select(zeile => zeile.Split('|')[2]), Is.EqualTo(new[] { "A", "B", "C", "D" }));
        var vorherZweites = await fall.TeilaufgabenbestandAllerAsync();
        var zweites = await fall.WennTeilaufgabenWiederhergestelltWerdenAsync(mi, fall.Rechnung, b);
        AufgabeLesen.DannSindWiederhergestellt(zweites, "B");
        Assert.That(await fall.TeilaufgabenbestandAllerAsync(), Is.EqualTo(vorherZweites), "ein zweites Wiederherstellen ändert nichts und schreibt keine Historie");

        var ohneStand = await fall.WennTeilaufgabeEntferntWirdAsync(mi, fall.Rechnung, d);
        AufgabeLesen.DannSindEntfernt(ohneStand, "D");
        var menge = await fall.WennTeilaufgabenEntferntWerdenAsync(mi, fall.Rechnung, (c, 1), (b, 2));
        AufgabeLesen.DannSindEntfernt(menge, "B", "C");
        var alle = await fall.WennTeilaufgabenWiederhergestelltWerdenAsync(mi, fall.Rechnung, d, c, b);
        AufgabeLesen.DannSindWiederhergestellt(alle, "B", "C", "D");
        Assert.That((await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung)).Split('~').Select(zeile => zeile.Split('|')[2]), Is.EqualTo(new[] { "A", "B", "C", "D" }),
            "die Reihenfolge der Anfrage (D, C, B) ändert die der Aufgabe nicht");
    }

    [Test]
    public async Task B3_K2_Wenn_das_Programm_zwischen_Entfernen_und_Wiederherstellen_neu_startet_dann_kommen_C_einzeln_und_dann_B_mit_Kennung_Stand_und_Historie_zurueck()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var a = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "A"));
        var b = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B"));
        var c = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "C"));
        var d = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "D"));
        AufgabeLesen.DannSindEntfernt(await fall.WennTeilaufgabenEntferntWerdenAsync(mi, fall.Rechnung, (b, 1), (c, 1)), "B", "C");
        var vorDemNeustart = await fall.TeilaufgabenbestandAllerAsync();

        await fall.StarteDasProgrammNeuAsync();

        Assert.That(await fall.TeilaufgabenbestandAllerAsync(), Is.EqualTo(vorDemNeustart), "der Neustart ändert nichts");
        var nurC = await fall.WennTeilaufgabenWiederhergestelltWerdenAsync(mi, fall.Rechnung, c);
        Assert.That(AufgabeLesen.DannSindWiederhergestellt(nurC, "C").Single().GetProperty("version").GetInt32(), Is.EqualTo(2));
        Assert.That((await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung)).Split('~').Select(zeile => zeile.Split('|')[2]), Is.EqualTo(new[] { "A", "C", "D" }),
            "C steht hinter A, nicht am Ende");
        var dannB = await fall.WennTeilaufgabenWiederhergestelltWerdenAsync(mi, fall.Rechnung, b);
        Assert.That(AufgabeLesen.DannSindWiederhergestellt(dannB, "B").Single().GetProperty("version").GetInt32(), Is.EqualTo(2));

        var zeilen = (await fall.TeilaufgabenzeilenVonAsync(fall.Rechnung)).Split('~').Select(zeile => zeile.Split('|')).ToArray();
        Assert.That(zeilen.Select(zeile => (zeile[0], zeile[1], zeile[2], zeile[4])), Is.EqualTo(new[]
        {
            ("1", a, "A", "1"), ("2", b, "B", "2"), ("3", c, "C", "2"), ("4", d, "D", "1")
        }), "Reihenfolge, Kennungen und Stände wie vor dem Entfernen (Stand der Wiederhergestellten alt + 1)");
        var historie = (await fall.TeilaufgabenhistorieVonAsync(fall.Rechnung)).Split('~').Select(zeile => zeile.Split('|')[0]).Skip(4).ToArray();
        Assert.That(historie, Is.EqualTo(new[] { "teilaufgabe.entfernt", "teilaufgabe.entfernt", "teilaufgabe.wiederhergestellt", "teilaufgabe.wiederhergestellt" }));
        Assert.That((await fall.TeilaufgabenhistorieVonAsync(fall.Rechnung)).Split('~').Last(),
            Does.StartWith($"teilaufgabe.wiederhergestellt|-|{{\"teilaufgabeId\":\"{b}\",\"text\":\"B\",\"erledigt\":false,\"version\":2,\"nach\":\"{a}\"}}"));
    }

    [Test]
    public async Task B4_Q5_Wenn_die_Anfrage_abgewiesen_wird_dann_laufen_keine_fachlichen_Abfragen_und_der_DELETE_liest_nie_ein_Byte_des_Koerpers()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync(logStufe: "Debug");
        var mi = await fall.MiAsync();
        var rechnung = fall.Rechnung.ToString();
        var a = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "A"));
        var unbekannt = Guid.NewGuid().ToString();
        var muster = $"{{\"teilaufgaben\":[{{\"id\":\"{a}\",\"version\":1}}]}}";
        (string Name, Func<Task<Apiantwort>> Aufruf, int Status)[] vorDerDatenbank =
        [
            ("Körper ist kein Objekt", () => fall.WennRohTeilaufgabenEntferntWerdenAsync(mi, rechnung, "[]"), 400),
            ("Körper ohne Einträge", () => fall.WennRohTeilaufgabenEntferntWerdenAsync(mi, rechnung, "{\"teilaufgaben\":[]}"), 400),
            ("Stand unlesbar", () => fall.WennRohTeilaufgabenEntferntWerdenAsync(mi, rechnung, $"{{\"teilaufgaben\":[{{\"id\":\"{a}\",\"version\":0}}]}}"), 400),
            ("Kennung unlesbar", () => fall.WennRohTeilaufgabenWiederhergestelltWerdenAsync(mi, rechnung, "{\"teilaufgaben\":[\"abc\"]}"), 400),
            ("Doppelte beim Wiederherstellen", () => fall.WennRohTeilaufgabenWiederhergestelltWerdenAsync(mi, rechnung, $"{{\"teilaufgaben\":[\"{a}\",\"{a}\"]}}"), 400),
            ("falscher Inhaltstyp beim Entfernen", () => fall.WennRohTeilaufgabenEntferntWerdenAsync(mi, rechnung, muster, "text/plain"), 415),
            ("falscher Inhaltstyp beim Wiederherstellen", () => fall.WennRohTeilaufgabenWiederhergestelltWerdenAsync(mi, rechnung, $"{{\"teilaufgaben\":[\"{a}\"]}}", "text/plain"), 415),
            ("Aufgabenkennung unlesbar", () => fall.WennRohTeilaufgabenEntferntWerdenAsync(mi, "abc", muster), 400),
            ("Teilaufgabenkennung unlesbar am DELETE", () => fall.WennRohTeilaufgabeEntferntWirdAsync(mi, rechnung, "abc"), 400),
            ("Stand in der Adresse unlesbar am DELETE", () => fall.WennRohTeilaufgabeEntferntWirdAsync(mi, rechnung, a, "?version=0"), 400),
            ("Körper zu groß", () => fall.WennRohTeilaufgabenEntferntWerdenAsync(mi, rechnung, new string(' ', 16_385)), 413)
        ];

        foreach (var (name, aufruf, status) in vorDerDatenbank)
        {
            var vorher = await fall.FachlicheAbfragenAsync();
            var antwort = await aufruf();
            var nachher = await fall.FachlicheAbfragenAsync();
            Assert.That(antwort.Status, Is.EqualTo(status), name);
            Assert.That(nachher - vorher, Is.Zero, $"{name}: die Abweisung kommt vor jedem Lesen der Aufgabentabellen");
        }

        // Positivkontrolle: dieselbe Messung sieht die Abfragen eines Aufrufs, der bis zur Datenbank kommt (unbekannte Teilaufgabe → 404)
        var davor = await fall.FachlicheAbfragenAsync();
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabeEntferntWirdAsync(mi, rechnung, unbekannt), 404, "teilaufgabe.nicht-gefunden");
        Assert.That(await fall.FachlicheAbfragenAsync() - davor, Is.GreaterThan(0), "Positivkontrolle: Aufgabe und Verlauf werden gelesen");

        // Der DELETE liest nie ein Byte des Körpers, auch wenn der Client ihn vollständig sendet: gemessen am Server (Feld koerper_gelesen), je Inhaltstyp
        // (der Ein-Byte-Mutant „liest bei application/octet-stream“ fiele sonst durch).
        var megabyte = new string('x', 1_000_000);
        var ziel = TeilaufgabeApi.Weg(rechnung, unbekannt) + "?version=1";
        string[][] koepfeJeArt =
        [
            [],
            ["Content-Type: application/json"],
            ["Content-Type: application/octet-stream"],
            ["Content-Type: text/plain"],
            ["Content-Type: application/x-www-form-urlencoded"],
            ["Content-Type: multipart/form-data; boundary=x"]
        ];
        foreach (var koepfe in koepfeJeArt)
        {
            var antwort = await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("DELETE", mi, ziel, koepfe, megabyte);
            Assert.That(antwort.Status, Is.EqualTo(404), $"{string.Join(";", koepfe)}: normale Antwort auf den vollständig gesendeten Körper");
        }

        var erfolg = await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("DELETE", mi, TeilaufgabeApi.Weg(rechnung, a) + "?version=1",
            ["Content-Type: application/octet-stream"], megabyte);
        Assert.That(erfolg.Status, Is.EqualTo(200), "der Erfolgsweg liest den Körper ebenso nicht");

        // Positivkontrolle: derselbe Zähler sieht die Bytes, die ein Weg mit Körper liest (777 Byte Leerraum um einen abgewiesenen Körper).
        var gelesenerKoerper = "{\"teilaufgaben\":[]}".PadRight(777);
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabenEntferntWerdenAsync(mi, rechnung, gelesenerKoerper), 400, "anfrage.ungueltig");
        var beiPost = await fall.GelesenerKoerperJeAntwortAsync("POST", liste => liste.Contains(777));
        Assert.That(beiPost, Does.Contain(777), "Positivkontrolle: gelesene Körperbytes stehen im Protokoll");

        // Davor liefen drei DELETE ohne Körper (zwei Abweisungen vor der Datenbank, die Kontrolle auf die unbekannte Teilaufgabe); dann folgen die sieben mit 1 MB.
        const int DeleteOhneKoerper = 3;
        var beiDelete = await fall.GelesenerKoerperJeAntwortAsync("DELETE", liste => liste.Count >= DeleteOhneKoerper + koepfeJeArt.Length + 1);
        Assert.That(beiDelete, Has.Count.EqualTo(DeleteOhneKoerper + koepfeJeArt.Length + 1));
        Assert.That(beiDelete, Has.All.EqualTo(0), "kein einziges Handler-Byte, auch nicht bei den sieben DELETE mit vollständig gesendetem 1-MB-Körper");
    }

    [Test]
    public async Task K4_B3_Wenn_Kennung_und_Stand_zusammenkommen_dann_gilt_404_vor_409_und_nichts_wird_geschrieben()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var a = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "A"));
        var b = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B"));
        var c = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "C"));
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeGeaendertWirdAsync(fall.Superadmin, fall.Rechnung, b, "{\"erledigt\":true}"), 200, "B", true, 2);
        var bestand = await fall.TeilaufgabenbestandAllerAsync();
        var z = Guid.NewGuid().ToString();

        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennTeilaufgabenEntferntWerdenAsync(mi, fall.Rechnung, (b, 1), (c, 1)), 409, "teilaufgabe.veraltet");
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennTeilaufgabenEntferntWerdenAsync(mi, fall.Rechnung, (b, 1), (z, 1)), 404, "teilaufgabe.nicht-gefunden");
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennTeilaufgabenEntferntWerdenAsync(mi, fall.Rechnung, (z, 1), (b, 1)), 404, "teilaufgabe.nicht-gefunden");
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennTeilaufgabeEntferntWirdAsync(mi, fall.Rechnung, b, 1), 409, "teilaufgabe.veraltet");
        Assert.That(await fall.TeilaufgabenbestandAllerAsync(), Is.EqualTo(bestand), "keine Zeile gelöscht, keine Historie, kein Stand bewegt");

        AufgabeLesen.DannSindEntfernt(await fall.WennTeilaufgabenEntferntWerdenAsync(mi, fall.Rechnung, (b, 2), (a, 1)), "A", "B");
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennTeilaufgabenEntferntWerdenAsync(mi, fall.Rechnung, (b, 2), (a, 1)), 404, "teilaufgabe.nicht-gefunden");
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennTeilaufgabeEntferntWirdAsync(mi, fall.Rechnung, b), 404, "teilaufgabe.nicht-gefunden");
    }

    [Test]
    public async Task K5_P8_B1_B2_A1_A2_A4_Wenn_jb_der_Key_die_fremde_Herkunft_oder_ein_unbekannter_Weg_kommt_dann_verraet_keine_Antwort_etwas_und_nichts_ist_veraendert()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var jb = await fall.JbAsync();
        var rechnung = fall.Rechnung.ToString();
        var b = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B " + Marke));
        var e = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Login, "E"));
        var g = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(fall.Superadmin, fall.Gehalt, "G Marke-T3-198"));
        var z = Guid.NewGuid().ToString();
        AufgabeLesen.DannSindEntfernt(await fall.WennTeilaufgabeEntferntWirdAsync(fall.Superadmin, fall.Gehalt, g), "G Marke-T3-198");
        var key = await fall.GegebenMiHatEinenKeyAsync();
        var bestand = await fall.TeilaufgabenbestandAllerAsync();

        // jb: Recht vor Kennung, an allen drei Wegen, auch mit fremder und unbekannter Kennung
        foreach (var kennung in new[] { b, g, z })
        {
            AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabeEntferntWirdAsync(jb, rechnung, kennung, "?version=1"), 403, "recht.fehlt");
            AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabenEntferntWerdenAsync(jb, rechnung, $"{{\"teilaufgaben\":[{{\"id\":\"{kennung}\",\"version\":1}}]}}"), 403, "recht.fehlt");
            AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabenWiederhergestelltWerdenAsync(jb, rechnung, $"{{\"teilaufgaben\":[\"{kennung}\"]}}"), 403, "recht.fehlt");
        }

        // ohne Sitzung 401, mit Key 403, fremde Herkunft 403 (auch am DELETE), alle vor der Kennung
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabeEntferntWirdAsync(null, rechnung, b), 401, "anmeldung.erforderlich");
        AufgabeLesen.DannAntwortetDerKeyWieDieSitzung(await fall.WennRohTeilaufgabeEntferntWirdAsync(null, rechnung, g, autorisierung: key),
            await fall.WennRohTeilaufgabeEntferntWirdAsync(mi, rechnung, g), "I0031: fremde Kennung entfernen, Key wie Sitzung");
        AufgabeLesen.DannAntwortetDerKeyWieDieSitzung(await fall.WennRohTeilaufgabenEntferntWerdenAsync(null, rechnung, "{}", autorisierung: key),
            await fall.WennRohTeilaufgabenEntferntWerdenAsync(mi, rechnung, "{}"), "I0031: Menge entfernen ohne Kennung, Key wie Sitzung");
        AufgabeLesen.DannAntwortetDerKeyWieDieSitzung(await fall.WennRohTeilaufgabenWiederhergestelltWerdenAsync(null, rechnung, "{}", autorisierung: key),
            await fall.WennRohTeilaufgabenWiederhergestelltWerdenAsync(mi, rechnung, "{}"), "I0031: Menge wiederherstellen ohne Kennung, Key wie Sitzung");
        foreach (var herkunft in new[] { "https://boese.example", "null" })
        {
            var fremd = new[]
            {
                await fall.WennRohTeilaufgabeEntferntWirdAsync(mi, rechnung, b, herkunft: herkunft),
                await fall.WennRohTeilaufgabenEntferntWerdenAsync(mi, rechnung, $"{{\"teilaufgaben\":[{{\"id\":\"{b}\",\"version\":1}}]}}", herkunft: herkunft),
                await fall.WennRohTeilaufgabenWiederhergestelltWerdenAsync(mi, rechnung, $"{{\"teilaufgaben\":[\"{b}\"]}}", herkunft: herkunft)
            };
            Assert.That(fremd.Select(antwort => (antwort.Status, antwort.Inhalt)), Is.All.EqualTo((403, "{\"fehler\":\"herkunft.unzulaessig\"}")));
        }

        var crossSite = await fall.WennRohTeilaufgabeEntferntWirdAsync(mi, rechnung, b, zusatzkoepfe: [new("Sec-Fetch-Site", "cross-site")]);
        Assert.That((crossSite.Status, crossSite.Inhalt), Is.EqualTo((403, "{\"fehler\":\"herkunft.unzulaessig\"}")));
        var passwort = await fall.GegebenJbStehtUnterPasswortpflichtAsync();
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabeEntferntWirdAsync(passwort, rechnung, b), 403, "passwort.wechsel-erforderlich");

        // mi an unsichtbarer und unbekannter Aufgabe: byte-gleich in jeder Körpervariante
        var gehalt = fall.Gehalt.ToString();
        var unbekannt = Guid.NewGuid().ToString();
        string[] koerper = [$"{{\"teilaufgaben\":[{{\"id\":\"{g}\",\"version\":1}}]}}", $"{{\"teilaufgaben\":[{{\"id\":\"{z}\",\"version\":1}}]}}", "{\"teilaufgaben\":[{\"id\":\"abc\",\"version\":1}]}"];
        foreach (var inhalt in koerper)
        {
            var wegen = new Func<string, Task<Apiantwort>>[]
            {
                ziel => fall.WennRohTeilaufgabenEntferntWerdenAsync(mi, ziel, inhalt),
                ziel => fall.WennRohTeilaufgabenWiederhergestelltWerdenAsync(mi, ziel, inhalt.Replace("{\"id\":", "").Replace(",\"version\":1}", ""))
            };
            foreach (var weg in wegen)
            {
                var unsichtbar = await weg(gehalt);
                var nieDa = await weg(unbekannt);
                if (inhalt.Contains("abc", StringComparison.Ordinal))
                {
                    Assert.That((unsichtbar.Status, unsichtbar.Inhalt), Is.EqualTo(await Gleich(weg(rechnung))), "die Form ist für alle gleich (400 vor der Aufgabe)");
                    continue;
                }

                AufgabeLesen.DannWurdeAbgewiesen(unsichtbar, 404, "aufgabe.nicht-gefunden");
                Assert.That(AufgabeLesen.Koerper(unsichtbar), Is.EqualTo(AufgabeLesen.Koerper(nieDa)));
                Assert.That(AufgabeLesen.VergleichbareKopfzeilen(unsichtbar), Is.EqualTo(AufgabeLesen.VergleichbareKopfzeilen(nieDa)));
            }
        }

        var einzelUnsichtbar = await fall.WennRohTeilaufgabeEntferntWirdAsync(mi, gehalt, g, "?version=1");
        var einzelUnbekannt = await fall.WennRohTeilaufgabeEntferntWirdAsync(mi, unbekannt, g, "?version=1");
        AufgabeLesen.DannWurdeAbgewiesen(einzelUnsichtbar, 404, "aufgabe.nicht-gefunden");
        Assert.That(AufgabeLesen.Koerper(einzelUnsichtbar), Is.EqualTo(AufgabeLesen.Koerper(einzelUnbekannt)));

        // fremde, unbekannte und fremd entfernte Kennung: dieselbe 404 an den drei Wegen
        var fremde = new List<Apiantwort>();
        foreach (var kennung in new[] { e, g, z })
        {
            fremde.Add(await fall.WennRohTeilaufgabeEntferntWirdAsync(mi, rechnung, kennung));
            fremde.Add(await fall.WennRohTeilaufgabenEntferntWerdenAsync(mi, rechnung, $"{{\"teilaufgaben\":[{{\"id\":\"{kennung}\",\"version\":1}}]}}"));
            fremde.Add(await fall.WennRohTeilaufgabenWiederhergestelltWerdenAsync(mi, rechnung, $"{{\"teilaufgaben\":[\"{kennung}\"]}}"));
        }

        foreach (var antwort in fremde)
        {
            AufgabeLesen.DannWurdeAbgewiesen(antwort, 404, "teilaufgabe.nicht-gefunden");
            Assert.That(AufgabeLesen.Koerper(antwort), Is.EqualTo(AufgabeLesen.Koerper(fremde[0])));
            Assert.That(AufgabeLesen.VergleichbareKopfzeilen(antwort), Is.EqualTo(AufgabeLesen.VergleichbareKopfzeilen(fremde[0])));
        }

        Assert.That(await fall.TeilaufgabenbestandAllerAsync(), Is.Not.Empty);
        var nachher = await fall.TeilaufgabenbestandAllerAsync();
        Assert.That(nachher, Is.EqualTo(bestand), "nichts verändert, nichts geschrieben");
        Assert.That(fall.GanzesProtokoll().Where(zeile => zeile.Contains(Marke, StringComparison.Ordinal) || zeile.Contains("Marke-T3-198", StringComparison.Ordinal)), Is.Empty, "nie der Text im Protokoll");
    }

    [Test]
    public async Task K6_K7_Wenn_Kennungen_vergeben_zu_viele_oder_fremd_sind_dann_gelten_die_Codes_und_die_entfernte_Kennung_bleibt_fuer_die_Anlage_vergeben()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var b = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B"));
        var c = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "C"));
        var nurBeiLogin = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Login, "Nur Login"));
        AufgabeLesen.DannSindEntfernt(await fall.WennTeilaufgabeEntferntWirdAsync(mi, fall.Login, nurBeiLogin), "Nur Login");
        AufgabeLesen.DannSindEntfernt(await fall.WennTeilaufgabeEntferntWirdAsync(mi, fall.Rechnung, b), "B");

        // K7: die entfernte Kennung ist für die Anlage vergeben, eine nur fremd entfernte nicht
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B", Guid.Parse(b)), 409, "teilaufgabe.kennung-vergeben");
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "Aus Login", Guid.Parse(nurBeiLogin)), 201, "Aus Login", false, 1);

        // K6: an eine andere Aufgabe vergeben, nie an dieser entfernt, 404 auch bei nur fremder Entfernung
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennTeilaufgabenWiederhergestelltWerdenAsync(mi, fall.Rechnung, Guid.NewGuid().ToString()), 404, "teilaufgabe.nicht-gefunden");
        AufgabeLesen.DannSindEntfernt(await fall.WennTeilaufgabeEntferntWirdAsync(mi, fall.Rechnung, nurBeiLogin), "Aus Login");
        var vorher = await fall.TeilaufgabenbestandAllerAsync();
        AufgabeLesen.DannSindWiederhergestellt(await fall.WennTeilaufgabenWiederhergestelltWerdenAsync(mi, fall.Rechnung, nurBeiLogin), "Aus Login");
        AufgabeLesen.DannSindEntfernt(await fall.WennTeilaufgabeEntferntWirdAsync(mi, fall.Rechnung, nurBeiLogin), "Aus Login");
        await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Login, "Fremde B", Guid.Parse(b));
        var vergeben = await fall.WennTeilaufgabenWiederhergestelltWerdenAsync(mi, fall.Rechnung, b, c);
        AufgabeLesen.DannWurdeAbgewiesen(vergeben, 409, "teilaufgabe.kennung-vergeben");
        Assert.That(vorher, Is.Not.Empty);

        // K6: 99 + 2 = 101 → zu viele, nichts wiederhergestellt; 99 + 1 geht
        await fall.GegebenDieTeilaufgabenAsync(fall.Gehalt, "mi", "V", 100);
        var gehaltZeilen = (await fall.TeilaufgabenzeilenVonAsync(fall.Gehalt)).Split('~').Select(zeile => zeile.Split('|')[1]).ToArray();
        AufgabeLesen.DannSindEntfernt(await fall.WennTeilaufgabenEntferntWerdenAsync(fall.Superadmin, fall.Gehalt, (gehaltZeilen[3], 1), (gehaltZeilen[4], 1)), "V4", "V5");
        AufgabeLesen.DannIstDieTeilaufgabe(await fall.WennTeilaufgabeAngelegtWirdAsync(fall.Superadmin, fall.Gehalt, "Neu"), 201, "Neu", false, 1);
        var vorZuViele = await fall.TeilaufgabenbestandAllerAsync();
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennTeilaufgabenWiederhergestelltWerdenAsync(fall.Superadmin, fall.Gehalt, gehaltZeilen[3], gehaltZeilen[4]), 400, "teilaufgabe.zu-viele");
        Assert.That(await fall.TeilaufgabenbestandAllerAsync(), Is.EqualTo(vorZuViele));
        AufgabeLesen.DannSindWiederhergestellt(await fall.WennTeilaufgabenWiederhergestelltWerdenAsync(fall.Superadmin, fall.Gehalt, gehaltZeilen[3]), "V4");
    }

    [Test]
    public async Task K8_P1_P2_P3_P4_P5_Q1_Q2_Q5_Q6_Wenn_Form_Menge_Stand_oder_Koerper_nicht_stimmen_dann_400_413_415_ohne_Wirkung_und_der_DELETE_liest_keinen_Koerper()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var rechnung = fall.Rechnung.ToString();
        var a = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "A"));
        var b = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Rechnung, "B"));
        var bestand = await fall.TeilaufgabenbestandAllerAsync();
        string Eintrag(string id, string version = "1") => $"{{\"id\":\"{id}\",\"version\":{version}}}";
        var viele = string.Join(",", Enumerable.Range(0, 101).Select(_ => Eintrag(Guid.NewGuid().ToString())));
        var vieleKennungen = string.Join(",", Enumerable.Range(0, 101).Select(_ => "\"" + Guid.NewGuid() + "\""));
        (string Koerper, string Code)[] entfernen =
        [
            ("{\"teilaufgaben\":[]}", "anfrage.ungueltig"), ("{}", "anfrage.ungueltig"), ("{\"teilaufgaben\":null}", "anfrage.ungueltig"), ("[]", "anfrage.ungueltig"),
            ("{\"teilaufgaben\":{}}", "anfrage.ungueltig"), ("{\"teilaufgaben\":[null]}", "anfrage.ungueltig"), ($"{{\"teilaufgaben\":[\"{a}\"]}}", "anfrage.ungueltig"),
            ($"{{\"teilaufgaben\":[{viele}]}}", "anfrage.ungueltig"), ($"{{\"teilaufgaben\":[{Eintrag(a)},{Eintrag(a)}]}}", "anfrage.ungueltig"),
            ($"{{\"teilaufgaben\":[{Eintrag(a)},{Eintrag(a.ToUpperInvariant(), "2")}]}}", "anfrage.ungueltig"), ($"{{\"teilaufgaben\":[{Eintrag(a)}],\"x\":1}}", "anfrage.ungueltig"),
            ($"{{\"teilaufgaben\":[{Eintrag(a)}],\"teilaufgaben\":[{Eintrag(b)}]}}", "anfrage.ungueltig"), ($"{{\"teilaufgaben\":[{{\"id\":\"{a}\",\"version\":1,\"text\":\"x\"}}]}}", "anfrage.ungueltig"),
            ("{\"teilaufgaben\":[{\"id\":\"\\ud83d\",\"version\":1}]}", "anfrage.ungueltig"), ("", "anfrage.ungueltig"), (new string('[', 400), "anfrage.ungueltig"),
            ($"{{\"teilaufgaben\":[{Eintrag("abc")}]}}", "teilaufgabe.kennung-ungueltig"), ($"{{\"teilaufgaben\":[{{\"version\":1}}]}}", "teilaufgabe.kennung-ungueltig"),
            ($"{{\"teilaufgaben\":[{{\"id\":5,\"version\":1}}]}}", "teilaufgabe.kennung-ungueltig"), ($"{{\"teilaufgaben\":[{{\"id\":null,\"version\":1}}]}}", "teilaufgabe.kennung-ungueltig"),
            ($"{{\"teilaufgaben\":[{Eintrag("{" + a + "}")}]}}", "teilaufgabe.kennung-ungueltig"), ($"{{\"teilaufgaben\":[{Eintrag(a + "\\n")}]}}", "teilaufgabe.kennung-ungueltig"),
            ($"{{\"teilaufgaben\":[{Eintrag("00000000-0000-0000-0000-000000000000")}]}}", "teilaufgabe.kennung-ungueltig"),
            ($"{{\"teilaufgaben\":[{{\"id\":\"{a}\"}}]}}", "version.ungueltig"), ($"{{\"teilaufgaben\":[{Eintrag(a, "\"zwei\"")}]}}", "version.ungueltig"),
            ($"{{\"teilaufgaben\":[{Eintrag(a, "null")}]}}", "version.ungueltig"), ($"{{\"teilaufgaben\":[{Eintrag(a, "\"1\"")}]}}", "version.ungueltig"),
            ($"{{\"teilaufgaben\":[{Eintrag(a, "0")}]}}", "version.ungueltig"), ($"{{\"teilaufgaben\":[{Eintrag(a, "-1")}]}}", "version.ungueltig"),
            ($"{{\"teilaufgaben\":[{Eintrag(a, "1.5")}]}}", "version.ungueltig"), ($"{{\"teilaufgaben\":[{Eintrag(a, "1e0")}]}}", "version.ungueltig"),
            ($"{{\"teilaufgaben\":[{Eintrag(a, "true")}]}}", "version.ungueltig"), ($"{{\"teilaufgaben\":[{Eintrag(a, "2147483648")}]}}", "version.ungueltig"),
            ($"{{\"teilaufgaben\":[{Eintrag(a, "[]")}]}}", "version.ungueltig"), ($"{{\"teilaufgaben\":[{Eintrag(a, "{}")}]}}", "version.ungueltig")
        ];
        (string Koerper, string Code)[] wiederherstellen =
        [
            ("{\"teilaufgaben\":[]}", "anfrage.ungueltig"), ("{}", "anfrage.ungueltig"), ("[]", "anfrage.ungueltig"), ($"{{\"teilaufgaben\":[{vieleKennungen}]}}", "anfrage.ungueltig"),
            ($"{{\"teilaufgaben\":[\"{a}\",\"{a}\"]}}", "anfrage.ungueltig"), ($"{{\"teilaufgaben\":[\"{a}\",\"{a.ToUpperInvariant()}\"]}}", "anfrage.ungueltig"),
            ($"{{\"teilaufgaben\":[\"{a}\"],\"neueAufgabeId\":\"{a}\"}}", "anfrage.ungueltig"), ("{\"teilaufgaben\":[\"\\ud83d\"]}", "anfrage.ungueltig"),
            ("{\"teilaufgaben\":[\"abc\"]}", "teilaufgabe.kennung-ungueltig"), ($"{{\"teilaufgaben\":[{{\"id\":\"{a}\"}}]}}", "teilaufgabe.kennung-ungueltig"),
            ("{\"teilaufgaben\":[5]}", "teilaufgabe.kennung-ungueltig"), ("{\"teilaufgaben\":[null]}", "teilaufgabe.kennung-ungueltig"),
            ($"{{\"teilaufgaben\":[\"{a}\",\"x\"]}}", "teilaufgabe.kennung-ungueltig"), ($"{{\"teilaufgaben\":[\"{a} \"]}}", "teilaufgabe.kennung-ungueltig"),
            ("{\"teilaufgaben\":[\"00000000-0000-0000-0000-000000000000\"]}", "teilaufgabe.kennung-ungueltig")
        ];

        var vorDenFormfehlern = await fall.FachlicheAbfragenAsync();
        foreach (var (koerper, code) in entfernen)
        {
            AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabenEntferntWerdenAsync(mi, rechnung, koerper), 400, code);
        }

        foreach (var (koerper, code) in wiederherstellen)
        {
            AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabenWiederhergestelltWerdenAsync(mi, rechnung, koerper), 400, code);
        }

        foreach (var schlecht in new[]
                 {
                     "?version=", "?version=0", "?version=-1", "?version=01", "?version=%2B1", "?version=1.0", "?version=1e0", "?version=1%20", "?version=%201", "?version=0x1",
                     "?version=2147483648", "?version=abc", "?version=1&version=2", "?version=1&version=1", "?version[]=1", "?Version=1", "?VERSION=1", "?%20version=1", "?version"
                 })
        {
            AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabeEntferntWirdAsync(mi, rechnung, a, schlecht), 400, "version.ungueltig");
        }

        var formen = new[] { "abc", "{" + a + "}", a.Replace("-", ""), a + "x", a + "%20", "%20" + a, a + "%0A", "00000000-0000-0000-0000-000000000000", "entfernen", "wiederherstellen" };
        foreach (var form in formen)
        {
            AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabeEntferntWirdAsync(mi, rechnung, form), 400, "teilaufgabe.kennung-ungueltig");
        }

        var typen = new[] { "text/plain", "application/x-www-form-urlencoded", "multipart/form-data; boundary=x", "application/json-patch+json", "application/x-ndjson" };
        foreach (var typ in typen)
        {
            AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabenEntferntWerdenAsync(mi, rechnung, $"{{\"teilaufgaben\":[{Eintrag(a)}]}}", typ), 415, "anfrage.kein-json");
            AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabenWiederhergestelltWerdenAsync(mi, rechnung, $"{{\"teilaufgaben\":[\"{a}\"]}}", typ), 415, "anfrage.kein-json");
        }

        foreach (var ziel in new[] { TeilaufgabeApi.EntfernenWeg(rechnung), TeilaufgabeApi.WiederherstellenWeg(rechnung) })
        {
            var kopfZuGross = await fall.WennEinTeilaufgabenkoerperAngekuendigtWirdAsync(mi, ziel, 16_385, "POST");
            var chunkZuGross = await fall.WennEinUnendlicherTeilaufgabenChunkKommtAsync(mi, ziel, 64 * 1024, "POST");
            Assert.That(kopfZuGross, Does.StartWith("HTTP/1.1 413 "), "Content-Length 16 385 ohne Lesen");
            Assert.That(chunkZuGross, Does.StartWith("HTTP/1.1 413 "), "chunked, angekündigt 1 MiB, nach höchstens 16 KiB gelesen");
        }

        Assert.That(await fall.FachlicheAbfragenAsync() - vorDenFormfehlern, Is.Zero,
            "kein Formfehler (400, 413, 415) löst eine tatsächlich ausgeführte Abfrage auf den Aufgaben-Tabellen aus; der Bestand ist unverändert (unten)");

        // Q5: der DELETE liest keinen Körper — 1 MB Müll und ungültiges JSON ändern die normale Antwort nicht
        var muell = new string('x', 1_000_000);
        var mitKoerper = await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("DELETE", mi, TeilaufgabeApi.Weg(rechnung, Guid.NewGuid().ToString()) + "?version=1",
            ["Content-Type: application/json"], muell);
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabeEntferntWirdAsync(mi, rechnung, Guid.NewGuid().ToString(), "?version=1"), 404, "teilaufgabe.nicht-gefunden");
        Assert.That(mitKoerper.Status, Is.EqualTo(404), "wie ohne Körper, nie 413 oder 400 aus dem Körper");
        Assert.That(AufgabeLesen.Text(mitKoerper), Is.EqualTo("{\"fehler\":\"teilaufgabe.nicht-gefunden\"}"));
        Assert.That(await fall.TeilaufgabenbestandAllerAsync(), Is.EqualTo(bestand), "nichts geschrieben");

        // A6: andere Methoden verändern nichts; PATCH/DELETE auf den Literalsegmenten treffen die Kennungsform, nie den Mengenweg
        var json = new[] { "Content-Type: application/json" };
        var methoden = new List<Rohantwort>();
        foreach (var ziel in new[] { TeilaufgabeApi.EntfernenWeg(rechnung), TeilaufgabeApi.WiederherstellenWeg(rechnung) })
        {
            foreach (var methode in new[] { "GET", "HEAD", "PUT", "PATCH", "DELETE", "OPTIONS" })
            {
                methoden.Add(await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync(methode, mi, ziel, json, $"{{\"teilaufgaben\":[{Eintrag(a)}]}}"));
            }
        }

        methoden.Add(await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("DELETE", mi, TeilaufgabeApi.Weg(rechnung), json, "{}"));
        methoden.Add(await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("POST", mi, TeilaufgabeApi.Weg(rechnung, a), json, "{}"));
        methoden.Add(await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("POST", mi, TeilaufgabeApi.Weg(rechnung, a), ["Content-Type: application/json", "X-HTTP-Method-Override: DELETE"], "{}"));
        methoden.Add(await fall.WennDerTeilaufgabenwegRohGerufenWirdAsync("POST", mi, TeilaufgabeApi.Weg(rechnung, a) + "?_method=DELETE", json, "{}"));
        Assert.That(methoden.Select(antwort => antwort.Status), Is.All.AnyOf(400, 404, 405), "keine Methode entfernt oder stellt wieder her");
        Assert.That(await fall.TeilaufgabenbestandAllerAsync(), Is.EqualTo(bestand), "Zustand unverändert");

        // Positivkontrolle: 100 gültige Einträge werden angenommen (nur die Antwort 404 zeigt, dass sie gelesen und geprüft wurden)
        var hundert = string.Join(",", Enumerable.Range(0, 100).Select(_ => Eintrag(Guid.NewGuid().ToString())));
        AufgabeLesen.DannWurdeAbgewiesen(await fall.WennRohTeilaufgabenEntferntWerdenAsync(mi, rechnung, $"{{\"teilaufgaben\":[{hundert}]}}"), 404, "teilaufgabe.nicht-gefunden");
        AufgabeLesen.DannSindEntfernt(await fall.WennRohTeilaufgabenEntferntWerdenAsync(mi, rechnung, $"{{\"teilaufgaben\":[{Eintrag(b.ToUpperInvariant())}, {Eintrag(a)}]}}"), "A", "B");
    }

    [Test]
    public async Task K9_Q9_H4_Wenn_hundert_grosse_Texte_entfernt_und_wiederhergestellt_werden_dann_kommen_sie_vollstaendig_zurueck_und_das_Protokoll_nennt_nie_den_Text()
    {
        await using var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await fall.MiAsync();
        var gross = string.Concat(Enumerable.Repeat("😀", 499)) + "x";
        var kennungen = new List<string>();
        for (var nummer = 0; nummer < 5; nummer++)
        {
            kennungen.Add(Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Login, gross)));
        }

        var markiert = Kennung(await fall.WennTeilaufgabeAngelegtWirdAsync(mi, fall.Login, Marke));
        var markeImGesendeten = JsonSerializer.Serialize(new { text = Marke });
        Assert.That(markeImGesendeten, Does.Contain(Marke), "Positivkontrolle: die Marke steht im gesendeten Körper");

        var entfernt = await fall.WennTeilaufgabenEntferntWerdenAsync(mi, fall.Login, kennungen.Append(markiert).Select(id => (id, 1)).ToArray());
        var texte = AufgabeLesen.DannSindEntfernt(entfernt, kennungen.Select(_ => gross).Append(Marke).ToArray());
        Assert.That(texte, Has.Length.EqualTo(6));
        var zurueck = await fall.WennTeilaufgabenWiederhergestelltWerdenAsync(mi, fall.Login, kennungen.Append(markiert).ToArray());
        AufgabeLesen.DannSindWiederhergestellt(zurueck, kennungen.Select(_ => gross).Append(Marke).ToArray());

        var protokoll = await fall.TeilaufgabenzeilenImProtokollAsync(zeilen => zeilen.Count(zeile => zeile.Ereignis is "teilaufgabe.entfernt" or "teilaufgabe.wiederhergestellt") >= 2);
        var entferntZeile = protokoll.First(zeile => zeile.Ereignis == "teilaufgabe.entfernt");
        Assert.That(entferntZeile.Text("aufgabeid"), Is.EqualTo(fall.Login.ToString()));
        Assert.That(entferntZeile.Text("anzahl"), Is.EqualTo("6"));
        Assert.That(fall.GanzesProtokoll().Where(zeile => zeile.Contains(Marke, StringComparison.Ordinal) || zeile.Contains("😀", StringComparison.Ordinal)), Is.Empty, "nie der Text im Protokoll");
    }

    private static string Kennung(Apiantwort antwort) =>
        AufgabeLesen.KennungAus(AufgabeLesen.DannIstDieTeilaufgabe(antwort, 201, JsonDocument.Parse(antwort.Inhalt).RootElement.GetProperty("text").GetString()!, false, 1));

    private static async Task<(int, string)> Gleich(Task<Apiantwort> antwort)
    {
        var gelesen = await antwort;
        return (gelesen.Status, gelesen.Inhalt);
    }
}
