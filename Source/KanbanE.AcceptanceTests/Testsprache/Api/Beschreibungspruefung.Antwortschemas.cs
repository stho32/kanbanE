using System.Collections.Immutable;
using System.Text.Json;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

internal sealed partial class Beschreibungspruefung
{
    public async Task PruefeAntwortschemasAsync()
    {
        var dokument = await _api.DokumentAsync();
        var echt = await SammleEchteAntwortenAsync();
        var abweichungen = new List<string>();
        foreach (var (weg, antwort) in echt)
        {
            var operation = OperationenAus(dokument)[weg];
            var antworten = operation.GetProperty("responses");
            var erfolg = antworten.EnumerateObject().Single(eintrag => eintrag.Name == antwort.Status.ToString());
            var schema = SchemaVon(erfolg.Value);
            using var json = JsonDocument.Parse(antwort.Inhalt);
            VergleicheMitSchema(dokument, schema, json.RootElement, $"{weg.Methode} {weg.Pfad} {antwort.Status}", abweichungen);
        }

        Assert.That(abweichungen, Is.Empty, "Das Schema der Antwort stimmt nicht mit der echten Antwort überein.");
        TestContext.Out.WriteLine($"{echt.Count} Antworten gegen ihr Schema gehalten.");
    }

    private async Task<Dictionary<(string Methode, string Pfad), Apiantwort>> SammleEchteAntwortenAsync()
    {
        var antworten = new Dictionary<(string Methode, string Pfad), Apiantwort>();
        var anlage = await _api.SendeJsonAsync("POST", BeschreibungApi.Boardanlageweg, """{"titel":"Vertrag"}""", _sitzung);
        antworten.Add(("POST", BeschreibungApi.Boardanlageweg), anlage);
        var board = BeschreibungApi.LiesJson(anlage);
        var slug = Text(board, "slug");
        var kopierweg = BeschreibungApi.Boardkopierweg.Replace("{slug}", slug, StringComparison.Ordinal);
        var kopie = await _api.SendeJsonAsync("POST", kopierweg, """{"titel":"Vertragskopie"}""", _sitzung);
        antworten.Add(("POST", BeschreibungApi.Boardkopierweg), kopie);
        var spalte = board.GetProperty("spalten")[0].GetProperty("id").GetInt32();
        var aufgabe = await _api.SendeJsonAsync("POST", BeschreibungApi.Aufgabenweg, $$"""{"titel":"Probe","board":"{{slug}}"}""", _sitzung);
        antworten.Add(("POST", BeschreibungApi.Aufgabenweg), aufgabe);
        var aufgabenkennung = Text(BeschreibungApi.LiesJson(aufgabe), "id");
        var aenderung = await _api.SendeJsonAsync("PATCH", $"/api/aufgaben/{aufgabenkennung}", """{"beschreibung":"# Probe","version":1}""", _sitzung);
        antworten.Add(("PATCH", "/api/aufgaben/{guid}"), aenderung);
        var fortschritt = await _api.SendeJsonAsync("PUT", $"/api/aufgaben/{aufgabenkennung}/fortschritt", """{"prozent":0}""", _sitzung);
        antworten.Add(("PUT", "/api/aufgaben/{guid}/fortschritt"), fortschritt);
        var info = await _api.SendeJsonAsync("PUT", BeschreibungApi.Infoweg.Replace("{slug}", slug, StringComparison.Ordinal),
            """{"text":"# Probe"}""", _sitzung);
        antworten.Add(("PUT", BeschreibungApi.Infoweg), info);
        var titel = await _api.SendeJsonAsync("PUT", BeschreibungApi.Boardtitelweg.Replace("{slug}", slug, StringComparison.Ordinal),
            """{"titel":"Vertrag"}""", _sitzung);
        antworten.Add(("PUT", BeschreibungApi.Boardtitelweg), titel);
        var spaltenweg = BeschreibungApi.Spaltenweg.Replace("{slug}", slug, StringComparison.Ordinal);
        var angelegteSpalte = await _api.SendeJsonAsync("POST", spaltenweg, """{"name":"Schemaspalte"}""", _sitzung);
        Assert.That(angelegteSpalte.Status, Is.EqualTo(201), angelegteSpalte.Inhalt);
        antworten.Add(("POST", BeschreibungApi.Spaltenweg), angelegteSpalte);
        var spaltenkennung = BeschreibungApi.LiesJson(angelegteSpalte).GetProperty("id").GetInt32();
        antworten.Add(("PUT", BeschreibungApi.Spaltennameweg),
            await _api.SendeJsonAsync("PUT", $"{spaltenweg}/{spaltenkennung}/name", """{"name":"Schemaspalte 2"}""", _sitzung));
        antworten.Add(("PUT", BeschreibungApi.Spaltenstelleweg),
            await _api.SendeJsonAsync("PUT", $"{spaltenweg}/{spaltenkennung}/stelle", """{"index":0}""", _sitzung));
        antworten.Add(("PATCH", BeschreibungApi.Spalteneinstellungenweg),
            await _api.SendeJsonAsync("PATCH", $"{spaltenweg}/{spaltenkennung}/einstellungen", """{"farbe":"teal","wipGrenze":3}""", _sitzung));
        var quellenweg = BeschreibungApi.Klassenquelleweg.Replace("{slug}", slug, StringComparison.Ordinal);
        var quelle = await _api.SendeJsonAsync("PUT", quellenweg, """{"quelle":"eigene"}""", _sitzung);
        Assert.That(quelle.Status, Is.EqualTo(200), quelle.Inhalt);
        antworten.Add(("PUT", BeschreibungApi.Klassenquelleweg), quelle);
        antworten.Add(("PUT", BeschreibungApi.Rechnenabweg),
            await _api.SendeJsonAsync("PUT", BeschreibungApi.Rechnenabweg.Replace("{slug}", slug, StringComparison.Ordinal), """{"datum":"2026-11-01"}""", _sitzung));
        antworten.Add(("PUT", BeschreibungApi.Erledigtheisstweg),
            await _api.SendeJsonAsync("PUT", BeschreibungApi.Erledigtheisstweg.Replace("{slug}", slug, StringComparison.Ordinal), $$"""{"spalteId":{{spaltenkennung}}}""", _sitzung));
        antworten.Add(("GET", BeschreibungApi.Berichtsbasisweg),
            await instanz.SendeAsync(new Apianfrage(HttpMethod.Get, BeschreibungApi.Berichtsbasisweg.Replace("{slug}", slug, StringComparison.Ordinal), Cookie: _sitzung)));
        antworten.Add(("PATCH", BeschreibungApi.Feverweg),
            await _api.SendeJsonAsync("PATCH", BeschreibungApi.Feverweg.Replace("{slug}", slug, StringComparison.Ordinal), """{"puffer":14,"gelb":{"von":10,"bis":60}}""", _sitzung));
        antworten.Add(("GET", BeschreibungApi.Feverweg),
            await instanz.SendeAsync(new Apianfrage(HttpMethod.Get, BeschreibungApi.Feverweg.Replace("{slug}", slug, StringComparison.Ordinal), Cookie: _sitzung)));
        // Die Spalte hält „Erledigt heißt“ fest: erst zurücksetzen, dann kann die Probe sie unten wieder entfernen.
        Assert.That((await _api.SendeJsonAsync("PUT", BeschreibungApi.Erledigtheisstweg.Replace("{slug}", slug, StringComparison.Ordinal), """{"spalteId":null}""", _sitzung)).Status, Is.EqualTo(200));
        var klassenweg = BeschreibungApi.Klassenweg.Replace("{slug}", slug, StringComparison.Ordinal);
        var angelegteKlasse = await _api.SendeJsonAsync("POST", klassenweg, """{"schluessel":"schema","bezeichnung":"Schemaklasse","farbe":"red"}""", _sitzung);
        Assert.That(angelegteKlasse.Status, Is.EqualTo(201), angelegteKlasse.Inhalt);
        antworten.Add(("POST", BeschreibungApi.Klassenweg), angelegteKlasse);
        antworten.Add(("PUT", BeschreibungApi.Klasseneinzelweg),
            await _api.SendeJsonAsync("PUT", $"{klassenweg}/schema", """{"bezeichnung":"Schemaklasse 2","farbe":"blue"}""", _sitzung));
        Assert.That((await instanz.SendeAsync(new Apianfrage(HttpMethod.Delete, $"{klassenweg}/schema", Cookie: _sitzung))).Status, Is.EqualTo(204));
        var termineweg = BeschreibungApi.Termineweg.Replace("{slug}", slug, StringComparison.Ordinal);
        var gesetzterTermin = await _api.SendeJsonAsync("POST", termineweg, """{"name":"Schematermin","datum":"2026-12-15","farbe":"red","linie":"gestrichelt","staerke":"dick"}""", _sitzung);
        Assert.That(gesetzterTermin.Status, Is.EqualTo(201), gesetzterTermin.Inhalt);
        antworten.Add(("POST", BeschreibungApi.Termineweg), gesetzterTermin);
        var terminkennung = BeschreibungApi.LiesJson(gesetzterTermin).GetProperty("id").GetInt32();
        antworten.Add(("PUT", BeschreibungApi.Termineinzelweg), await _api.SendeJsonAsync("PUT", $"{termineweg}/{terminkennung}",
            """{"name":"Schematermin","datum":"2026-12-19","farbe":"blue","linie":"gepunktet","staerke":"duenn","version":1}""", _sitzung));
        antworten.Add(("GET", BeschreibungApi.Termineweg), await instanz.SendeAsync(new Apianfrage(HttpMethod.Get, termineweg, Cookie: _sitzung)));
        Assert.That((await instanz.SendeAsync(new Apianfrage(HttpMethod.Delete, $"{termineweg}/{terminkennung}?version=2", Cookie: _sitzung))).Status, Is.EqualTo(204));
        var bindbareAnwendung = await _api.SendeJsonAsync("POST", "/api/anwendungen", """{"kuerzel":"bindung","name":"Bindungsprobe"}""", _sitzung);
        Assert.That(bindbareAnwendung.Status, Is.EqualTo(201), bindbareAnwendung.Inhalt);
        var bindungsweg = BeschreibungApi.Anwendungsbindungsweg.Replace("{slug}", slug, StringComparison.Ordinal).Replace("{kuerzel}", "bindung", StringComparison.Ordinal);
        antworten.Add(("PUT", BeschreibungApi.Anwendungsbindungsweg), await instanz.SendeAsync(new Apianfrage(HttpMethod.Put, bindungsweg, Cookie: _sitzung)));
        Assert.That((await instanz.SendeAsync(new Apianfrage(HttpMethod.Delete, bindungsweg, Cookie: _sitzung))).Status, Is.EqualTo(204));
        Assert.That((await instanz.SendeAsync(new Apianfrage(HttpMethod.Delete, "/api/anwendungen/bindung", Cookie: _sitzung))).Status, Is.EqualTo(204));
        // DELETE antwortet 204 ohne Körper: es gibt kein Schema zu halten; die Probe räumt die Spalte weg, bevor das Board archiviert wird.
        Assert.That((await instanz.SendeAsync(new Apianfrage(HttpMethod.Delete, $"{spaltenweg}/{spaltenkennung}", Cookie: _sitzung))).Status, Is.EqualTo(204));
        var benutzer = await _api.SendeJsonAsync("POST", BeschreibungApi.Benutzerweg,
            """{"anmeldename":"schema-loeschen","kuerzel":"sl","name":"Schema","passwort":"probe-passwort-42"}""", _sitzung);
        Assert.That(benutzer.Status, Is.EqualTo(201), benutzer.Inhalt);
        antworten.Add(("DELETE", BenutzerverwaltungApi.Einzelroute),
            await instanz.SendeAsync(BenutzerverwaltungApi.Loeschen("sl", _sitzung)));
        var transkriptweg = BeschreibungApi.Transkriptweg.Replace("{slug}", slug, StringComparison.Ordinal);
        antworten.Add(("PUT", BeschreibungApi.Transkriptweg), await _api.SendeJsonAsync("PUT", transkriptweg, """{"erfassen":false}""", _sitzung));
        antworten.Add(("DELETE", BeschreibungApi.Transkriptweg), await instanz.SendeAsync(new Apianfrage(HttpMethod.Delete, transkriptweg, Cookie: _sitzung)));
        antworten.Add(("PUT", TranskriptvorgabeApi.Pfad), await _api.SendeJsonAsync("PUT", TranskriptvorgabeApi.Pfad, """{"erfassen":false}""", _sitzung));
        var agent = await _api.SendeJsonAsync("POST", BeschreibungApi.Personenweg, """{"kuerzel":"schema","name":"Schema","art":"agent"}""", _sitzung);
        Assert.That(agent.Status, Is.EqualTo(201), agent.Inhalt);
        antworten.Add(("PUT", KuerzelApi.Wechselroute), await instanz.SendeAsync(KuerzelApi.Wechsel("schema", KuerzelApi.Bestaetigt("schema2"), _sitzung)));
        var anwendung = await _api.SendeJsonAsync("POST", "/api/anwendungen", """{"kuerzel":"schema","name":"Schema"}""", _sitzung);
        Assert.That(anwendung.Status, Is.EqualTo(201), anwendung.Inhalt);
        antworten.Add(("PUT", "/api/anwendungen/{kuerzel}/kuerzel"),
            await _api.SendeJsonAsync("PUT", "/api/anwendungen/schema/kuerzel", """{"neu":"schema2","bestaetigt":true}""", _sitzung));
        var lesewege = new[]
        {
            (PersonenApi.Listenweg, PersonenApi.Listenweg),
            (PersonenApi.Suchweg, PersonenApi.Suchweg + "?q=s"),
            ("/api/boards/{slug}", $"/api/boards/{slug}"),
            ("/api/aufgaben/{guid}", $"/api/aufgaben/{aufgabenkennung}"),
            (BeschreibungApi.Seitenweg, $"/api/boards/{slug}/spalten/{spalte}/karten"),
            (BeschreibungApi.Infoweg, BeschreibungApi.Infoweg.Replace("{slug}", slug, StringComparison.Ordinal)),
            ("/api/anwendungen", "/api/anwendungen"),
            ("/api/anwendungen/{kuerzel}", "/api/anwendungen/schema2"),
            ("/api/git-remotes", "/api/git-remotes"),
            (NummernkreiseApi.Pfad, NummernkreiseApi.Pfad),
            (TranskriptvorgabeApi.Pfad, TranskriptvorgabeApi.Pfad),
            (TranskriptvorgabeApi.Boardpfad, TranskriptvorgabeApi.BoardwegVon(slug)),
            ("/api/wer", "/api/wer"),
            ("/api/instanz", "/api/instanz"),
            ("/api/endpunkte", "/api/endpunkte"),
            ("/api/benutzer", "/api/benutzer"),
            ("/api/benutzer-suche", "/api/benutzer-suche?q=s"),
            ("/api/benutzer/{kuerzel}/verlauf", "/api/benutzer/sa/verlauf"),
            (KuerzelApi.Folgenroute, KuerzelApi.Folgenweg("sa", "x1")),
            ("/api/anwendungen/{kuerzel}/kuerzel-folgen", "/api/anwendungen/schema2/kuerzel-folgen?neu=schema3")
        };
        foreach (var (route, abruf) in lesewege)
        {
            antworten.Add(("GET", route), await instanz.SendeAsync(new Apianfrage(HttpMethod.Get, abruf, Cookie: _sitzung, Accept: BeschreibungApi.Json)));
        }

        var archivierungsabruf = BeschreibungApi.Archivierungsweg.Replace("{slug}", slug, StringComparison.Ordinal);
        antworten.Add(("PUT", BeschreibungApi.Archivierungsweg),
            await instanz.SendeAsync(new Apianfrage(HttpMethod.Put, archivierungsabruf, Cookie: _sitzung)));
        antworten.Add(("GET", BeschreibungApi.Boarduebersicht),
            await instanz.SendeAsync(new Apianfrage(HttpMethod.Get, BeschreibungApi.Boarduebersicht, Cookie: _sitzung)));
        antworten.Add(("GET", BeschreibungApi.Archivliste),
            await instanz.SendeAsync(new Apianfrage(HttpMethod.Get, BeschreibungApi.Archivliste, Cookie: _sitzung)));
        antworten.Add(("GET", BeschreibungApi.Boardanlageweg),
            await instanz.SendeAsync(new Apianfrage(HttpMethod.Get, BeschreibungApi.Boardanlageweg + "?sortierung=zuletzt", Cookie: _sitzung)));
        antworten.Add(("DELETE", BeschreibungApi.Archivierungsweg),
            await instanz.SendeAsync(new Apianfrage(HttpMethod.Delete, archivierungsabruf, Cookie: _sitzung)));
        antworten.Add(("GET", BeschreibungApi.Loeschfolgenweg),
            await instanz.SendeAsync(new Apianfrage(HttpMethod.Get, $"/api/boards/{slug}/loeschfolgen", Cookie: _sitzung)));
        antworten.Add(("DELETE", BeschreibungApi.Boardloeschweg),
            await instanz.SendeAsync(new Apianfrage(HttpMethod.Delete, $"/api/boards/{slug}", Cookie: _sitzung)));
        return antworten;
    }

    internal static void VergleicheMitSchema(JsonElement dokument, JsonElement schema, JsonElement wert, string ort, List<string> abweichungen)
    {
        var alternativen = Alternativen(dokument, schema).ToArray();
        if (alternativen.Length == 1)
        {
            VergleicheMitAlternative(dokument, alternativen[0], wert, ort, abweichungen);
            return;
        }

        var jeAlternative = alternativen.Select(alternative =>
        {
            var befunde = new List<string>();
            VergleicheMitAlternative(dokument, alternative, wert, ort, befunde);
            return befunde;
        }).ToArray();
        if (jeAlternative.All(befunde => befunde.Count != 0))
        {
            abweichungen.AddRange(jeAlternative.SelectMany(befunde => befunde));
        }
    }

    private static IEnumerable<JsonElement> Alternativen(JsonElement dokument, JsonElement schema)
    {
        if (schema.TryGetProperty("$ref", out var verweis))
        {
            var name = (verweis.GetString() ?? "").Split('/').Last();
            var ziel = dokument.GetProperty("components").GetProperty("schemas").GetProperty(name);
            return Alternativen(dokument, ziel);
        }

        foreach (var schluessel in new[] { "oneOf", "anyOf" })
        {
            if (schema.TryGetProperty(schluessel, out var liste))
            {
                return liste.EnumerateArray().SelectMany(alternative => Alternativen(dokument, alternative)).ToArray();
            }
        }

        return [schema];
    }

    private static void VergleicheMitAlternative(JsonElement dokument, JsonElement schema, JsonElement wert, string ort, List<string> abweichungen)
    {
        if (wert.ValueKind == JsonValueKind.Array)
        {
            if (!schema.TryGetProperty("items", out var elementschema))
            {
                abweichungen.Add($"{ort}: Schema ohne items für eine Liste.");
                return;
            }

            var index = 0;
            foreach (var element in wert.EnumerateArray())
            {
                VergleicheMitSchema(dokument, elementschema, element, $"{ort}[{index++}]", abweichungen);
            }

            return;
        }

        if (wert.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        if (!schema.TryGetProperty("properties", out var felder))
        {
            abweichungen.Add($"{ort}: Schema ohne properties für ein Objekt.");
            return;
        }

        var echteNamen = wert.EnumerateObject().Select(feld => feld.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var feld in wert.EnumerateObject())
        {
            if (!felder.TryGetProperty(feld.Name, out var feldschema))
            {
                abweichungen.Add($"{ort}: Feld '{feld.Name}' fehlt im Schema.");
                continue;
            }

            VergleicheMitSchema(dokument, feldschema, feld.Value, $"{ort}.{feld.Name}", abweichungen);
        }

        if (schema.TryGetProperty("required", out var pflicht))
        {
            foreach (var name in pflicht.EnumerateArray().Select(eintrag => eintrag.GetString() ?? ""))
            {
                if (!echteNamen.Contains(name))
                {
                    abweichungen.Add($"{ort}: Pflichtfeld '{name}' fehlt in der echten Antwort.");
                }
            }
        }
    }

    private static readonly ImmutableArray<string> EnglischeStatustexte =
    [
        "OK", "Created", "Accepted", "No Content", "Bad Request", "Unauthorized", "Forbidden", "Not Found", "Conflict",
        "Request Entity Too Large", "Content Too Large", "Payload Too Large", "Unsupported Media Type", "Too Many Requests"
    ];

    public async Task PruefeDeutscheTexteAsync()
    {
        var dokument = await _api.DokumentAsync();
        var englisch = new List<string>();
        foreach (var ((methode, pfad), operation) in OperationenAus(dokument))
        {
            foreach (var antwort in operation.GetProperty("responses").EnumerateObject())
            {
                var erstes = Text(antwort.Value, "description").Split(" | ")[0];
                if (EnglischeStatustexte.Contains(erstes, StringComparer.Ordinal))
                {
                    englisch.Add($"{methode} {pfad} {antwort.Name}: {Text(antwort.Value, "description")}");
                }
            }
        }

        Assert.That(englisch, Is.Empty, "Antwortbeschreibungen stehen im Dokument auf Deutsch.");
        var seite = (await _api.SichtAsync(2)).Inhalt;
        Assert.That(seite, Does.Not.Contain("(path)").And.Not.Contain("(query)"), "Ortsangaben der Parameter stehen auf Deutsch.");
        Assert.That(seite, Does.Contain("(Pfad)").And.Contain("(Abfrage)"));
        var anlage = OperationenAus(dokument)[("POST", BeschreibungApi.Boardanlageweg)].GetProperty("responses");
        Assert.That(Text(anlage.GetProperty("409"), "description").Split(" | "),
            Is.EqualTo(new[] { "board.adresse-vergeben", "einrichtung.offen", "einrichtung.ablage-fehlt" }), "409 nennt nur die Fehlercodes.");
    }
}
