using System.Diagnostics;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Agenten;
using KanbanE.AcceptanceTests.Testsprache.Keys;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Agenten;

// R00147 (I0046, ADR-0101, Angriffsmatrix I0046): ein Agent (Key mit dem Kopf X-KanbanE-Wer eines Agenten) ändert nie die Einstellungen eines Boards. Die 14 Wege, die der Key als
// eigene Person bedient (Spalten, Klassen, Termine, Rechte), weisen ihn mit 403 agent.einstellung-gesperrt ab — vor Pfad, Körper und Sicht des Boards, ohne Orakel.
[TestFixture]
[Category("Akzeptanz")]
public sealed class AgentensperreTests
{
    private const string Gesperrt = """{"fehler":"agent.einstellung-gesperrt"}""";

    private sealed record Weg(string Name, string Methode, Func<string, string> Pfad, string? Koerper);

    private static string Koerper(string json) => json;

    private static Weg[] Wege(int spalte) =>
    [
        new("spalte-anlegen", "POST", s => $"/api/boards/{s}/spalten", """{"name":"Neu"}"""),
        new("spalte-umbenennen", "PUT", s => $"/api/boards/{s}/spalten/{spalte}/name", """{"name":"Anders"}"""),
        new("spalte-ordnen", "PUT", s => $"/api/boards/{s}/spalten/{spalte}/stelle", """{"index":0}"""),
        new("spalte-einstellen", "PATCH", s => $"/api/boards/{s}/spalten/{spalte}/einstellungen", """{"farbe":"teal"}"""),
        new("spalte-entfernen", "DELETE", s => $"/api/boards/{s}/spalten/{spalte}", null),
        new("klasse-anlegen", "POST", s => $"/api/boards/{s}/klassen", """{"schluessel":"risiko","bezeichnung":"Risiko","farbe":"orange"}"""),
        new("klasse-aendern", "PUT", s => $"/api/boards/{s}/klassen/risiko", """{"bezeichnung":"Anders","farbe":"teal"}"""),
        new("klasse-entfernen", "DELETE", s => $"/api/boards/{s}/klassen/risiko", null),
        new("klassenquelle", "PUT", s => $"/api/boards/{s}/klassenquelle", """{"quelle":"eigene"}"""),
        new("termin-setzen", "POST", s => $"/api/boards/{s}/termine", """{"name":"Release","datum":"2026-12-15","farbe":"red","linie":"gestrichelt","staerke":"dick"}"""),
        new("termin-aendern", "PUT", s => $"/api/boards/{s}/termine/1", """{"name":"Release","datum":"2026-12-16","farbe":"red","linie":"gestrichelt","staerke":"dick","version":1}"""),
        new("termin-entfernen", "DELETE", s => $"/api/boards/{s}/termine/1?version=1", null),
        new("recht-setzen", "PUT", s => $"/api/boards/{s}/rechte/jb", """{"stufe":"bearbeiten"}"""),
        new("recht-entziehen", "DELETE", s => $"/api/boards/{s}/rechte/jb", null)
    ];

    // Vierzehn Wege: die 5 Spalten (inkl. Einstellungen, I0076), 4 Klassen (inkl. Quelle), 3 Termine, 2 Rechte; hier 14 Einträge.
    [Test]
    public void Wenn_die_Wege_der_Einstellungen_gezaehlt_werden_dann_sind_es_vierzehn()
    {
        Assert.That(Wege(1), Has.Length.EqualTo(14));
    }

    [Test]
    public async Task Wenn_ein_Agent_einen_der_vierzehn_Wege_ruft_dann_ist_es_403_agent_einstellung_gesperrt_und_nichts_aendert_sich()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.Keys.SetzeStufeVonMiAufEntwicklungAsync(3);
        var vorher = await fall.Keys.ZustandAsync();

        foreach (var weg in Wege(fall.Keys.Entwicklung.Spalte))
        {
            foreach (var koerper in new[] { weg.Koerper, weg.Koerper is null ? null : "kein json {{{", weg.Koerper is null ? null : "" })
            {
                var antwort = await fall.Keys.RufeAsync(weg.Methode, weg.Pfad("entwicklung"), fall.Factory, inhalt: koerper, zusatzkoepfe: AlsAgent.Mit("entw"));
                Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((403, Gesperrt)), $"{weg.Name} mit Körper {koerper}");
            }
        }

        Assert.That(await fall.Keys.ZustandAsync(), Is.EqualTo(vorher), "kein Agent hat etwas geändert");
    }

    [Test]
    public async Task Wenn_ein_Agent_ein_unsichtbares_oder_unbekanntes_Board_trifft_dann_ist_die_Antwort_dieselbe_wie_am_sichtbaren_ohne_Orakel()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.Keys.SetzeStufeVonMiAufEntwicklungAsync(3);
        await LegeArchiviertesBoardAnAsync(fall);

        foreach (var weg in Wege(fall.Keys.Entwicklung.Spalte))
        {
            var antworten = new List<(int Status, string Inhalt)>();
            foreach (var slug in new[] { "entwicklung", "personal", "altsystem", "gibtesnicht" })
            {
                var antwort = await fall.Keys.RufeAsync(weg.Methode, weg.Pfad(slug), fall.Factory, inhalt: weg.Koerper, zusatzkoepfe: AlsAgent.Mit("entw"));
                antworten.Add((antwort.Status, antwort.Inhalt));
            }

            Assert.That(antworten.Distinct().ToList(), Is.EqualTo(new[] { (403, Gesperrt) }), $"{weg.Name}: sichtbar, unsichtbar, unbekannt byte-gleich");
        }
    }

    // R00149 F0122 (I0076): der Key von mi mit Agentenkopf an den Spalteneinstellungen — Id „abc“ (400 `spalte.ungueltig` nach der Sperre), die Id der Spalte, ein unbekannter Slug und
    // jede Körperform (gültig, kaputt, fehlend): byte-gleich 403, nichts geschrieben; ohne Kopf kommt derselbe Key an die Spalte (Kontrolle).
    [Test]
    public async Task Wenn_ein_Agent_die_Einstellungen_einer_Spalte_mit_jeder_Id_und_jedem_Koerper_ruft_dann_ist_es_dieselbe_403_vor_Pfad_und_Koerper()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.Keys.SetzeStufeVonMiAufEntwicklungAsync(3);
        var vorher = await fall.Keys.ZustandAsync();
        var spalte = fall.Keys.Entwicklung.Spalte;

        foreach (var (slug, id) in new[] { ("entwicklung", spalte.ToString()), ("entwicklung", "abc"), ("gibtesnicht", spalte.ToString()), ("gibtesnicht", "abc") })
        {
            foreach (var koerper in new string?[] { """{"wipGrenze":3}""", "kein json {{{", "", null })
            {
                var antwort = await fall.Keys.RufeAsync("PATCH", $"/api/boards/{slug}/spalten/{id}/einstellungen", fall.Factory, inhalt: koerper, zusatzkoepfe: AlsAgent.Mit("entw"));
                Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((403, Gesperrt)), $"{slug}/{id} mit Körper {koerper ?? "(fehlt)"}");
            }
        }

        Assert.That(await fall.Keys.ZustandAsync(), Is.EqualTo(vorher), "kein Agent hat etwas geändert");
        var alsMi = await fall.Keys.RufeAsync("PATCH", $"/api/boards/entwicklung/spalten/{spalte}/einstellungen", fall.Factory, inhalt: """{"wipGrenze":3}""");
        Assert.That(alsMi.Status, Is.EqualTo(200), "Kontrolle: mi selbst mit demselben Key ohne Kopf darf: " + alsMi.Inhalt);
    }

    // Ein Board „Altsystem“, auf dem mi Administratorin ist und das archiviert wurde (für Nicht-Administratoren verborgen, für den Agenten dieselbe 403).
    internal static async Task LegeArchiviertesBoardAnAsync(AlsAgent fall)
    {
        await fall.Keys.LegeBoardMitStufeVonMiAnAsync("Altsystem", 3);
        var archiviert = await fall.Keys.RufeAsync("PUT", "/api/boards/altsystem/archivierung", cookie: fall.Keys.Superadmin);
        Assert.That(archiviert.Status, Is.EqualTo(200), archiviert.Inhalt);
    }

    [Test]
    public async Task Wenn_ein_Agent_einen_Rumpf_ankuendigt_und_nie_liefert_dann_antwortet_der_Host_sofort_mit_403_und_nie_mit_408()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.Keys.SetzeStufeVonMiAufEntwicklungAsync(3);

        foreach (var weg in Wege(fall.Keys.Entwicklung.Spalte).Where(weg => weg.Koerper is not null))
        {
            foreach (var gestueckelt in new[] { false, true })
            {
                var uhr = Stopwatch.StartNew();
                var statuszeile = await fall.Keys.Instanz.SendeNurKopfMitKopfzeilenAsync(weg.Methode, weg.Pfad("entwicklung"),
                    [$"Authorization: {fall.Factory}", "X-KanbanE-Wer: entw"], 100000, gestueckelt);
                uhr.Stop();

                Assert.That(statuszeile, Does.StartWith("HTTP/1.1 403 "), $"{weg.Name} (chunked: {gestueckelt}): vor dem ersten Körperbyte, nie 408");
                Assert.That(uhr.Elapsed, Is.LessThan(TimeSpan.FromSeconds(4)), $"{weg.Name}: kein Warten auf den Körper");
            }
        }
    }

    [Test]
    public async Task Wenn_mi_mit_ihrem_Key_ohne_Kopf_oder_mit_dem_Kopf_mi_einrichtet_dann_gelingt_jeder_Weg_wie_mit_der_Sitzung()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.Keys.SetzeStufeVonMiAufEntwicklungAsync(3);
        var keys = fall.Keys;
        const string Board = "entwicklung";

        async Task<Apiantwort> Ruf(string methode, string pfad, string? inhalt, string? kopf) =>
            await keys.RufeAsync(methode, pfad, fall.Factory, inhalt: inhalt, zusatzkoepfe: kopf is null ? null : AlsAgent.Mit(kopf));

        var angelegt = await Ruf("POST", $"/api/boards/{Board}/spalten", """{"name":"Neu"}""", null);
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        var neu = JsonDocument.Parse(angelegt.Inhalt).RootElement.GetProperty("id").GetInt32();
        Assert.That((await Ruf("PUT", $"/api/boards/{Board}/spalten/{neu}/name", """{"name":"Anders"}""", "mi")).Status, Is.EqualTo(200));
        Assert.That((await Ruf("PUT", $"/api/boards/{Board}/spalten/{neu}/stelle", """{"index":0}""", null)).Status, Is.EqualTo(200));
        Assert.That((await Ruf("DELETE", $"/api/boards/{Board}/spalten/{neu}", null, "mi")).Status, Is.EqualTo(204));

        Assert.That((await Ruf("PUT", $"/api/boards/{Board}/klassenquelle", """{"quelle":"eigene"}""", null)).Status, Is.EqualTo(200));
        Assert.That((await Ruf("POST", $"/api/boards/{Board}/klassen", """{"schluessel":"risiko","bezeichnung":"Risiko","farbe":"orange"}""", "mi")).Status, Is.EqualTo(201));
        Assert.That((await Ruf("PUT", $"/api/boards/{Board}/klassen/risiko", """{"bezeichnung":"Anders","farbe":"teal"}""", null)).Status, Is.EqualTo(200));
        Assert.That((await Ruf("DELETE", $"/api/boards/{Board}/klassen/risiko", null, "mi")).Status, Is.EqualTo(204));

        var termin = await Ruf("POST", $"/api/boards/{Board}/termine", """{"name":"Release","datum":"2026-12-15","farbe":"red","linie":"gestrichelt","staerke":"dick"}""", null);
        Assert.That(termin.Status, Is.EqualTo(201), termin.Inhalt);
        var id = JsonDocument.Parse(termin.Inhalt).RootElement.GetProperty("id").GetInt32();
        var geaendert = await Ruf("PUT", $"/api/boards/{Board}/termine/{id}",
            """{"name":"Release","datum":"2026-12-16","farbe":"red","linie":"gestrichelt","staerke":"dick","version":1}""", "mi");
        Assert.That(geaendert.Status, Is.EqualTo(200), geaendert.Inhalt);
        Assert.That((await Ruf("DELETE", $"/api/boards/{Board}/termine/{id}?version=2", null, null)).Status, Is.EqualTo(204));

        var setzen = await Ruf("PUT", $"/api/boards/{Board}/rechte/jb", """{"stufe":"bearbeiten"}""", "mi");
        Assert.That(setzen.Status, Is.EqualTo(200), setzen.Inhalt);
        Assert.That((await Ruf("DELETE", $"/api/boards/{Board}/rechte/jb", null, null)).Status, Is.EqualTo(204));
        var letzter = await Ruf("DELETE", $"/api/boards/{Board}/rechte/mi", null, null);
        Assert.That((letzter.Status, letzter.Inhalt), Is.EqualTo((409, """{"fehler":"recht.letzter-administrator"}""")), "der letzte Administrator bleibt");
        var superadmin = await Ruf("PUT", $"/api/boards/{Board}/rechte/sa", """{"stufe":"bearbeiten"}""", null);
        Assert.That((superadmin.Status, superadmin.Inhalt), Is.EqualTo((409, """{"fehler":"recht.superadmin"}""")));
        var unbekannt = await Ruf("DELETE", $"/api/boards/{Board}/rechte/zz87zz", null, "mi");
        Assert.That((unbekannt.Status, unbekannt.Inhalt), Is.EqualTo((404, """{"fehler":"benutzer.unbekannt"}""")));
    }

    [Test]
    public async Task Wenn_ein_Key_als_eigene_Person_ohne_Recht_oder_ohne_Sicht_einrichtet_dann_ist_es_403_recht_fehlt_und_404_wie_bei_der_Sitzung()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.Keys.SetzeStufeVonMiAufEntwicklungAsync(2);
        var bearbeitenNur = await fall.Keys.RufeAsync("PUT", $"/api/boards/entwicklung/spalten/{fall.Keys.Entwicklung.Spalte}/name", fall.Factory, inhalt: """{"name":"X"}""");
        var sitzung = await fall.Keys.RufeAsync("PUT", $"/api/boards/entwicklung/spalten/{fall.Keys.Entwicklung.Spalte}/name", cookie: await fall.SitzungVonMiAsync(),
            inhalt: """{"name":"X"}""");
        Assert.That((bearbeitenNur.Status, bearbeitenNur.Inhalt), Is.EqualTo((403, """{"fehler":"recht.fehlt"}""")));
        Assert.That((bearbeitenNur.Status, bearbeitenNur.Inhalt), Is.EqualTo((sitzung.Status, sitzung.Inhalt)));

        var unsichtbar = await fall.Keys.RufeAsync("PUT", "/api/boards/personal/spalten/1/name", fall.Factory, inhalt: """{"name":"X"}""");
        var unbekannt = await fall.Keys.RufeAsync("PUT", "/api/boards/gibtesnicht/spalten/1/name", fall.Factory, inhalt: """{"name":"X"}""");
        Assert.That((unsichtbar.Status, unsichtbar.Inhalt), Is.EqualTo((404, """{"fehler":"board.nicht-gefunden"}""")).Or.EqualTo((404, unbekannt.Inhalt)));
        Assert.That(unsichtbar.Inhalt, Is.EqualTo(unbekannt.Inhalt), "kein Orakel zwischen unsichtbar und unbekannt");
    }

    [Test]
    public async Task Wenn_ein_Key_einen_Sitzungsweg_der_Einstellungen_ruft_dann_bleibt_es_403_sitzung_erforderlich_auch_fuer_einen_Agenten()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.Keys.SetzeStufeVonMiAufEntwicklungAsync(3);

        foreach (var (methode, pfad, koerper) in new[]
                 {
                     ("GET", "/api/boards/entwicklung/rechte", (string?)null),
                     ("PUT", "/api/boards/entwicklung/titel", """{"titel":"Neu"}"""),
                     ("PUT", "/api/boards/entwicklung/archivierung", null)
                 })
        {
            foreach (var kopf in new[] { Array.Empty<string>(), ["entw"] })
            {
                var antwort = await fall.Keys.RufeAsync(methode, pfad, fall.Factory, inhalt: koerper, zusatzkoepfe: AlsAgent.Mit(kopf));
                Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((403, """{"fehler":"anmeldung.sitzung-erforderlich"}""")), $"{methode} {pfad} {string.Join(',', kopf)}");
            }
        }
    }

    [Test]
    public async Task Wenn_der_Kopf_ungueltig_oder_fremd_ist_dann_kommt_der_wer_Fehler_vor_der_Sperre_und_ohne_Kopf_erreicht_der_Key_den_Weg()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.Keys.SetzeStufeVonMiAufEntwicklungAsync(3);
        var pfad = $"/api/boards/entwicklung/spalten/{fall.Keys.Entwicklung.Spalte}/name";

        var ungueltig = await fall.Keys.RufeAsync("PUT", pfad, fall.Factory, inhalt: """{"name":"X"}""", zusatzkoepfe: AlsAgent.Mit("ABCDEFGHI"));
        var fremd = await fall.Keys.RufeAsync("PUT", pfad, fall.Factory, inhalt: """{"name":"X"}""", zusatzkoepfe: AlsAgent.Mit("jb"));
        var unbekannt = await fall.Keys.RufeAsync("PUT", pfad, fall.Factory, inhalt: """{"name":"X"}""", zusatzkoepfe: AlsAgent.Mit("xyz"));
        var stillgelegt = await fall.Keys.RufeAsync("PUT", pfad, fall.Factory, inhalt: """{"name":"X"}""", zusatzkoepfe: AlsAgent.Mit("zz"));
        var leer = await fall.Keys.RufeAsync("PUT", pfad, fall.Factory, inhalt: """{"name":"X"}""", zusatzkoepfe: AlsAgent.Mit(""));
        var doppelt = await fall.Keys.RufeAsync("PUT", pfad, fall.Factory, inhalt: """{"name":"X"}""", zusatzkoepfe: AlsAgent.Mit("entw", "entw"));

        Assert.Multiple(() =>
        {
            Assert.That((ungueltig.Status, ungueltig.Inhalt), Is.EqualTo((400, """{"fehler":"wer.ungueltig"}""")));
            Assert.That((fremd.Status, fremd.Inhalt), Is.EqualTo((403, """{"fehler":"wer.keine-vertretung"}""")));
            Assert.That((unbekannt.Status, unbekannt.Inhalt), Is.EqualTo((403, """{"fehler":"wer.unbekannt"}""")));
            Assert.That(stillgelegt.Inhalt, Does.Not.Contain("agent.einstellung-gesperrt").And.Contain("wer."), "ein stillgelegter Agent bleibt ein wer-Fehler");
            Assert.That((leer.Status, leer.Inhalt), Is.EqualTo((400, """{"fehler":"wer.ungueltig"}""")), "ein leerer Kopf ist kein „kein Kopf“");
            Assert.That((doppelt.Status, doppelt.Inhalt), Is.EqualTo((400, """{"fehler":"wer.ungueltig"}""")), "zwei Köpfe sind ungültig");
        });
    }

    [Test]
    public async Task Wenn_ein_Agent_mit_einem_frischen_Key_gesperrt_wird_dann_wird_nur_zuletzt_benutzt_vermerkt_und_zuletzt_als_bleibt_leer_und_das_Protokoll_nennt_keinen_Wortlaut()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.Keys.SetzeStufeVonMiAufEntwicklungAsync(3);
        var frisch = "Bearer " + System.Text.Json.JsonDocument.Parse((await fall.Keys.LegeKeyAnAsync("frisch", await fall.SitzungVonMiAsync())).Inhalt).RootElement.GetProperty("schluessel").GetString();
        const string abfrage = "SELECT CONCAT(CASE WHEN ZuletztBenutztAm IS NULL THEN 'ohne' ELSE 'mit' END, '/', COALESCE(CONVERT(varchar(20), ZuletztAlsPersonId), 'null')) FROM dbo.ApiKey WHERE Name = 'frisch'";
        Assert.That(await fall.LiesTextAsync(abfrage), Is.EqualTo("ohne/null"), "Positivkontrolle: der Key war nie in Benutzung");

        var antwort = await fall.Keys.RufeAsync("PUT", $"/api/boards/entwicklung/spalten/{fall.Keys.Entwicklung.Spalte}/name", frisch,
            inhalt: """{"name":"Geheimer Wortlaut XYZ"}""", zusatzkoepfe: AlsAgent.Mit("entw"));

        Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((403, Gesperrt)));
        Assert.That(await fall.LiesTextAsync(abfrage), Is.EqualTo("mit/null"), "eine Abweisung vermerkt „zuletzt benutzt“, nie „zuletzt als“ (A00110)");
        var protokoll = string.Join('\n', fall.Keys.Instanz.Konsolenprotokoll().Select(zeile => zeile.ToString()));
        Assert.That(protokoll, Does.Not.Contain("Geheimer Wortlaut"));
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Wenn_der_Key_als_eigene_Person_die_Grenze_der_Koerper_trifft_dann_gilt_2048_bzw_1024_und_ein_Byte_mehr_wird_abgewiesen_ohne_Wirkung(bool gestueckelt)
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.Keys.SetzeStufeVonMiAufEntwicklungAsync(3);
        var vorher = await fall.Keys.ZustandAsync();

        // Termine: ein zu großer Körper ist dort (Bestand, ADR-0084) 400 anfrage.ungueltig; 413 für Termine ist ein Sollte der Matrix (E7), nicht gebaut.
        foreach (var (methode, pfad, grenze, status, fehler) in new[]
                 {
                     ("POST", "/api/boards/entwicklung/spalten", 2048, 413, "anfrage.zu-gross"), ("POST", "/api/boards/entwicklung/klassen", 2048, 413, "anfrage.zu-gross"),
                     ("POST", "/api/boards/entwicklung/termine", 2048, 400, "anfrage.ungueltig"), ("PUT", "/api/boards/entwicklung/rechte/jb", 1024, 413, "anfrage.zu-gross")
                 })
        {
            var zuGross = new string('x', grenze + 1);
            var antwort = await fall.Keys.Instanz.SendeAsync(new Apianfrage(new HttpMethod(methode), pfad, zuGross, "application/json", Autorisierung: fall.Factory, Gestueckelt: gestueckelt));
            Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((status, $$"""{"fehler":"{{fehler}}"}""")), $"{methode} {pfad}: {grenze + 1} Byte");
            var amLimit = await fall.Keys.Instanz.SendeAsync(new Apianfrage(new HttpMethod(methode), pfad, new string('x', grenze), "application/json", Autorisierung: fall.Factory, Gestueckelt: gestueckelt));
            Assert.That(amLimit.Inhalt, Does.Not.Contain("anfrage.zu-gross"), $"{methode} {pfad}: {grenze} Byte gelten (400 für ungültigen Inhalt, nie 413)");
        }

        Assert.That(await fall.Keys.ZustandAsync(), Is.EqualTo(vorher), "nichts geschrieben");
    }

    [Test]
    public async Task Wenn_ein_Agent_den_Fangweg_trifft_dann_bleibt_es_404_und_405_wie_fuer_den_Key_als_eigene_Person_und_nichts_aendert_sich()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.Keys.SetzeStufeVonMiAufEntwicklungAsync(3);
        var vorher = await fall.Keys.ZustandAsync();

        foreach (var (methode, pfad, status) in new[] { ("PATCH", "/api/boards/entwicklung/spalten", 405), ("GET", "/api/gibt/es/nicht", 404), ("POST", "/api/boards/entwicklung/spalten/1/2/3", 404) })
        {
            var agent = await fall.Keys.RufeAsync(methode, pfad, fall.Factory, inhalt: methode == "GET" ? null : """{"name":"X"}""", zusatzkoepfe: AlsAgent.Mit("entw"));
            var ich = await fall.Keys.RufeAsync(methode, pfad, fall.Factory, inhalt: methode == "GET" ? null : """{"name":"X"}""");
            Assert.That(agent.Status, Is.EqualTo(status), $"{methode} {pfad}: {agent.Inhalt}");
            Assert.That((agent.Status, agent.Inhalt), Is.EqualTo((ich.Status, ich.Inhalt)), $"{methode} {pfad}: der Fangweg unterscheidet den Agenten nie");
        }

        Assert.That(await fall.Keys.ZustandAsync(), Is.EqualTo(vorher));
    }

    // PO #49: ein Agent legt mit dem Key von mi ein Board an (mi ist Administratorin), ändert aber dessen Einstellungen nie.
    [Test]
    public async Task Wenn_der_Agent_ein_Board_anlegt_dann_ist_mi_Administratorin_und_jede_Einstellung_daran_ist_403_agent_einstellung_gesperrt()
    {
        await using var fall = await AlsAgent.GegebenAsync();

        var angelegt = await fall.Keys.RufeAsync("POST", "/api/boards", fall.Factory, inhalt: """{"titel":"Agentenboard"}""", zusatzkoepfe: AlsAgent.Mit("entw"));
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        var lesen = await fall.Keys.RufeAsync("GET", "/api/boards/agentenboard", fall.Factory, zusatzkoepfe: AlsAgent.Mit("entw"));
        Assert.That(lesen.Status, Is.EqualTo(200), lesen.Inhalt);
        using var dokument = JsonDocument.Parse(lesen.Inhalt);
        Assert.That(dokument.RootElement.GetProperty("recht").GetString(), Is.EqualTo("administrator"), "mi ist Administratorin des Boards, das ihr Agent anlegte");
        var inArbeit = dokument.RootElement.GetProperty("spalten").EnumerateArray().Single(spalte => spalte.GetProperty("name").GetString() == "In Arbeit").GetProperty("id").GetInt32();
        var vorher = await fall.Keys.ZustandAsync();

        var umbenennen = await fall.Keys.RufeAsync("PUT", $"/api/boards/agentenboard/spalten/{inArbeit}/name", fall.Factory, inhalt: """{"name":"Doing"}""", zusatzkoepfe: AlsAgent.Mit("entw"));

        Assert.That((umbenennen.Status, umbenennen.Inhalt), Is.EqualTo((403, Gesperrt)));
        Assert.That(await fall.Keys.ZustandAsync(), Is.EqualTo(vorher));
        var alsMi = await fall.Keys.RufeAsync("PUT", $"/api/boards/agentenboard/spalten/{inArbeit}/name", fall.Factory, inhalt: """{"name":"Doing"}""");
        Assert.That(alsMi.Status, Is.EqualTo(200), "Kontrolle: mi selbst mit demselben Key ohne Kopf darf");
    }

    // R00147 Beschreibung: die Wegliste nennt an genau den 14 Wegen die Abweisung; Kurz- und Vollform halten ihre Grenzen (vorher gemessen: 17 612 und 42 765 Byte).
    [Test]
    public async Task Wenn_die_Wegliste_gelesen_wird_dann_nennt_sie_die_Sperre_an_genau_den_14_Wegen_und_die_Groessen_halten_die_Grenzen()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        const string satz = "Ein Agent ändert nie Einstellungen eines Boards (403 agent.einstellung-gesperrt).";

        var kurz = await fall.Keys.RufeAsync("GET", "/api/endpunkte", fall.Factory);
        var voll = await fall.Keys.RufeAsync("GET", "/api/endpunkte?format=voll", fall.Factory);
        var dokument = await fall.Keys.RufeAsync("GET", "/api/openapi.json", fall.Factory);

        TestContext.Out.WriteLine($"Messung Kurzform {kurz.Koerperbytes.Length} Byte, Vollform {voll.Koerperbytes.Length} Byte (Grenzen 24576 und 49152, Schwelle 22118), Satz {System.Text.Encoding.UTF8.GetByteCount(satz)} Byte");
        Assert.That(kurz.Koerperbytes.Length, Is.LessThanOrEqualTo(KanbanE.AcceptanceTests.Testsprache.Api.Endpunktgrenzen.Kurzformschwelle));
        Assert.That(voll.Koerperbytes.Length, Is.LessThanOrEqualTo(KanbanE.AcceptanceTests.Testsprache.Api.Endpunktgrenzen.Vollform));
        Assert.That(System.Text.Encoding.UTF8.GetByteCount(satz), Is.LessThanOrEqualTo(120));
        using var dokumentJson = JsonDocument.Parse(dokument.Inhalt);
        var mitSperre = new List<string>();
        foreach (var pfad in dokumentJson.RootElement.GetProperty("paths").EnumerateObject())
        {
            foreach (var methode in pfad.Value.EnumerateObject())
            {
                var antworten = methode.Value.TryGetProperty("responses", out var r) ? r.GetRawText() : "";
                if (antworten.Contains("agent.einstellung-gesperrt", StringComparison.Ordinal))
                {
                    mitSperre.Add($"{methode.Name.ToUpperInvariant()} {pfad.Name}");
                }
            }
        }

        Assert.That(mitSperre, Has.Count.EqualTo(14), string.Join(", ", mitSperre));
        Assert.That(System.Text.RegularExpressions.Regex.Unescape(voll.Inhalt), Does.Contain(satz), "der Satz zur Regel steht einmal in der Beschreibung des Kopfes (ausweis.wer)");
    }
}
