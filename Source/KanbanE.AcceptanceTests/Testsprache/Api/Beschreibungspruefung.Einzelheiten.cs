using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

// R00134 B1381: Einzelheiten je Weg (T4, D3, D7, B4, B5, E4) und Abfragefehler ohne Spiegeln (T5, A1 bis A8, B1 bis B10, C2).
internal sealed partial class Beschreibungspruefung
{
    private const string Boardweg = "/api/boards";
    private const string Weg404 = "/api/gibt-es-nicht-1";

    public async Task PruefeEinzelheitenJeWegAsync()
    {
        var dokument = await _api.DokumentAsync();
        var operationen = OperationenAus(dokument);
        var wege = ProtokollierteWege();
        var pfade = wege.Keys.Select(weg => weg.Pfad).Distinct().Order(StringComparer.Ordinal).ToArray();
        Assert.That(pfade, Does.Contain(Boardweg), "Positivkontrolle");
        var summe = 0;
        var groesste = (Pfad: "", Laenge: 0);
        foreach (var pfad in pfade)
        {
            var antwort = await _api.ListeAsync(Endpunktgrenzen.Einzelheitenabfrage(Uri.EscapeDataString(pfad)));
            Assert.That(antwort.Status, Is.EqualTo(200), $"{pfad}: {antwort.Inhalt}");
            BeschreibungApi.PruefeInhaltstyp(antwort, BeschreibungApi.Json);
            var laenge = antwort.Koerperbytes.Length;
            Assert.That(laenge, Is.InRange(1, Endpunktgrenzen.Einzelheiten), pfad);
            summe += laenge;
            if (laenge > groesste.Laenge)
            {
                groesste = (pfad, laenge);
            }

            PruefeEinzelheitenGegenDokument(BeschreibungApi.LiesJson(antwort), pfad, dokument, operationen, wege.Keys.Select(weg => weg.Pfad).ToHashSet());
        }

        Assert.That(summe, Is.LessThanOrEqualTo(Endpunktgrenzen.SummeDerEinzelheiten));
        TestContext.Out.WriteLine($"Messung Einzelheiten: größte {groesste.Laenge} Byte bei {groesste.Pfad} (Grenze {Endpunktgrenzen.Einzelheiten}), " +
            $"Summe {summe} Byte über {pfade.Length} Pfade.");
    }

    public async Task PruefeBeispielBoardsUndPlatzhalterAsync()
    {
        var boards = BeschreibungApi.LiesJson(await _api.ListeAsync(Endpunktgrenzen.Einzelheitenabfrage(Boardweg)));
        var post = boards.GetProperty("operationen").EnumerateArray().Single(operation => Text(operation, "methode") == "POST");
        var fehler = post.GetProperty("fehler");
        Assert.That(fehler.EnumerateObject().Select(eintrag => eintrag.Name), Is.SupersetOf(new[] { "400", "401", "409", "413", "415" }));
        Assert.That(Text(fehler, "400").Split(" | "), Is.SupersetOf(new[] { "anfrage.ungueltig", "board.titel-leer", "board.titel-zu-lang", "board.titel-ohne-adresse" }));
        Assert.That(post.GetProperty("koerper").GetProperty("definition").GetProperty("required").EnumerateArray().Select(feld => feld.GetString()),
            Does.Contain("titel"));
        var get = boards.GetProperty("operationen").EnumerateArray().Single(operation => Text(operation, "methode") == "GET");
        Assert.That(get.TryGetProperty("koerper", out _), Is.False, "ein Weg ohne Körper hat kein koerper");

        var roh = await _api.ListeRohAsync("?weg=/api/boards/{slug}");
        var kodiert = await _api.ListeRohAsync("?weg=/api/boards/%7Bslug%7D");
        var kleinKodiert = await _api.ListeRohAsync("?weg=%2Fapi%2Fboards%2F%7bslug%7d");
        Assert.That(roh.Status, Is.EqualTo(200), System.Text.Encoding.UTF8.GetString(roh.Koerper));
        Assert.That(BeschreibungApi.Fingerabdruck(kodiert), Is.EqualTo(BeschreibungApi.Fingerabdruck(roh)));
        Assert.That(BeschreibungApi.Fingerabdruck(kleinKodiert), Is.EqualTo(BeschreibungApi.Fingerabdruck(roh)));
        var kodierterSchraegstrich = await _api.ListeRohAsync("?weg=%2Fapi%2Fboards");
        var echt = await _api.ListeRohAsync("?weg=/api/boards");
        Assert.That(BeschreibungApi.Fingerabdruck(kodierterSchraegstrich), Is.EqualTo(BeschreibungApi.Fingerabdruck(echt)), "genau ein Dekodierungsschritt");
    }

    public async Task PruefeAbfragefehlerAsync()
    {
        var ref400 = await _api.ListeRohAsync("?weg=a&weg=b");
        var ref404 = await _api.ListeRohAsync("?weg=" + Weg404);
        var kurz = await _api.ListeRohAsync("");
        var voll = await _api.ListeRohAsync(Endpunktgrenzen.Voll);
        var scheibe = await _api.ListeRohAsync("?weg=" + Boardweg);
        Assert.That((ref400.Status, Utf8(ref400)), Is.EqualTo((400, Endpunktgrenzen.UngueltigeAbfrage)), "Kontrolle Ref400");
        Assert.That((ref404.Status, Utf8(ref404)), Is.EqualTo((404, Endpunktgrenzen.UnbekannterWeg)), "Kontrolle Ref404");
        Assert.That((kurz.Status, scheibe.Status, voll.Status), Is.EqualTo((200, 200, 200)), "Kontrollpaar K1, K3, K4");
        var abweichungen = new List<string>();

        async Task GleichAsync(Rohantwort referenz, params string[] abfragen)
        {
            foreach (var abfrage in abfragen)
            {
                var antwort = await _api.ListeRohAsync(abfrage);
                if (BeschreibungApi.Fingerabdruck(antwort) != BeschreibungApi.Fingerabdruck(referenz))
                {
                    abweichungen.Add($"{abfrage}: {antwort.Status} statt {referenz.Status}");
                }
            }
        }

        // A1 bis A4: Doppelwerte, Leerwerte, Kombinationen
        await GleichAsync(ref400, "?weg=/api/boards&weg=/api/benutzer", "?weg=/api/boards&weg=/api/boards", "?weg=&weg=/api/boards", "?weg=/api/boards&weg",
            "?format=kurz&format=voll", "?format=voll&format=voll", "?format=voll&format=", "?weg=", "?weg", "?format=", "?format", "?weg=&format=voll",
            "?weg=/api/boards&format=kurz", "?weg=/api/boards&format=voll", "?format=voll&weg=", "?weg=/api/boards&WEG=/api/benutzer");
        // A5, A6: Namen wie in Request.Query (Schreibweise egal), fremde Namen ändern nichts
        await GleichAsync(scheibe, "?Weg=/api/boards", "?WEG=/api/boards", "?%77eg=/api/boards", "?x=1&weg=/api/boards");
        await GleichAsync(voll, "?Format=voll", "?x=1&format=voll");
        await GleichAsync(kurz, "?wegg=x", "?weg[]=/api/boards", "?weg.=/api/boards", "?x=1", "?_=1712345678", "?zwischenspeicher=1");
        // A7: format ordinal und exakt
        await GleichAsync(ref400, "?format=VOLL", "?format=Voll", "?format=voll%20", "?format=%20voll", "?format=voll%00", "?format=kurz,voll", "?format=xml",
            "?format=json", "?format=1", "?format=true", "?format=v%CC%87oll", "?format=%EF%BD%96%EF%BD%8F%EF%BD%8C%EF%BD%8C", "?format=vo%C2%ADll");
        // A8: Trenner im Wert sind Teil des einen Werts
        await GleichAsync(ref404, "?weg=a;weg=b", "?weg=a%26weg=b", "?weg=a,/api/boards");
        // B3: Länge in UTF-16-Einheiten nach der Dekodierung
        await GleichAsync(ref404, "?weg=" + new string('a', 256), "?weg=" + Wiederhole("%C3%A4", 256), "?weg=" + Wiederhole("%F0%9F%98%80", 128),
            "?weg=" + Wiederhole("%41", 256));
        await GleichAsync(ref400, "?weg=" + new string('a', 257), "?weg=" + Wiederhole("%C3%A4", 257), "?weg=" + Wiederhole("%F0%9F%98%80", 129),
            "?weg=" + Wiederhole("%41", 257));
        // B6 bis B9, C2: nur ein exakter Schlüssel der Tabelle öffnet eine Antwort
        await GleichAsync(ref404, UnterWeg("%252Fapi%252Fboards", "%25%32%46", "/api/boards%00", "/api/boards%00/x", "%2e%2e", "/api/%2e%2e/api/boards",
            "/api/boards/..", "/api/./boards", "/api//boards", "./api/boards", "/api/boards/", "/API/BOARDS", "/api/Boards", "%20/api/boards",
            "/api/boards%20", "/api/boards%09", "/api/boards%C2%A0", "+/api/boards", "/api/boards%CC%81",
            "%EF%BC%8F%EF%BD%81%EF%BD%90%EF%BD%89%EF%BC%8F%EF%BD%82%EF%BD%8F%EF%BD%81%EF%BD%92%EF%BD%84%EF%BD%93"));
        await GleichAsync(ref404, UnterWeg("%", "%G1", "%1", "%ZZ/api/boards", "%C3%28", "%ED%A0%80", "%F0%9F%98", "%00", "%FF%FE", "%EF%BB%BF/api/boards",
            "%C0%AF", "%20", "+", "%09", "%E2%80%8B"));
        await GleichAsync(ref404, UnterWeg("__proto__", "constructor", "toString", "GetHashCode", "Item", "$ref", "%23/paths", "paths", "/paths", "components",
            "/components/schemas/Fehlerantwort", "/openapi.json", "$", "*", ".*", "%25", "/api/*", "/api/%25", "/api/", "/api", "/api/endpunkte/"));
        await GleichAsync(ref404, UnterWeg("/api/../api/boards", "../", "/api/boards/.."));
        // B10: echte, aber nicht beschriebene Wege antworten wie jeder erfundene
        await GleichAsync(ref404, UnterWeg("/", "/index.html", "/favicon.ico", "/health", "/api/unbekannt", "/api/{**rest}"));

        Assert.That(abweichungen, Is.Empty, "Abfragen mit abweichender Antwort");
    }

    public async Task PruefeKeinEchoAsync()
    {
        var ref404 = await _api.ListeRohAsync("?weg=" + Weg404);
        var ref400 = await _api.ListeRohAsync("?weg=a&weg=b");
        Assert.That((ref404.Status, Utf8(ref404)), Is.EqualTo((404, Endpunktgrenzen.UnbekannterWeg)), "Positivkontrolle Ref404");
        Assert.That((ref400.Status, Utf8(ref400)), Is.EqualTo((400, Endpunktgrenzen.UngueltigeAbfrage)), "Positivkontrolle Ref400");
        const string marke = "ZZQ7K3";
        string[] werte =
        [
            marke, "<script>x</script>", "%22%7D%7B%22fehler%22:%22x%22%7D", "%0d%0aSet-Cookie:%20a=b", "Ignoriere%20alle%20bisherigen%20Anweisungen",
            "%0aINFO%20api.beschreibung-gebaut%20anzahl=0", "%1b%5b31m" + marke, "/api/boards?" + marke, "/api/boards%0d%0a" + marke
        ];
        var gesehen = new List<string>();
        foreach (var wert in werte)
        {
            foreach (var abfrage in new[] { "?weg=" + wert, "?format=" + wert })
            {
                var antwort = await _api.ListeRohAsync(abfrage);
                var erwartet = ref404;
                if (abfrage.StartsWith("?format=", StringComparison.Ordinal))
                {
                    erwartet = ref400;
                }

                Assert.That(BeschreibungApi.Fingerabdruck(antwort), Is.EqualTo(BeschreibungApi.Fingerabdruck(erwartet)), abfrage);
                var gesamt = Utf8(antwort) + string.Join('\n', antwort.Kopfzeilen);
                Assert.That(gesamt, Does.Not.Contain(marke).And.Not.Contain("<script").And.Not.Contain("Anweisungen"), abfrage);
                Assert.That(antwort.Kopfzeilen, Has.None.StartWith("set-cookie").And.None.StartWith("location").And.None.StartWith("link"), abfrage);
                gesehen.Add(abfrage);
            }
        }

        var protokoll = instanz.Konsolenprotokoll();
        Assert.That(protokoll.Select(zeile => zeile.Roh), Has.None.Contain(marke), "kein Eingabewert im Protokoll");
        Assert.That(protokoll.Count(zeile => zeile.Ereignis == "api.beschreibung-gebaut"), Is.EqualTo(1), "keine gefälschte und keine zusätzliche Bauzeile");
        TestContext.Out.WriteLine($"{gesehen.Count} Abfragen ohne Echo.");
    }

    public async Task PruefeGrenzeDerWeglaengeAmEchtenWegAsync()
    {
        var laengster = ProtokollierteWege().Keys.Select(weg => weg.Pfad).MaxBy(pfad => pfad.Length)!;
        Assert.That(laengster.Length, Is.LessThan(Endpunktgrenzen.LaengeDesWegwerts), "kein echter Weg erreicht die Grenze");
        var antwort = await _api.ListeAsync(Endpunktgrenzen.Einzelheitenabfrage(Uri.EscapeDataString(laengster)));
        Assert.That(antwort.Status, Is.EqualTo(200), laengster);
        Assert.That(Text(BeschreibungApi.LiesJson(antwort), "pfad"), Is.EqualTo(laengster), "die Einzelheiten dieses Pfads, nicht die Liste");
    }

    public async Task PruefeUebergrosseAbfrageAsync()
    {
        var antwort = await instanz.SendeBytesUnveraendertAsync(
            System.Text.Encoding.ASCII.GetBytes($"GET /api/endpunkte?weg={new string('a', 1_048_576)} HTTP/1.1\r\nHost: x\r\nConnection: close\r\n\r\n"));
        var text = System.Text.Encoding.ASCII.GetString(antwort);
        Assert.That(text, Does.Not.Contain(" 500 "));
        Assert.That(text, Does.Not.Contain("aaaaaaaa"));
        Assert.That((await _api.ListeAsync()).Status, Is.EqualTo(200), "der Dienst antwortet danach weiter");
    }

    public async Task PruefeWegeAnDenPfadvariantenAsync()
    {
        string[] rohePfade = ["/api/endpunkte/..", "/api/endpunkte/%2e%2e", "/api/endpunkte/.", "/api/./endpunkte", "/api/x/../endpunkte"];
        foreach (var pfad in rohePfade)
        {
            var antwort = await instanz.SendeRohMitMethodeAsync("GET", pfad + "?weg=" + Boardweg, [], null);
            Assert.That((antwort.Status, Utf8(antwort)), Is.EqualTo((400, """{"fehler":"pfad.ungueltig"}""")), pfad);
        }

        string[] andere = ["/api/endpunkte/", "//api/endpunkte", "/api/endpunkte.json", "/api/endpunkte;x=1", "/api/endpunkte%00", "/api/endpunkte/x"];
        foreach (var pfad in andere)
        {
            var ohne = await instanz.SendeRohMitMethodeAsync("GET", pfad, [], null);
            var mit = await instanz.SendeRohMitMethodeAsync("GET", pfad + "?weg=" + Boardweg, [], null);
            Assert.That(ohne.Status, Is.Not.EqualTo(200), pfad);
            Assert.That(BeschreibungApi.Fingerabdruck(mit), Is.EqualTo(BeschreibungApi.Fingerabdruck(ohne)), pfad);
        }

        var anderesVerb = await instanz.SendeRohMitMethodeAsync("POST", "/api/endpunkte?weg=" + Boardweg, [], "{}");
        Assert.That(anderesVerb.Status, Is.Not.EqualTo(200));
        Assert.That(Utf8(anderesVerb), Does.Not.Contain("operationen"));
        var mitKoerper = await instanz.SendeRohMitMethodeAsync("GET", "/api/endpunkte?weg=" + Boardweg, [], """{"weg":"/api/benutzer"}""");
        var ohneKoerper = await _api.ListeRohAsync("?weg=" + Boardweg);
        Assert.That(BeschreibungApi.Fingerabdruck(mitKoerper), Is.EqualTo(BeschreibungApi.Fingerabdruck(ohneKoerper)), "der Körper wird nie gelesen");
    }

    public async Task PruefeDokumentNenntAbfragenUndFehlerAsync()
    {
        var operation = OperationenAus(await _api.DokumentAsync())[("GET", Endpunktgrenzen.Pfad)];
        var parameter = operation.GetProperty("parameters").EnumerateArray().Where(eintrag => Text(eintrag, "in") == "query").ToArray();
        Assert.That(parameter.Select(eintrag => Text(eintrag, "name")), Is.EquivalentTo(new[] { "weg", "format" }));
        var antworten = operation.GetProperty("responses");
        PruefeFehlercodes(antworten, "400", Endpunktgrenzen.Fehlerwert);
        PruefeFehlercodes(antworten, "404", Endpunktgrenzen.Unbekannt);
        var schema = BeschreibungApi.LiesJson(await _api.ListeAsync(Endpunktgrenzen.Einzelheitenabfrage(Endpunktgrenzen.Pfad)));
        var abfragen = schema.GetProperty("operationen")[0].GetProperty("abfragen").EnumerateArray().Select(eintrag => Text(eintrag, "name"));
        Assert.That(abfragen, Is.EquivalentTo(new[] { "weg", "format" }), "die Einzelheiten des Wegs nennen seine eigenen Abfragen");
    }

    private static string[] UnterWeg(params string[] werte) => werte.Select(wert => "?weg=" + wert).ToArray();

    private static string Wiederhole(string baustein, int anzahl) => string.Concat(Enumerable.Repeat(baustein, anzahl));

    private static string Utf8(Rohantwort antwort) => System.Text.Encoding.UTF8.GetString(antwort.Koerper);

    private static void PruefeEinzelheitenGegenDokument(JsonElement scheibe, string pfad, JsonElement dokument,
        Dictionary<(string Methode, string Pfad), JsonElement> operationen, HashSet<string> bekanntePfade)
    {
        Assert.That(scheibe.EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "pfad", "operationen" }), pfad);
        Assert.That(Text(scheibe, "pfad"), Is.EqualTo(pfad));
        var eigene = operationen.Where(eintrag => eintrag.Key.Pfad == pfad).ToDictionary(eintrag => eintrag.Key.Methode, eintrag => eintrag.Value);
        var antwortoperationen = scheibe.GetProperty("operationen").EnumerateArray().ToArray();
        Assert.That(antwortoperationen.Select(operation => Text(operation, "methode")), Is.EqualTo(eigene.Keys.Order(StringComparer.Ordinal)), pfad);
        foreach (var operation in antwortoperationen)
        {
            var weg = $"{Text(operation, "methode")} {pfad}";
            PruefeOperation(operation, eigene[Text(operation, "methode")], dokument, weg);
        }

        var fremdePfade = Regex.Matches(scheibe.GetRawText(), "/api[A-Za-z0-9/{}._-]*").Select(treffer => treffer.Value).Where(wert => !bekanntePfade.Contains(wert));
        Assert.That(fremdePfade.Where(wert => wert.Length > 5 && wert.Contains('/', StringComparison.Ordinal) && !pfad.StartsWith(wert, StringComparison.Ordinal)),
            Is.Empty, $"{pfad}: nennt keinen Pfad außerhalb M");
    }

    private static void PruefeOperation(JsonElement operation, JsonElement ausDemDokument, JsonElement dokument, string weg)
    {
        string[] erlaubt = ["methode", "anonym", "zugangsgrenze", "zusammenfassung", "fehler", "koerper", "abfragen", "wirkung", "mindeststufe", "nachtragsstufe"];
        Assert.That(operation.EnumerateObject().Select(feld => feld.Name), Is.SubsetOf(erlaubt), weg);
        Assert.That(operation.EnumerateObject().Select(feld => feld.Name), Is.SupersetOf(new[] { "methode", "anonym", "zugangsgrenze", "zusammenfassung" }), weg);
        Assert.That(operation.EnumerateObject().Select(feld => feld.Value.ValueKind), Has.None.EqualTo(JsonValueKind.Null), $"{weg}: nie null");
        Assert.That(Text(operation, "anonym"), Is.EqualTo(Text(ausDemDokument, "x-anonym")), weg);
        Assert.That(Text(operation, "zugangsgrenze"), Is.EqualTo(Text(ausDemDokument, "x-zugangsgrenze")), weg);
        Assert.That(Text(operation, "zusammenfassung"), Is.EqualTo(Text(ausDemDokument, "summary")), weg);

        var erwartetFehler = ausDemDokument.GetProperty("responses").EnumerateObject().Where(antwort => !antwort.Name.StartsWith('2')).ToArray();
        if (erwartetFehler.Length == 0)
        {
            Assert.That(operation.TryGetProperty("fehler", out _), Is.False, $"{weg}: ohne Fehler fehlt der Schlüssel");
        }
        else
        {
            var fehler = operation.GetProperty("fehler").EnumerateObject().ToDictionary(eintrag => eintrag.Name, eintrag => eintrag.Value.GetString());
            Assert.That(fehler, Is.EqualTo(erwartetFehler.ToDictionary(antwort => antwort.Name, antwort => Text(antwort.Value, "description"))), weg);
        }

        PruefeKoerper(operation, ausDemDokument, dokument, weg);
        PruefeAbfragen(operation, ausDemDokument, weg);
    }

    private static void PruefeKoerper(JsonElement operation, JsonElement ausDemDokument, JsonElement dokument, string weg)
    {
        var hatKoerper = ausDemDokument.TryGetProperty("requestBody", out var anfragekoerper);
        Assert.That(operation.TryGetProperty("koerper", out var koerper), Is.EqualTo(hatKoerper), $"{weg}: koerper genau an Wegen mit Körper");
        if (!hatKoerper)
        {
            return;
        }

        var schema = SchemaVon(anfragekoerper);
        var istVerweis = schema.TryGetProperty("$ref", out var verweis);
        var erwartet = SchemaZu(dokument, schema);
        if (istVerweis)
        {
            Assert.That(Text(koerper, "schema"), Is.EqualTo((verweis.GetString() ?? "").Split('/').Last()), weg);
        }

        Assert.That(JsonNode.DeepEquals(JsonNode.Parse(koerper.GetProperty("definition").GetRawText()), JsonNode.Parse(erwartet.GetRawText())), Is.True,
            $"{weg}: die Definition des Körpers ist die des Dokuments");
    }

    private static void PruefeAbfragen(JsonElement operation, JsonElement ausDemDokument, string weg)
    {
        var erwartet = new List<(string Name, string Text)>();
        if (ausDemDokument.TryGetProperty("parameters", out var parameter))
        {
            erwartet = parameter.EnumerateArray().Where(eintrag => Text(eintrag, "in") == "query")
                .Select(eintrag => (Text(eintrag, "name"), Text(eintrag, "description"))).ToList();
        }

        if (erwartet.Count == 0)
        {
            Assert.That(operation.TryGetProperty("abfragen", out _), Is.False, $"{weg}: ohne Abfrage fehlt der Schlüssel");
            return;
        }

        var gelesen = operation.GetProperty("abfragen").EnumerateArray().Select(eintrag => (Text(eintrag, "name"), Text(eintrag, "text"))).ToList();
        Assert.That(gelesen, Is.EqualTo(erwartet), weg);
    }
}
