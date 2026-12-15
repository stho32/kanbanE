using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Boards;

// Testsprache „Spalteneinstellungen setzen“ (R00149, I0076): Gegeben „Entwicklung“ mit drei Spalten wie bei „Spalten einrichten“. Alles über die Wege der Anwendung.
internal sealed class Spalteneinstellen(Spalteneinrichten einrichten)
{
    private const string Slug = "entwicklung";
    private const string FuenfWerte = """{"wipGrenze":3,"notiz":"nur Fertiges","farbe":"green","eigentuemer":"human","datumstrenner":true}""";
    private SpaltenApi Api => einrichten.Api;
    private string Mi => einrichten.Mi;

    public static async Task<Spalteneinstellen> GegebenEntwicklungAsync() => new(await Spalteneinrichten.GegebenEntwicklungAsync());

    public Spalteneinrichten Einrichten => einrichten;

    public ValueTask DisposeAsync() => einrichten.DisposeAsync();

    // Erster Test (A00158): die fünf Werte, die Antwort nennt den ganzen Stand, das Lesen des Boards trägt sie je Spalte, jb liest dieselben Werte.
    public async Task DannSetztMiDieFuenfWerteUndAlleLesendenSehenSieAsync()
    {
        var inArbeit = await einrichten.IdAsync("In Arbeit");

        var antwort = await Api.StelleEinAsync(Slug, inArbeit.ToString(), Mi, FuenfWerte);

        Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((200,
            $$$"""{"id":{{{inArbeit}}},"einstellungen":{"wipGrenze":3,"notiz":"nur Fertiges","farbe":"green","eigentuemer":"human","datumstrenner":true}}""")));
        Assert.That(await Api.LiesEinstellungenAsync(Slug, Mi, inArbeit), Is.EqualTo("3|nur Fertiges|green|human|1"));
        Assert.That(await Api.LiesEinstellungenAsync(Slug, einrichten.Vergabe.Cookie("jb"), inArbeit), Is.EqualTo("3|nur Fertiges|green|human|1"), "wer das Board sieht, sieht die Werte");
        Assert.That(await Api.LiesEinstellungenAsync(Slug, Mi, await einrichten.IdAsync("Erledigt")), Is.EqualTo("-|-|-|-|0"), "andere Spalten behalten die Vorgabe");

        var teil = await Api.StelleEinAsync(Slug, inArbeit.ToString(), Mi, """{"notiz":null,"farbe":"teal"}""");
        Assert.That(teil.Inhalt, Is.EqualTo($$$"""{"id":{{{inArbeit}}},"einstellungen":{"wipGrenze":3,"notiz":null,"farbe":"teal","eigentuemer":"human","datumstrenner":true}}"""));
        var gleich = await Api.StelleEinAsync(Slug, inArbeit.ToString(), Mi, """{"notiz":null,"farbe":"teal"}""");
        Assert.That((gleich.Status, gleich.Inhalt), Is.EqualTo((teil.Status, teil.Inhalt)), "dasselbe noch einmal ist 200 mit demselben Stand");
    }

    // Die Folge der Wertfehler: erster Fehler in der Feldreihenfolge, nichts geschrieben.
    public async Task DannGeltenDieWertregelnInDerFeldreihenfolgeUndNichtsWirdGeschriebenAsync()
    {
        var inArbeit = (await einrichten.IdAsync("In Arbeit")).ToString();
        var vorher = await Zeilenbestand.AllerTabellenAsync(einrichten.Vergabe.Verbindung);
        var spaltenvorher = await Zeilenbestand.DerSpaltenAsync(einrichten.Vergabe.Verbindung);
        foreach (var (rumpf, fehler) in new[]
        {
            ("{}", "anfrage.ungueltig"), ("[]", "anfrage.ungueltig"), ("null", "anfrage.ungueltig"), ("""{"unbekannt":1}""", "anfrage.ungueltig"),
            ("""{"farbe":"teal","farbe":"red"}""", "anfrage.ungueltig"), ("""{"notiz":"a","wipGrenze":1,"notiz":"b"}""", "anfrage.ungueltig"),
            ("""{"wipGrenze":0}""", "spalte.wip-ungueltig"), ("""{"wipGrenze":10000}""", "spalte.wip-ungueltig"), ("""{"wipGrenze":-1}""", "spalte.wip-ungueltig"),
            ("""{"wipGrenze":1.5}""", "spalte.wip-ungueltig"), ("""{"wipGrenze":1.0}""", "spalte.wip-ungueltig"), ("""{"wipGrenze":"3"}""", "spalte.wip-ungueltig"),
            ("""{"wipGrenze":1e2}""", "spalte.wip-ungueltig"), ("""{"wipGrenze":true}""", "spalte.wip-ungueltig"), ("""{"wipGrenze":2147483648}""", "spalte.wip-ungueltig"),
            ("""{"notiz":""}""", "spalte.notiz-leer"), ("""{"notiz":"   "}""", "spalte.notiz-leer"), ("""{"notiz":"a\nb"}""", "spalte.notiz-ungueltig"),
            ("""{"notiz":"a\u2028b"}""", "spalte.notiz-ungueltig"), ("""{"notiz":"a\u202eb"}""", "spalte.notiz-ungueltig"), ("""{"notiz":"a\u0000b"}""", "spalte.notiz-ungueltig"),
            ("""{"notiz":5}""", "spalte.notiz-ungueltig"), (JsonSerializer.Serialize(new { notiz = new string('a', 201) }), "spalte.notiz-zu-lang"),
            ("""{"farbe":"Green"}""", "spalte.farbe-ungueltig"), ("""{"farbe":"#00aa00"}""", "spalte.farbe-ungueltig"), ("""{"farbe":""}""", "spalte.farbe-ungueltig"),
            ("""{"farbe":5}""", "spalte.farbe-ungueltig"), ("""{"eigentuemer":"agent"}""", "spalte.eigentuemer-ungueltig"), ("""{"eigentuemer":"Human"}""", "spalte.eigentuemer-ungueltig"),
            ("""{"datumstrenner":null}""", "spalte.datumstrenner-ungueltig"), ("""{"datumstrenner":1}""", "spalte.datumstrenner-ungueltig"),
            ("""{"datumstrenner":"true"}""", "spalte.datumstrenner-ungueltig"),
            // Reihenfolge: wipGrenze, notiz, farbe, eigentuemer, datumstrenner — der erste Fehler zählt, auch wenn er später im Körper steht.
            ("""{"datumstrenner":1,"farbe":"x","notiz":"","wipGrenze":0}""", "spalte.wip-ungueltig"),
            ("""{"datumstrenner":1,"farbe":"x","notiz":""}""", "spalte.notiz-leer"), ("""{"datumstrenner":1,"farbe":"x"}""", "spalte.farbe-ungueltig")
        })
        {
            SpaltenApi.PruefeFehler(await Api.StelleEinAsync(Slug, inArbeit, Mi, rumpf), 400, fehler);
        }

        Assert.That(await Zeilenbestand.AllerTabellenAsync(einrichten.Vergabe.Verbindung), Is.EqualTo(vorher), "keine Abweisung schreibt eine Zeile");
        Assert.That(await Zeilenbestand.DerSpaltenAsync(einrichten.Vergabe.Verbindung), Is.EqualTo(spaltenvorher));
        var grenzen = new[] { """{"wipGrenze":1}""", """{"wipGrenze":9999}""", JsonSerializer.Serialize(new { notiz = new string('a', 200) }),
            JsonSerializer.Serialize(new { notiz = string.Concat(Enumerable.Repeat("😀", 200)) }), """{"datumstrenner":false}""" };
        foreach (var rumpf in grenzen)
        {
            var antwort = await Api.StelleEinAsync(Slug, inArbeit, Mi, rumpf);
            Assert.That(antwort.Status, Is.EqualTo(200), $"{rumpf.Length} Zeichen: {antwort.Inhalt}");
        }
    }

    // Matrix I0075 A, B auf den neuen Weg: Reihenfolge der Abweisung, Sicht vor Recht, Herkunft, Spalte 404 byte-gleich, ungültige Ids; vorher und nachher nichts geschrieben.
    public async Task DannGiltAnDemWegDieFolgeDerAbweisungenAsync()
    {
        var inArbeit = (await einrichten.IdAsync("In Arbeit")).ToString();
        var keyTk = await einrichten.Vergabe.KeyVonAsync("tk");
        var keyXa = await einrichten.Vergabe.KeyVonAsync("xa");
        var rumpf = """{"farbe":"teal"}""";
        var vorher = await Zeilenbestand.AllerTabellenAsync(einrichten.Vergabe.Verbindung);

        SpaltenApi.PruefeFehler(await Api.StelleEinAsync(Slug, inArbeit, null, rumpf), 401, "anmeldung.erforderlich");
        SpaltenApi.PruefeFehler(await Api.StelleEinAsync(Slug, inArbeit, "kanbanE.sitzung=erfunden", rumpf), 401, "anmeldung.erforderlich");
        var mitKey = await Api.StelleEinAsync(Slug, inArbeit, null, rumpf, autorisierung: keyTk);
        SpaltenApi.PruefeFehler(mitKey, 403, "recht.fehlt");
        var keyUnbekannt = await Api.StelleEinAsync("gibt-es-nicht", inArbeit, null, rumpf, autorisierung: keyTk);
        SpaltenApi.PruefeFehler(keyUnbekannt, 404, "board.nicht-gefunden");
        var keyUnsichtbar = await Api.StelleEinAsync(Slug, inArbeit, null, rumpf, autorisierung: keyXa);
        Assert.That((keyUnsichtbar.Status, keyUnsichtbar.Inhalt), Is.EqualTo((keyUnbekannt.Status, keyUnbekannt.Inhalt)), "ein Key ohne Sicht erfährt nichts über die Existenz");
        var unbekannt = await Api.StelleEinAsync("gibt-es-nicht", inArbeit, Mi, rumpf);
        SpaltenApi.PruefeFehler(unbekannt, 404, "board.nicht-gefunden");
        foreach (var wer in new[] { "ab", "xa" })
        {
            var verborgen = await Api.StelleEinAsync(Slug, inArbeit, einrichten.Vergabe.Cookie(wer), rumpf);
            Assert.That((verborgen.Status, verborgen.Inhalt), Is.EqualTo((unbekannt.Status, unbekannt.Inhalt)), $"{wer} sieht das Board nicht");
        }

        foreach (var wer in new[] { "tk", "jb" })
        {
            SpaltenApi.PruefeFehler(await Api.StelleEinAsync(Slug, inArbeit, einrichten.Vergabe.Cookie(wer), rumpf), 403, "recht.fehlt");
        }

        SpaltenApi.PruefeFehler(await Api.StelleEinAsync(Slug, inArbeit, Mi, rumpf, herkunft: "https://boese.example"), 403, "herkunft.unzulaessig");
        // Recht vor Wert und vor Körper: wer nicht darf, erfährt nichts über die Form.
        SpaltenApi.PruefeFehler(await Api.StelleEinAsync(Slug, inArbeit, einrichten.Vergabe.Cookie("tk"), """{"farbe":"kaputt"}"""), 403, "recht.fehlt");
        SpaltenApi.PruefeFehler(await Api.StelleEinAsync(Slug, inArbeit, einrichten.Vergabe.Cookie("tk"), "[", "text/plain"), 403, "recht.fehlt");
        Assert.That(await Zeilenbestand.AllerTabellenAsync(einrichten.Vergabe.Verbindung), Is.EqualTo(vorher), "keine Abweisung schreibt eine Zeile");

        // Spalte: fremde, entfernte, nie vergebene Id sind byte-gleich 404; ungültig geschriebene Ids sind 400 spalte.ungueltig vor jeder Abfrage.
        Assert.That((await einrichten.Vergabe.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/boards", """{"titel":"Bau"}""", "application/json", Cookie: Mi))).Status, Is.EqualTo(201));
        var fremde = (await Api.LiesAsync("bau", Mi))[0].Id.ToString();
        var entfernte = JsonDocument.Parse((await Api.LegeAnAsync(Slug, Mi, """{"name":"Alt"}""")).Inhalt).RootElement.GetProperty("id").GetInt32().ToString();
        Assert.That((await Api.EntferneAsync(Slug, entfernte, Mi)).Status, Is.EqualTo(204));
        var spaltenvorher = await Zeilenbestand.DerSpaltenAsync(einrichten.Vergabe.Verbindung);
        var bezug = await Api.StelleEinAsync(Slug, int.MaxValue.ToString(), Mi, rumpf);
        SpaltenApi.PruefeFehler(bezug, 404, "spalte.nicht-gefunden");
        foreach (var id in new[] { fremde, entfernte })
        {
            foreach (var wer in new[] { Mi, einrichten.Vergabe.Cookie("sa") })
            {
                var antwort = await Api.StelleEinAsync(Slug, id, wer, rumpf);
                Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((bezug.Status, bezug.Inhalt)), $"Id {id}: byte-gleich zu einer nie vergebenen Id");
            }
        }

        foreach (var id in new[] { "abc", "0", "-1", "+1", "01", "1.0", "1e3", "%EF%BC%92", "2147483648", "%20" })
        {
            SpaltenApi.PruefeFehler(await Api.StelleEinAsync(Slug, id, Mi, rumpf), 400, "spalte.ungueltig");
        }

        Assert.That(await Zeilenbestand.DerSpaltenAsync(einrichten.Vergabe.Verbindung), Is.EqualTo(spaltenvorher), "weder die fremde noch die entfernte Spalte änderte sich");
        var superadmin = await Api.StelleEinAsync(Slug, inArbeit, einrichten.Vergabe.Cookie("sa"), rumpf);
        Assert.That(superadmin.Status, Is.EqualTo(200), "der Superadmin ohne eigenes Recht richtet ein: " + superadmin.Inhalt);
    }

    // Matrix I0075 C: Körper bis 4096 Byte, danach 413 (auch gestückelt), 415, Form; vor dem Recht nichts gelesen.
    public async Task DannGeltenKoerpergrenzeInhaltstypUndFormAsync()
    {
        var inArbeit = (await einrichten.IdAsync("In Arbeit")).ToString();
        var vorher = await Zeilenbestand.AllerTabellenAsync(einrichten.Vergabe.Verbindung);
        const string rumpf = """{"farbe":"teal"}""";
        foreach (var gestueckelt in new[] { false, true })
        {
            SpaltenApi.PruefeFehler(await Api.StelleEinAsync(Slug, inArbeit, Mi, rumpf.PadRight(4097), gestueckelt: gestueckelt), 413, "anfrage.zu-gross");
        }

        foreach (var typ in new[] { "text/plain", "application/x-www-form-urlencoded", "multipart/form-data" })
        {
            SpaltenApi.PruefeFehler(await Api.StelleEinAsync(Slug, inArbeit, Mi, rumpf, typ), 415, "anfrage.kein-json");
        }

        foreach (var kaputt in new[] { "[", "{\"farbe\":", "\"x\"" })
        {
            SpaltenApi.PruefeFehler(await Api.StelleEinAsync(Slug, inArbeit, Mi, kaputt), 400, "anfrage.ungueltig");
        }

        Assert.That(await Zeilenbestand.AllerTabellenAsync(einrichten.Vergabe.Verbindung), Is.EqualTo(vorher), "nichts geschrieben");
        foreach (var gestueckelt in new[] { false, true })
        {
            var genau = await Api.StelleEinAsync(Slug, inArbeit, Mi, rumpf.PadRight(4096), gestueckelt: gestueckelt);
            Assert.That(genau.Status, Is.EqualTo(200), "4096 Byte passen: " + genau.Inhalt);
        }
    }

    // F0122: der Key als eigene Person bedient den Weg; der Agent (Kopf X-KanbanE-Wer) nie.
    public async Task DannBedientDerKeyDenWegAlsEigenePersonUndDerAgentNieAsync()
    {
        var inArbeit = (await einrichten.IdAsync("In Arbeit")).ToString();
        var keyMi = await einrichten.Vergabe.KeyVonAsync("mi");
        var vorher = await Zeilenbestand.AllerTabellenAsync(einrichten.Vergabe.Verbindung);

        var antwort = await Api.StelleEinAsync(Slug, inArbeit, null, """{"wipGrenze":4}""", autorisierung: keyMi);

        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        Assert.That(await Api.LiesEinstellungenAsync(Slug, Mi, int.Parse(inArbeit)), Is.EqualTo("4|-|-|-|0"));
        Assert.That(await Zeilenbestand.AllerTabellenAsync(einrichten.Vergabe.Verbindung), Is.Not.EqualTo(vorher), "Positivkontrolle: der Key schrieb");
        var miId = await Datenbankleser.BenutzerIdAsync(einrichten.Vergabe.Verbindung, "mira");
        var urheber = await Datenbankleser.TextAsync(einrichten.Vergabe.Verbindung,
            "SELECT STRING_AGG(CAST(BenutzerId AS VARCHAR(20)), ',') FROM dbo.BoardEreignis WHERE Art = 'spalte.eingestellt'");
        Assert.That(urheber, Is.EqualTo(miId.ToString(System.Globalization.CultureInfo.InvariantCulture)), "genau ein Ereignis „Spalte eingestellt“, und es nennt mi (ADR-0101: der Key handelt als eigene Person)");
    }

    // R00149 Nicht-funktional: die Lesung des Boards bei 50 Spalten mit 200-Codepunkte-Notizen wird beobachtet und berichtet, nicht im Gate geprüft (nur die Messung selbst wird geprüft:
    // jede Spalte trägt ihre volle Notiz in der Antwort). Die Zahlen stehen in der Testausgabe.
    public async Task DannMisstDieLesungBeiFuenfzigSpaltenMitVollenNotizenAsync()
    {
        var leer = await LiesRohAsync();
        var vorhanden = (await Api.LiesAsync(Slug, Mi)).Count;
        for (var nr = vorhanden; nr < 50; nr++)
        {
            Assert.That((await Api.LegeAnAsync(Slug, Mi, $$"""{"name":"Spalte {{nr}}"}""")).Status, Is.EqualTo(201));
        }

        var spalten = await Api.LiesAsync(Slug, Mi);
        Assert.That(spalten, Has.Count.EqualTo(50));
        var ohneNotizen = await LiesRohAsync();
        var messungen = new List<string>();
        foreach (var (name, notiz) in new[] { ("ASCII", new string('a', 200)), ("Emoji", string.Concat(Enumerable.Repeat("😀", 200))) })
        {
            foreach (var spalte in spalten)
            {
                var antwort = await Api.StelleEinAsync(Slug, spalte.Id.ToString(), Mi, JsonSerializer.Serialize(new { notiz }));
                Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
            }

            var gelesen = await LiesRohAsync();
            using var dokument = JsonDocument.Parse(gelesen.Koerperbytes);
            var notizen = dokument.RootElement.GetProperty("spalten").EnumerateArray()
                .Select(eintrag => eintrag.GetProperty("einstellungen").GetProperty("notiz").GetString()!).ToList();
            Assert.That(notizen, Has.Count.EqualTo(50));
            Assert.That(notizen.Select(text => text.EnumerateRunes().Count()), Has.All.EqualTo(200), $"{name}: jede Spalte trägt ihre 200 Zeichen");
            Assert.That(gelesen.Koerperbytes.Length, Is.GreaterThan(ohneNotizen.Koerperbytes.Length), $"{name}: die Notizen stehen in der Antwort");
            messungen.Add($"{name}: {gelesen.Koerperbytes.Length} Byte");
        }

        TestContext.Out.WriteLine($"MESSUNG Lesung des Boards bei 50 Spalten: ohne Notizen {ohneNotizen.Koerperbytes.Length} Byte (vorher mit 4 Spalten: {leer.Koerperbytes.Length} Byte); mit 200-Zeichen-Notizen {string.Join(", ", messungen)}");
    }

    // R00149 Nicht-funktional: Kurzform ≤ 24 576 Byte, Vollform ≤ 49 152 Byte — die Grenzen stehen in Endpunktgrenzen und werden nie angehoben; die Werte stehen in der Testausgabe.
    public async Task DannHaeltDieEndpunktbeschreibungIhreGrenzenAsync()
    {
        var kurz = await einrichten.Vergabe.SendeAsync(new Apianfrage(HttpMethod.Get, Endpunktgrenzen.Pfad, Cookie: Mi, KoerperbytesLesen: true));
        var voll = await einrichten.Vergabe.SendeAsync(new Apianfrage(HttpMethod.Get, Endpunktgrenzen.Pfad + Endpunktgrenzen.Voll, Cookie: Mi, KoerperbytesLesen: true));

        TestContext.Out.WriteLine($"MESSUNG Endpunktbeschreibung: Kurzform {kurz.Koerperbytes.Length} Byte (Grenze {Endpunktgrenzen.Kurzform}), Vollform {voll.Koerperbytes.Length} Byte (Grenze {Endpunktgrenzen.Vollform})");
        Assert.That((kurz.Status, voll.Status), Is.EqualTo((200, 200)));
        Assert.That(voll.Inhalt, Does.Contain("/einstellungen").And.Contain("wipGrenze"), "Positivkontrolle: der Weg steht in der Beschreibung");
        Assert.That(kurz.Koerperbytes.Length, Is.LessThanOrEqualTo(Endpunktgrenzen.Kurzform));
        Assert.That(voll.Koerperbytes.Length, Is.LessThanOrEqualTo(Endpunktgrenzen.Vollform));
        Assert.That((Endpunktgrenzen.Kurzform, Endpunktgrenzen.Vollform), Is.EqualTo((24_576, 49_152)), "die Grenzen sind nie angehoben");
    }

    private Task<Apiantwort> LiesRohAsync() =>
        einrichten.Vergabe.SendeAsync(new Apianfrage(HttpMethod.Get, $"/api/boards/{Slug}", Cookie: Mi, KoerperbytesLesen: true));

    // E: der Weckruf trägt nur die Id der Spalte, nie eine Einstellung; das Protokoll nennt die Felder, nie Werte.
    public async Task DannTraegtDerWeckrufNurDieIdUndDasProtokollKeineWerteAsync()
    {
        const string marke = "Geheimprojekt-5K";
        var inArbeit = await einrichten.IdAsync("In Arbeit");
        var rahmen = new List<Stromrahmen>();
        await einrichten.Vergabe.LiesStromAsync("mi", async lies =>
        {
            var antwort = await Api.StelleEinAsync(Slug, inArbeit.ToString(), Mi, $$"""{"notiz":"{{marke}}","farbe":"violet","wipGrenze":7}""");
            Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
            while (!rahmen.Any(eintrag => eintrag.Art == "spalte.eingestellt"))
            {
                rahmen.Add(await lies() ?? throw new InvalidOperationException("Der Strom endete, bevor der Weckruf kam."));
            }
        });

        var weckruf = rahmen.Single(eintrag => eintrag.Art == "spalte.eingestellt");
        using var daten = JsonDocument.Parse(weckruf.Daten);
        Assert.That(daten.RootElement.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(new[] { "id", "art", "board", "zeit", "spalte" }));
        Assert.That(daten.RootElement.GetProperty("spalte").GetInt32(), Is.EqualTo(inArbeit), "Positivkontrolle: die Id der Spalte steht im Rahmen");
        Assert.That(weckruf.Daten, Does.Not.Contain(marke).And.Not.Contain("violet"));
        var protokoll = einrichten.Vergabe.Instanz.Konsolenprotokoll().Select(zeile => zeile.Roh).ToList();
        Assert.That(protokoll, Has.None.Contain(marke), "die Notiz steht nie im Protokoll");
        var zeile = protokoll.SingleOrDefault(eintrag => eintrag.Contains("spalte.eingestellt", StringComparison.Ordinal));
        Assert.That(zeile, Is.Not.Null.And.Contain("wipGrenze,notiz,farbe"), "Positivkontrolle: das Protokoll nennt die Felder");
    }
}
