using System.Collections.Immutable;
using System.Text;
using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Testsprache.Personen;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Personen;

// B0826 (R00085 K3, K4, K5; Angriffsmatrix I0199 G1–G5, G11–G17, G19–G22, G24, G35, G40): der Wechsel mit If-Match über das echte Programm,
// rohe Verbindung für jede Form des Kopfes. Jede Abweisung prüft danach „Zustand unverändert“; Positivkontrolle ist der Wechsel mit dem eigenen Stand.
[TestFixture]
[Category("Akzeptanz")]
public sealed partial class KuerzelAendernStandApiTests
{
    private const string Ausgetauscht = """{"fehler":"person.ausgetauscht"}""";
    private static readonly ImmutableArray<string> Agenten = ["pk", "entw", "ab", "7", "ax"];

    [Test]
    public async Task G1_G3_Wenn_Folgen_und_Wechsel_antworten_dann_nennt_nur_die_Folgen_mit_200_den_Stand_der_Person_und_nie_ein_Rumpf()
    {
        await using var welt = await GegebenDieSechsPersonenAsync();
        var staende = new Dictionary<string, string>();
        foreach (var kuerzel in Agenten.Append("jb"))
        {
            staende[kuerzel] = await welt.StandDerFolgenAsync(kuerzel, "x1");
            Assert.That(staende[kuerzel], Is.EqualTo(await welt.StandDerFolgenAsync(kuerzel, "x2")), "zweimal geholt gleich, vom neuen Kürzel unabhängig");
        }

        Assert.That(staende.Values.Distinct().Count(), Is.EqualTo(staende.Count), "paarweise verschieden");
        await welt.GegebenEineAufgabeAsync("Zuständigkeit dazu", ["pk"]);
        Assert.That(await welt.StandDerFolgenAsync("pk", "x1"), Is.EqualTo(staende["pk"]), "eine neue Zuständigkeit ändert den Stand nicht");
        var fremd = staende["entw"];
        var eigen = staende["pk"];
        var abweisungen = new List<Rohantwort>
        {
            await WechselRohAsync(welt, "pk", Bestaetigt("PKO"), welt.Superadmin, $"If-Match: {eigen}"),
            await WechselRohAsync(welt, "pk", Bestaetigt("x1"), welt.Mi, $"If-Match: {eigen}"),
            await WechselRohAsync(welt, "zz", Bestaetigt("x1"), welt.Superadmin, $"If-Match: {eigen}"),
            await WechselRohAsync(welt, "pk", Bestaetigt("entw"), welt.Superadmin, $"If-Match: {eigen}"),
            await WechselRohAsync(welt, "pk", Bestaetigt("x1"), welt.Superadmin, $"If-Match: {fremd}"),
            await WechselRohAsync(welt, "pk", new string(' ', 16385), welt.Superadmin, $"If-Match: {eigen}"),
            await WechselRohAsync(welt, "pk", Bestaetigt("x1"), welt.Superadmin, $"If-Match: {eigen}", inhaltstyp: "text/plain")
        };
        Assert.That(abweisungen.Select(antwort => antwort.Status), Is.EqualTo(new[] { 400, 403, 404, 409, 412, 413, 415 }));
        foreach (var antwort in abweisungen)
        {
            Assert.That(antwort.Kopfzeilen, Has.None.StartWith("etag:"), antwort.Status.ToString());
            Assert.That(Encoding.UTF8.GetString(antwort.Koerper), Does.Not.Contain("person-"), antwort.Status.ToString());
        }

        var gelungen = await WechselRohAsync(welt, "pk", Bestaetigt("x1"), welt.Superadmin, $"If-Match: {eigen}");
        Assert.That(gelungen.Status, Is.EqualTo(200));
        Assert.That(gelungen.Kopfzeilen, Has.None.StartWith("etag:"));
        Assert.That(Encoding.UTF8.GetString(gelungen.Koerper), Does.Not.Contain("person-"));
    }

    [Test]
    public async Task G11_Wenn_die_Bestaetigung_den_Stand_einer_anderen_Person_nennt_dann_412_fuer_jedes_Paar_und_nichts_ist_geschrieben()
    {
        await using var welt = await GegebenDieSechsPersonenAsync();
        var kuerzel = Agenten.Append("jb").ToArray();
        var staende = new Dictionary<string, string>();
        foreach (var eintrag in kuerzel)
        {
            staende[eintrag] = await welt.StandDerFolgenAsync(eintrag, "x1");
        }

        var vorher = await welt.ZustandAsync();
        var antworten = new List<Rohantwort>();
        foreach (var ziel in kuerzel)
        {
            foreach (var fremd in kuerzel.Where(andere => andere != ziel))
            {
                var antwort = await WechselRohAsync(welt, ziel, Bestaetigt("x1"), welt.Superadmin, $"If-Match: {staende[fremd]}");

                Assert.That((antwort.Status, Encoding.UTF8.GetString(antwort.Koerper)), Is.EqualTo((412, Ausgetauscht)), $"{ziel} mit dem Stand von {fremd}");
                antworten.Add(antwort);
            }
        }

        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
        PruefeGestaltDer412(antworten);
        foreach (var ziel in kuerzel)
        {
            var eigen = await WechselRohAsync(welt, ziel, Bestaetigt($"{ziel}z"), welt.Superadmin, $"If-Match: {staende[ziel]}");

            Assert.That(eigen.Status, Is.EqualTo(200), $"Kontrolle: {ziel} mit dem eigenen Stand");
        }
    }

    [Test]
    public async Task G12_G16_Wenn_der_If_Match_unlesbar_oder_falsch_geformt_ist_dann_412_nie_500_und_nichts_geschrieben()
    {
        await using var welt = await GegebenDieSechsPersonenAsync();
        var stand = await welt.StandDerFolgenAsync("pk", "pko");
        var id = IdAus(stand);
        var andereId = IdAus(await welt.StandDerFolgenAsync("entw", "entw2"));
        var vorher = await welt.ZustandAsync();
        var antworten = new List<Rohantwort>();
        var angaben = Standvertrag.UnlesbareAngaben("person", id, "anwendung").Concat(Standvertrag.Listen("person", id, andereId))
            .Concat(["\"person-" + new string('1', 1000) + "\"", "\"person-" + new string('1', 16 * 1024) + "\""]).ToArray();

        foreach (var angabe in angaben)
        {
            var antwort = await WechselRohAsync(welt, "pk", Bestaetigt("pko"), welt.Superadmin, $"If-Match: {angabe}", kopfAlsUtf8: true);

            var istAscii = angabe.All(zeichen => zeichen < 128);
            Assert.That(antwort.Status, Is.Not.EqualTo(500).And.Not.EqualTo(200), $"If-Match: {Kurz(angabe)}");
            if (istAscii)
            {
                Assert.That(antwort.Status, Is.EqualTo(412), $"If-Match: {Kurz(angabe)}");
            }

            if (antwort.Status == 412)
            {
                antworten.Add(antwort);
            }
            else
            {
                Assert.That(antwort.Status, Is.AnyOf(400, 431), $"nur Kestrel darf vor dem Programm abweisen: If-Match: {Kurz(angabe)}");
            }
        }

        Assert.That(angaben, Does.Contain("*").And.Contain($"W/{stand}").And.Contain($"{stand}, {stand}"), "die Matrixformen stehen in der Tabelle");
        foreach (var kopf in Standvertrag.ZweiKoepfe("person", id, andereId))
        {
            var zweiKoepfe = await welt.SendeRohMitKoepfenAsync("PUT", "/api/personen/pk/kuerzel", welt.Superadmin, Bestaetigt("pko"), false, kopf);

            Assert.That((zweiKoepfe.Status, Encoding.UTF8.GetString(zweiKoepfe.Koerper)), Is.EqualTo((412, Ausgetauscht)), string.Join(" / ", kopf));
            antworten.Add(zweiKoepfe);
        }

        var ohneWert = await welt.SendeRohMitKoepfenAsync("PUT", "/api/personen/pk/kuerzel", welt.Superadmin, Bestaetigt("pko"), false, "If-Match:");
        Assert.That((ohneWert.Status, Encoding.UTF8.GetString(ohneWert.Koerper)), Is.EqualTo((412, Ausgetauscht)), "ohne Wert heißt: der Aufrufer wollte binden");
        antworten.Add(ohneWert);
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
        PruefeGestaltDer412(antworten);
        var kontrolle = await WechselRohAsync(welt, "pk", Bestaetigt("pko"), welt.Superadmin, $"If-Match: {stand}");
        Assert.That(kontrolle.Status, Is.EqualTo(200), "Kontrolle: der eigene Stand gelingt");
    }

    [Test]
    public async Task G13_Wenn_der_Stand_einer_Anwendung_mit_derselben_Zahl_kommt_dann_ist_der_Namensraum_Teil_des_Vertrags()
    {
        await using var welt = await GegebenDieSechsPersonenAsync();
        var id = IdAus(await welt.StandDerFolgenAsync("pk", "pko"));
        var vorher = await welt.ZustandAsync();

        var fremderNamensraum = await WechselRohAsync(welt, "pk", Bestaetigt("pko"), welt.Superadmin, $"If-Match: \"anwendung-{id}\"");

        Assert.That((fremderNamensraum.Status, Encoding.UTF8.GetString(fremderNamensraum.Koerper)), Is.EqualTo((412, Ausgetauscht)));
        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task G15_Wenn_Kopfname_und_Leerraum_variieren_dann_zaehlt_der_Name_ohne_Gross_und_Klein_und_nie_500()
    {
        await using var welt = await GegebenDieSechsPersonenAsync();
        var kleinerName = await WechselRohAsync(welt, "entw", Bestaetigt("entw2"), welt.Superadmin, $"if-match: {await welt.StandDerFolgenAsync("entw", "x1")}");
        var grosserName = await WechselRohAsync(welt, "ab", Bestaetigt("ab2"), welt.Superadmin, $"IF-MATCH: {await welt.StandDerFolgenAsync("ab", "x1")}");
        var mitLeerraum = await WechselRohAsync(welt, "ax", Bestaetigt("ax2"), welt.Superadmin, $"If-Match:   {await welt.StandDerFolgenAsync("ax", "x1")}  ");
        var innenerTab = await WechselRohAsync(welt, "pk", Bestaetigt("pko"), welt.Superadmin, $"If-Match: \"person-\t{IdAus(await welt.StandDerFolgenAsync("pk", "x1"))}\"");

        Assert.That(kleinerName.Status, Is.EqualTo(200), "Kopfname klein");
        Assert.That(grosserName.Status, Is.EqualTo(200), "Kopfname groß");
        Assert.That(mitLeerraum.Status, Is.AnyOf(200, 412), "Leerraum außen: Kestrel schneidet");
        Assert.That((innenerTab.Status, Encoding.UTF8.GetString(innenerTab.Koerper)), Is.EqualTo((412, Ausgetauscht)), "Leerraum innen gehört zum Wert");
    }

    [Test]
    public async Task G17_Wenn_ein_Stand_an_anderer_Stelle_steht_dann_ist_er_kein_Stand_und_der_Koerper_nennt_nur_neu_und_bestaetigt()
    {
        await using var welt = await GegebenDieSechsPersonenAsync();
        var fremd = await welt.StandDerFolgenAsync("entw", "x1");
        var vorher = await welt.ZustandAsync();
        foreach (var koerper in new[]
        {
            $$"""{"neu":"pko","bestaetigt":true,"stand":{{System.Text.Json.JsonSerializer.Serialize(fremd)}}}""",
            $$"""{"neu":"pko","bestaetigt":true,"ifMatch":{{System.Text.Json.JsonSerializer.Serialize(fremd)}}}""",
            $$"""{"neu":"pko","bestaetigt":true,"etag":{{System.Text.Json.JsonSerializer.Serialize(fremd)}}}"""
        })
        {
            KuerzelAendern.PruefeAbgewiesen(await welt.WechselAsync("pk", koerper, welt.Superadmin), 400, "anfrage.ungueltig");
        }

        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
        var wirkungslos = await welt.SendeRohMitKoepfenAsync("PUT", $"/api/personen/pk/kuerzel?if-match={Uri.EscapeDataString(fremd)}&stand=person-4",
            welt.Superadmin, Bestaetigt("pko"), false, $"X-If-Match: {fremd}", $"X-Stand: {fremd}", $"If-None-Match: {fremd}",
            "If-Unmodified-Since: Wed, 21 Oct 2015 07:28:00 GMT");
        Assert.That(wirkungslos.Status, Is.EqualTo(200), "Abfrage und fremde Köpfe sind kein zweiter Vertrag");
    }

    [Test]
    public async Task G5_Wenn_die_Folgen_mit_Zwischenspeicherkoepfen_geholt_werden_dann_200_mit_Rumpf_und_nie_304()
    {
        await using var welt = await GegebenDieSechsPersonenAsync();
        var stand = await welt.StandDerFolgenAsync("pk", "pko");

        foreach (var kopf in new[] { $"If-None-Match: {stand}", "If-Match: \"person-4\"", "If-Modified-Since: Wed, 21 Oct 2035 07:28:00 GMT" })
        {
            var antwort = await welt.SendeRohMitKoepfenAsync("GET", "/api/personen/pk/kuerzel-folgen?neu=pko", welt.Superadmin, null, false, kopf);

            Assert.That(antwort.Status, Is.EqualTo(200), kopf);
            Assert.That(antwort.Koerper, Is.Not.Empty, kopf);
            Assert.That(antwort.Kopfzeilen, Has.Some.EqualTo("cache-control: no-store"), kopf);
        }
    }

    [Test]
    public async Task G19_Wenn_derselbe_Wechsel_mit_und_ohne_richtigen_Stand_gesendet_wird_dann_sind_Antwort_und_Zustand_gleich()
    {
        await using var welt = await GegebenDieSechsPersonenAsync();
        var key = await welt.KeyDesSuperadminAsync();
        var stand = await welt.StandDerFolgenAsync("pk", "x1");
        var zeilen = new (string Name, string Pfad, string Koerper, string? Cookie, string[] Koepfe)[]
        {
            ("unbekannt", "zz", Bestaetigt("x1"), welt.Superadmin, []),
            ("Großbuchstaben", "PK", Bestaetigt("x1"), welt.Superadmin, []),
            ("Leerzeichen im Pfad", "pk%20", Bestaetigt("x1"), welt.Superadmin, []),
            ("neues Kürzel ungültig", "pk", Bestaetigt("PKO"), welt.Superadmin, []),
            ("neues Kürzel unverändert", "pk", Bestaetigt("pk"), welt.Superadmin, []),
            ("neues Kürzel vergeben", "pk", Bestaetigt("entw"), welt.Superadmin, []),
            ("unbestätigt", "pk", """{"neu":"x1","bestaetigt":false}""", welt.Superadmin, []),
            ("Typ falsch", "pk", """{"neu":5,"bestaetigt":true}""", welt.Superadmin, []),
            ("ohne Recht", "pk", Bestaetigt("x1"), welt.Mi, []),
            ("Key", "pk", Bestaetigt("x1"), null, [$"Authorization: {key}"]),
            ("ohne Anmeldung", "pk", Bestaetigt("x1"), null, []),
            ("zu groß", "pk", new string(' ', 16385), welt.Superadmin, [])
        };

        foreach (var (name, pfad, koerper, cookie, koepfe) in zeilen)
        {
            var vorher = await welt.ZustandAsync();
            var ohne = await welt.SendeRohMitKoepfenAsync("PUT", $"/api/personen/{pfad}/kuerzel", cookie, koerper, false, koepfe);
            var mit = await welt.SendeRohMitKoepfenAsync("PUT", $"/api/personen/{pfad}/kuerzel", cookie, koerper, false, [.. koepfe, $"If-Match: {stand}"]);

            Assert.That((mit.Status, Encoding.UTF8.GetString(mit.Koerper)), Is.EqualTo((ohne.Status, Encoding.UTF8.GetString(ohne.Koerper))), name);
            Assert.That(mit.VergleichbareKopfzeilen, Is.EqualTo(ohne.VergleichbareKopfzeilen), name);
            Assert.That(ohne.Status, Is.Not.EqualTo(200).And.Not.EqualTo(412), $"{name}: die Zeile misst den Stand nicht, wenn sie schon ohne ihn scheitert");
            Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher), name);
        }

        var ohneStand = await WechselRohAsync(welt, "entw", Bestaetigt("entw2"), welt.Superadmin);
        var mitStand = await WechselRohAsync(welt, "ab", Bestaetigt("ab2"), welt.Superadmin, $"If-Match: {await welt.StandDerFolgenAsync("ab", "x1")}");
        Assert.That((ohneStand.Status, mitStand.Status), Is.EqualTo((200, 200)));
        Assert.That(FeldnamenAus(mitStand), Is.EqualTo(FeldnamenAus(ohneStand)), "die 200 trägt in beiden Fällen dieselben Felder");
    }

    [Test]
    public async Task G20_Wenn_der_Stand_fremd_ist_und_ein_zweiter_Fehler_vorliegt_dann_gilt_die_Reihenfolge_und_mit_eigenem_Stand_das_uebrige()
    {
        await using var welt = await GegebenDieSechsPersonenAsync();
        var key = await welt.KeyDesSuperadminAsync();
        var pflicht = await welt.SitzungUnterPasswortpflichtAsync("pw");
        var fremd = await welt.StandDerFolgenAsync("entw", "x1");
        var eigen = await welt.StandDerFolgenAsync("pk", "x1");
        Assert.That((await welt.WechselAsync("ab", KuerzelApi.Bestaetigt("abx"), welt.Superadmin)).Status, Is.EqualTo(200));
        var vorher = await welt.ZustandAsync();
        var zeilen = new (string Name, string Pfad, string Koerper, string? Cookie, string[] Koepfe, string? Typ, int FremdStatus, string FremdCode, int EigenStatus, string EigenCode)[]
        {
            ("ohne Anmeldung", "pk", Bestaetigt("x1"), null, [], null, 401, "anmeldung.erforderlich", 401, "anmeldung.erforderlich"),
            ("Passwortpflicht", "pk", Bestaetigt("x1"), pflicht, [], null, 403, "passwort.wechsel-erforderlich", 403, "passwort.wechsel-erforderlich"),
            ("Key", "pk", Bestaetigt("x1"), null, [$"Authorization: {key}"], null, 403, "anmeldung.sitzung-erforderlich", 403, "anmeldung.sitzung-erforderlich"),
            ("ohne Recht", "pk", Bestaetigt("x1"), welt.Mi, [], null, 403, "recht.fehlt", 403, "recht.fehlt"),
            ("fremde Herkunft", "pk", Bestaetigt("x1"), welt.Superadmin, ["Origin: https://boese.example"], null, 403, "herkunft.unzulaessig", 403, "herkunft.unzulaessig"),
            ("Inhaltstyp", "pk", Bestaetigt("x1"), welt.Superadmin, [], "text/plain", 415, "anfrage.kein-json", 415, "anfrage.kein-json"),
            ("Größe", "pk", new string(' ', 16385), welt.Superadmin, [], null, 413, "anfrage.zu-gross", 413, "anfrage.zu-gross"),
            ("Typ falsch", "pk", """{"neu":5,"bestaetigt":true}""", welt.Superadmin, [], null, 400, "anfrage.ungueltig", 400, "anfrage.ungueltig"),
            ("unbekannt", "zz", Bestaetigt("x1"), welt.Superadmin, [], null, 404, "person.unbekannt", 404, "person.unbekannt"),
            ("Großbuchstaben", "PK", Bestaetigt("x1"), welt.Superadmin, [], null, 404, "person.unbekannt", 404, "person.unbekannt"),
            ("Leerzeichen", "pk%20", Bestaetigt("x1"), welt.Superadmin, [], null, 404, "person.unbekannt", 404, "person.unbekannt"),
            ("abgelöstes Kürzel", "ab", Bestaetigt("x1"), welt.Superadmin, [], null, 404, "person.unbekannt", 404, "person.unbekannt"),
            ("neu ungültig", "pk", Bestaetigt("PKO"), welt.Superadmin, [], null, 412, "person.ausgetauscht", 400, "kuerzel.ungueltig"),
            ("neu unverändert", "pk", Bestaetigt("pk"), welt.Superadmin, [], null, 412, "person.ausgetauscht", 400, "kuerzel.unveraendert"),
            ("neu vergeben", "pk", Bestaetigt("entw"), welt.Superadmin, [], null, 412, "person.ausgetauscht", 409, "person.kuerzel-vergeben"),
            ("neu früher vergeben", "pk", Bestaetigt("ab"), welt.Superadmin, [], null, 412, "person.ausgetauscht", 409, "person.kuerzel-vergeben"),
            ("unbestätigt", "pk", """{"neu":"x1"}""", welt.Superadmin, [], null, 412, "person.ausgetauscht", 400, "kuerzel.unbestaetigt"),
            ("alles in Ordnung", "pk", Bestaetigt("x1"), welt.Superadmin, [], null, 412, "person.ausgetauscht", 200, "")
        };

        foreach (var (name, pfad, koerper, cookie, koepfe, typ, fremdStatus, fremdCode, eigenStatus, eigenCode) in zeilen.Take(zeilen.Length - 1))
        {
            var mitFremdem = await SendeAsync(welt, pfad, koerper, cookie, typ, [.. koepfe, $"If-Match: {fremd}"]);
            var mitEigenem = await SendeAsync(welt, pfad, koerper, cookie, typ, [.. koepfe, $"If-Match: {eigen}"]);

            Assert.That((mitFremdem.Status, Fehlercode(mitFremdem)), Is.EqualTo((fremdStatus, fremdCode)), $"{name} mit fremdem Stand");
            Assert.That((mitEigenem.Status, Fehlercode(mitEigenem)), Is.EqualTo((eigenStatus, eigenCode)), $"{name} mit eigenem Stand");
        }

        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher), "alle Zeilen außer der letzten schreiben nichts");
        var letzte = zeilen[^1];
        var abgewiesen = await SendeAsync(welt, letzte.Pfad, letzte.Koerper, letzte.Cookie, letzte.Typ, [$"If-Match: {fremd}"]);
        Assert.That((abgewiesen.Status, Fehlercode(abgewiesen)), Is.EqualTo((letzte.FremdStatus, letzte.FremdCode)), letzte.Name);
        var gelungen = await SendeAsync(welt, letzte.Pfad, letzte.Koerper, letzte.Cookie, letzte.Typ, [$"If-Match: {eigen}"]);
        Assert.That(gelungen.Status, Is.EqualTo(letzte.EigenStatus), "Kontrolle: mit dem eigenen Stand schreibt der Weg");
    }

    [Test]
    public async Task G21_Wenn_ein_Nicht_Superadmin_mit_richtigem_fremdem_oder_ohne_Stand_sendet_dann_sind_die_Antworten_byte_gleich()
    {
        await using var welt = await GegebenDieSechsPersonenAsync();
        var key = await welt.KeyDesSuperadminAsync();
        var richtig = await welt.StandDerFolgenAsync("pk", "x1");
        var fremd = await welt.StandDerFolgenAsync("entw", "x1");
        var vorher = await welt.ZustandAsync();

        foreach (var (name, cookie, koepfe) in new (string, string?, string[])[] { ("mi", welt.Mi, []), ("jb", welt.Jb, []), ("Key", null, [$"Authorization: {key}"]) })
        {
            var antworten = new List<Rohantwort>();
            foreach (var stand in new[] { richtig, fremd, null })
            {
                string[] kopf = stand is null ? koepfe : [.. koepfe, $"If-Match: {stand}"];
                antworten.Add(await welt.SendeRohMitKoepfenAsync("PUT", "/api/personen/pk/kuerzel", cookie, Bestaetigt("x1"), false, kopf));
            }

            Assert.That(antworten[0].Status, Is.EqualTo(403), name);
            Assert.That(antworten.Select(antwort => $"{antwort.Status}\n{string.Join('\n', antwort.VergleichbareKopfzeilen)}\n{Convert.ToHexString(antwort.Koerper)}").Distinct().Count(),
                Is.EqualTo(1), $"{name}: der Stand verrät einem Nicht-Superadmin nichts");
        }

        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task G4_Wenn_ein_Aufrufer_ohne_Recht_die_Folgen_liest_dann_antwortet_jedes_Ziel_byte_gleich_und_ohne_Stand()
    {
        await using var welt = await GegebenDieSechsPersonenAsync();
        var key = await welt.KeyDesSuperadminAsync();
        var pflicht = await welt.SitzungUnterPasswortpflichtAsync("pw");
        Assert.That((await welt.WechselAsync("ab", KuerzelApi.Bestaetigt("abx"), welt.Superadmin)).Status, Is.EqualTo(200));
        var vorher = await welt.ZustandAsync();

        foreach (var (name, cookie, koepfe, status) in new (string, string?, string[], int)[]
        {
            ("mi", welt.Mi, [], 403), ("jb", welt.Jb, [], 403), ("Key", null, [$"Authorization: {key}"], 403), ("ohne Anmeldung", null, [], 401),
            ("Passwortpflicht", pflicht, [], 403)
        })
        {
            var antworten = new List<Rohantwort>();
            foreach (var ziel in new[] { "pk", "zz", "PK", "ab" })
            {
                antworten.Add(await welt.SendeRohMitKoepfenAsync("GET", $"/api/personen/{ziel}/kuerzel-folgen?neu=x1", cookie, null, false, koepfe));
            }

            Assert.That(antworten.Select(antwort => antwort.Status), Has.All.EqualTo(status), name);
            Assert.That(antworten.SelectMany(antwort => antwort.Kopfzeilen), Has.None.StartWith("etag:"), name);
            Assert.That(antworten.Select(antwort => $"{antwort.Status}\n{string.Join('\n', antwort.VergleichbareKopfzeilen)}\n{Convert.ToHexString(antwort.Koerper)}").Distinct().Count(),
                Is.EqualTo(1), $"{name}: kein Ziel verrät sich durch die Antwort");
        }

        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task G24_Wenn_ein_Nicht_Superadmin_den_Stand_der_Superadmin_Person_nennt_dann_weist_ein_Stand_nichts_aus()
    {
        await using var welt = await GegebenDieSechsPersonenAsync();
        var vorher = await welt.ZustandAsync();

        foreach (var kopf in new[] { "If-Match: \"person-1\"", "If-Match: \"person-1\"\r\nX-KanbanE-Wer: sa", "X-Forwarded-User: sa" })
        {
            var antwort = await welt.SendeRohMitKoepfenAsync("PUT", "/api/personen/sa/kuerzel?superadmin=true", welt.Mi, Bestaetigt("root"), false,
                kopf.Split("\r\n"));

            Assert.That((antwort.Status, Encoding.UTF8.GetString(antwort.Koerper)), Is.EqualTo((403, """{"fehler":"recht.fehlt"}""")), kopf);
        }

        Assert.That(await welt.ZustandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task G35_Wenn_ein_Benutzer_geloescht_wird_dann_entsteht_keine_andere_Person_und_der_Wechsel_verhaelt_sich_mit_Stand_wie_ohne()
    {
        await using var welt = await GegebenDieSechsPersonenAsync();
        Assert.That((await welt.LegeBenutzerAnAsync("tk", "tk")).Status, Is.EqualTo(201));
        var stand = await welt.StandDerFolgenAsync("jb", "jbx");

        var geloescht = await welt.LoescheBenutzerAsync("jb");
        var tkGeloescht = await welt.LoescheBenutzerAsync("tk");
        var neuerBenutzer = await welt.LegeBenutzerAnAsync("neuer-jb", "jb");
        var neuePerson = await welt.LegePersonAnAsync(welt.Superadmin, "jb", "Neue Person");
        var mitStand = await WechselRohAsync(welt, "jb", Bestaetigt("jbx"), welt.Superadmin, $"If-Match: {stand}");
        var ohneStand = await WechselRohAsync(welt, "tk", Bestaetigt("tkx"), welt.Superadmin);

        Assert.That((geloescht.Status, tkGeloescht.Status), Is.EqualTo((200, 200)), geloescht.Inhalt);
        Assert.That((neuerBenutzer.Status, neuePerson.Status), Is.EqualTo((409, 409)), "auch ein früheres Kürzel bleibt vergeben");
        Assert.That(mitStand.Status, Is.Not.EqualTo(412), "das Löschen eines Benutzers erzeugt keine andere Person");
        Assert.That(mitStand.Status, Is.EqualTo(ohneStand.Status), "mit Stand verhält sich der Wechsel wie ohne");
    }

    [Test]
    public async Task G40_Wenn_eine_Marke_als_Stand_Kuerzel_und_Pfad_gesendet_wird_dann_steht_sie_nie_im_Protokoll_und_die_412_nennt_nur_den_Grund()
    {
        const string marke = "Marke228x";
        await using var welt = await GegebenDieSechsPersonenAsync();
        var stand = await welt.StandDerFolgenAsync("pk", "x1");

        var alsStand = await WechselRohAsync(welt, "pk", Bestaetigt("pko"), welt.Superadmin, $"If-Match: {marke}");
        var inAnfuehrung = await WechselRohAsync(welt, "pk", Bestaetigt("pko"), welt.Superadmin, $"If-Match: \"{marke}\"");
        var alsKuerzel = await WechselRohAsync(welt, "pk", Bestaetigt(marke), welt.Superadmin, $"If-Match: {stand}");
        var alsPfad = await WechselRohAsync(welt, marke, Bestaetigt("pko"), welt.Superadmin, $"If-Match: {stand}");
        var alsName = await welt.LegePersonAnAsync(welt.Superadmin, "mk", marke);
        var mitNamen = await WechselRohAsync(welt, "mk", Bestaetigt("pko"), welt.Superadmin, $"If-Match: {stand}");
        var eintraege = await welt.ProtokollNachDemBeendenAsync();

        Assert.That((alsStand.Status, inAnfuehrung.Status, alsPfad.Status, alsName.Status), Is.EqualTo((412, 412, 404, 201)), "die Marke erreicht den Weg");
        Assert.That(alsKuerzel.Status, Is.EqualTo(400));
        Assert.That(mitNamen.Status, Is.EqualTo(412), "fremder Stand an einer Person mit Marke im Namen");
        Assert.That(eintraege.Where(zeile => zeile.Contains(marke, StringComparison.Ordinal)), Is.Empty, "weder Marke noch Name noch Stand im Protokoll");
        Assert.That(eintraege.Count(zeile => zeile.Contains("\"grund\":\"ausgetauscht\"", StringComparison.Ordinal)), Is.GreaterThanOrEqualTo(3));
        Assert.That(eintraege.Any(zeile => zeile.Contains(stand, StringComparison.Ordinal) || zeile.Contains("person-", StringComparison.Ordinal)), Is.False);
    }

    private static Task<Rohantwort> WechselRohAsync(KuerzelAendern welt, string pfad, string koerper, string? cookie, string? kopf = null, string inhaltstyp = "application/json",
        bool kopfAlsUtf8 = false)
    {
        var koepfe = new List<string>();
        if (kopf is not null)
        {
            koepfe.Add(kopf);
        }

        if (inhaltstyp != "application/json")
        {
            koepfe.Add($"Content-Type: {inhaltstyp}");
        }

        return welt.SendeRohMitKoepfenAsync("PUT", $"/api/personen/{pfad}/kuerzel", cookie, koerper, kopfAlsUtf8, [.. koepfe]);
    }

    private static Task<Rohantwort> SendeAsync(KuerzelAendern welt, string pfad, string koerper, string? cookie, string? typ, string[] koepfe) =>
        welt.SendeRohMitKoepfenAsync("PUT", $"/api/personen/{pfad}/kuerzel", cookie, koerper, false, typ is null ? koepfe : [.. koepfe, $"Content-Type: {typ}"]);

    private static string Bestaetigt(string neu) => KuerzelApi.Bestaetigt(neu);

    private static string Fehlercode(Rohantwort antwort)
    {
        using var dokument = System.Text.Json.JsonDocument.Parse(antwort.Koerper);
        return dokument.RootElement.TryGetProperty("fehler", out var fehler) ? fehler.GetString() ?? "" : "";
    }

    private static string[] FeldnamenAus(Rohantwort antwort)
    {
        using var dokument = System.Text.Json.JsonDocument.Parse(antwort.Koerper);
        return dokument.RootElement.EnumerateObject().Select(feld => feld.Name).Order(StringComparer.Ordinal).ToArray();
    }

    private static int IdAus(string stand) => int.Parse(IdMuster().Match(stand).Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);

    private static string Kurz(string wert) => wert.Length > 40 ? wert[..40] + "…" : wert;

    // Gestalt der 412 (G22): nur der Code im Rumpf, kein Stand, kein Zwischenspeicher, byte-gleich über alle Ursachen.
    private static void PruefeGestaltDer412(IReadOnlyList<Rohantwort> antworten)
    {
        Assert.That(antworten, Is.Not.Empty);
        foreach (var antwort in antworten)
        {
            Assert.That(antwort.Status, Is.EqualTo(412));
            Assert.That(Encoding.UTF8.GetString(antwort.Koerper), Is.EqualTo(Ausgetauscht));
            Assert.That(antwort.Kopfzeilen, Has.Some.StartWith("content-type: application/json"));
            Assert.That(antwort.Kopfzeilen, Has.Some.EqualTo("cache-control: no-store"));
            Assert.That(antwort.Kopfzeilen, Has.Some.EqualTo("x-content-type-options: nosniff"));
            Assert.That(antwort.Kopfzeilen, Has.None.StartWith("etag:").And.None.StartWith("location:").And.None.StartWith("access-control-allow"));
        }

        Assert.That(antworten.Select(antwort => string.Join('\n', antwort.VergleichbareKopfzeilen) + Convert.ToHexString(antwort.Koerper)).Distinct().Count(),
            Is.EqualTo(1), "byte-gleich über alle Ursachen: kein Orakel, ob der Stand fremd, unlesbar oder die Person ausgetauscht war");
    }

    private static async Task<KuerzelAendern> GegebenDieSechsPersonenAsync()
    {
        var welt = await KuerzelAendern.GegebenEingerichtetMitMiJbUndBoardAsync();
        try
        {
            foreach (var kuerzel in Agenten)
            {
                await welt.GegebenEinAgentAsync(welt.Superadmin, kuerzel, $"Agent {kuerzel}");
            }

            return welt;
        }
        catch
        {
            await welt.DisposeAsync();
            throw;
        }
    }

    [GeneratedRegex("^\"person-([1-9][0-9]*)\"$")]
    private static partial Regex IdMuster();
}
