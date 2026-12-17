using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

internal sealed partial class Beschreibungspruefung
{
    public async Task PruefeAbweisungenAsync()
    {
        var dokument = await _api.DokumentAsync();
        var operationen = OperationenAus(dokument);
        var abweichungen = new List<string>();
        var vorhandenesBoard = await _api.SendeJsonAsync("POST", BeschreibungApi.Boardanlageweg, """{"titel":"Vertrag"}""", _sitzung);
        Assert.That(vorhandenesBoard.Status, Is.EqualTo(201), vorhandenesBoard.Inhalt);
        var stichproben = LeseAbweisungen().Concat(OhneAnmeldung(operationen)).ToArray();
        foreach (var (methode, pfad, abruf, koerper, cookie) in stichproben)
        {
            var antwort = await instanz.SendeAsync(new Apianfrage(new HttpMethod(methode), abruf, koerper, koerper is null ? null : BeschreibungApi.Json,
                Cookie: cookie, Accept: BeschreibungApi.Json));
            var code = Text(BeschreibungApi.LiesJson(antwort), "fehler");
            abweichungen.AddRange(ZusatzfeldverstoesseDer(antwort, code).Select(verstoss => $"{methode} {abruf}: {verstoss}"));
            var antworten = operationen[(methode, pfad)].GetProperty("responses");
            var beschrieben = antworten.TryGetProperty(antwort.Status.ToString(), out var angabe)
                ? Text(angabe, "description").Split(" | ")
                : [];
            if (!beschrieben.Contains(code))
            {
                abweichungen.Add($"{methode} {abruf}: echt {antwort.Status} {code}, beschrieben [{string.Join(", ", beschrieben)}]");
            }
        }

        Assert.That(abweichungen, Is.Empty, "Abweisungen stehen mit Status und Code in der Beschreibung des Wegs und tragen nur Zusatzfelder aus der festen Liste an ihrem Code.");
        TestContext.Out.WriteLine($"{stichproben.Length} echte Abweisungen gegen die Beschreibung gehalten.");
    }

    // R00118 K10: pfad.ungueltig ist ein Randcode des Hosts wie herkunft.unzulaessig; die echte Abweisung trägt ihn, kein einzelner Weg beschreibt ihn.
    public async Task PruefePfadUngueltigStehtAnKeinemWegAsync()
    {
        var dokument = await _api.DokumentAsync();
        var operationen = OperationenAus(dokument);
        var befunde = new List<string>();
        foreach (var ((methode, pfad), operation) in operationen)
        {
            foreach (var antwort in operation.GetProperty("responses").EnumerateObject())
            {
                var beschreibung = Text(antwort.Value, "description");
                var nenntRandcode = beschreibung.Contains("pfad.ungueltig", StringComparison.Ordinal);
                if (nenntRandcode)
                {
                    befunde.Add($"{methode} {pfad} {antwort.Name}: {beschreibung}");
                }
            }
        }

        var abweisung = await instanz.SendeRohMitMethodeAsync("GET", "/api/boards/%2e%2e", [], null);
        Assert.That(operationen.Count, Is.GreaterThan(20), "Positivkontrolle: die Beschreibung wurde gelesen");
        Assert.That(befunde, Is.Empty, "der Randcode steht an keinem einzelnen Weg");
        Assert.That(abweisung.Status, Is.EqualTo(400), "die echte Abweisung trägt ihn");
        Assert.That(System.Text.Encoding.UTF8.GetString(abweisung.Koerper), Is.EqualTo("{\"fehler\":\"pfad.ungueltig\"}"));
    }

    private static IEnumerable<string> ZusatzfeldverstoesseDer(Apiantwort antwort, string code)
    {
        var felder = BeschreibungApi.LiesJson(antwort).EnumerateObject().Select(feld => feld.Name).Where(name => name != "fehler");
        foreach (var feld in felder)
        {
            var verstoss = Zusatzfelder.Verstoss(code, feld);
            if (verstoss is not null)
            {
                yield return verstoss;
            }
        }
    }

    private IEnumerable<Abweisung> LeseAbweisungen()
    {
        const string boards = BeschreibungApi.Boardanlageweg;
        const string board = boards + "/{slug}";
        yield return new("GET", PersonenApi.Listenweg, PersonenApi.Listenweg + "?q=a&q=b", null, _sitzung);
        yield return new("GET", PersonenApi.Listenweg, PersonenApi.Listenweg + "?art=Human", null, _sitzung);
        yield return new("GET", PersonenApi.Listenweg, PersonenApi.Listenweg + "?seite=0", null, _sitzung);
        yield return new("GET", PersonenApi.Listenweg, PersonenApi.Listenweg + "?proSeite=0", null, _sitzung);
        yield return new("GET", PersonenApi.Suchweg, PersonenApi.Suchweg, null, _sitzung);
        yield return new("GET", boards, $"{boards}?sortierung=x", null, _sitzung);
        yield return new("GET", boards, $"{boards}?seite=0", null, _sitzung);
        yield return new("GET", boards, $"{boards}?proSeite=0", null, _sitzung);
        yield return new("GET", boards, $"{boards}?sortierung=zuletzt&q=x", null, _sitzung);
        yield return new("GET", board, $"{boards}/unbekannt", null, _sitzung);
        yield return new("GET", board, $"{boards}/unbekannt?kartenProSpalte=999", null, _sitzung);
        yield return new("GET", BeschreibungApi.Seitenweg, $"{boards}/unbekannt/spalten/1/karten", null, _sitzung);
        yield return new("GET", BeschreibungApi.Seitenweg, $"{boards}/unbekannt/spalten/1/karten?limit=0", null, _sitzung);
        yield return new("GET", BeschreibungApi.Seitenweg, $"{boards}/unbekannt/spalten/abc/karten", null, _sitzung);
        yield return new("POST", boards, boards, """{"titel":"Vertrag"}""", _sitzung);
        yield return new("POST", "/api/git-remotes", "/api/git-remotes", """{"kuerzel":"github","name":"GitHub","basis":"https://ghp_token@github.com/o/"}""", _sitzung);
        yield return new("GET", BeschreibungApi.Infoweg, $"{boards}/unbekannt/info", null, _sitzung);
        yield return new("PUT", BeschreibungApi.Infoweg, $"{boards}/unbekannt/info", """{"text":"x"}""", _sitzung);
        yield return new("PUT", BeschreibungApi.Infoweg, $"{boards}/unbekannt/info", """{"version":1}""", _sitzung);
        yield return new("PUT", BeschreibungApi.Infoweg, $"{boards}/unbekannt/info", """{"text":"x","version":-1}""", _sitzung);
        yield return new("PUT", BeschreibungApi.Infoweg, $"{boards}/unbekannt/info", "[", _sitzung);
        yield return new("PUT", BeschreibungApi.Boardtitelweg, $"{boards}/unbekannt/titel", """{"titel":"Bau"}""", _sitzung);
        yield return new("POST", BeschreibungApi.Spaltenweg, $"{boards}/unbekannt/spalten", """{"name":"Bau"}""", _sitzung);
        yield return new("PUT", BeschreibungApi.Spaltennameweg, $"{boards}/unbekannt/spalten/1/name", """{"name":"Bau"}""", _sitzung);
        yield return new("PUT", BeschreibungApi.Spaltennameweg, $"{boards}/unbekannt/spalten/abc/name", """{"name":"Bau"}""", _sitzung);
        yield return new("PUT", BeschreibungApi.Spaltenstelleweg, $"{boards}/unbekannt/spalten/1/stelle", """{"index":0}""", _sitzung);
        yield return new("PUT", BeschreibungApi.Spaltenstelleweg, $"{boards}/unbekannt/spalten/abc/stelle", """{"index":0}""", _sitzung);
        yield return new("PATCH", BeschreibungApi.Spalteneinstellungenweg, $"{boards}/unbekannt/spalten/1/einstellungen", """{"farbe":"teal"}""", _sitzung);
        yield return new("PATCH", BeschreibungApi.Spalteneinstellungenweg, $"{boards}/unbekannt/spalten/abc/einstellungen", """{"farbe":"teal"}""", _sitzung);
        yield return new("DELETE", BeschreibungApi.Spaltenentfernenweg, $"{boards}/unbekannt/spalten/1", null, _sitzung);
        yield return new("DELETE", BeschreibungApi.Spaltenentfernenweg, $"{boards}/unbekannt/spalten/abc", null, _sitzung);
        yield return new("PUT", BeschreibungApi.Klassenquelleweg, $"{boards}/unbekannt/klassenquelle", """{"quelle":"eigene"}""", _sitzung);
        yield return new("PUT", BeschreibungApi.Klassenquelleweg, $"{boards}/unbekannt/klassenquelle", """{"quelle":"x"}""", _sitzung);
        yield return new("PUT", BeschreibungApi.Rechnenabweg, $"{boards}/unbekannt/rechnen-ab", """{"datum":"2026-11-01"}""", _sitzung);
        yield return new("PUT", BeschreibungApi.Rechnenabweg, $"{boards}/unbekannt/rechnen-ab", """{"datum":"morgen"}""", _sitzung);
        yield return new("PUT", BeschreibungApi.Transkriptweg, $"{boards}/unbekannt/transkripte", """{"erfassen":false}""", _sitzung);
        yield return new("PUT", BeschreibungApi.Transkriptweg, $"{boards}/unbekannt/transkripte", """{"erfassen":"aus"}""", _sitzung);
        yield return new("DELETE", BeschreibungApi.Transkriptweg, $"{boards}/unbekannt/transkripte", null, _sitzung);
        yield return new("PATCH", BeschreibungApi.Feverweg, $"{boards}/unbekannt/fever", """{"puffer":5}""", _sitzung);
        yield return new("PATCH", BeschreibungApi.Feverweg, $"{boards}/unbekannt/fever", """{"puffer":0}""", _sitzung);
        yield return new("GET", BeschreibungApi.Feverweg, $"{boards}/unbekannt/fever", null, _sitzung);
        yield return new("PUT", BeschreibungApi.Erledigtheisstweg, $"{boards}/unbekannt/erledigt-heisst", """{"spalteId":1}""", _sitzung);
        yield return new("PUT", BeschreibungApi.Erledigtheisstweg, $"{boards}/unbekannt/erledigt-heisst", """{"spalteId":"x"}""", _sitzung);
        yield return new("POST", BeschreibungApi.Klassenweg, $"{boards}/unbekannt/klassen", """{"schluessel":"neu","bezeichnung":"Neu","farbe":"red"}""", _sitzung);
        yield return new("POST", BeschreibungApi.Klassenweg, $"{boards}/unbekannt/klassen", """{"schluessel":"neu"}""", _sitzung);
        yield return new("PUT", BeschreibungApi.Klasseneinzelweg, $"{boards}/unbekannt/klassen/bug", """{"bezeichnung":"Neu","farbe":"red"}""", _sitzung);
        yield return new("PUT", BeschreibungApi.Klasseneinzelweg, $"{boards}/unbekannt/klassen/BUG", """{"bezeichnung":"Neu","farbe":"red"}""", _sitzung);
        yield return new("PUT", BeschreibungApi.Klasseneinzelweg, $"{boards}/unbekannt/klassen/none", """{"bezeichnung":"Neu","farbe":"red"}""", _sitzung);
        yield return new("DELETE", BeschreibungApi.Klasseneinzelweg, $"{boards}/unbekannt/klassen/bug", null, _sitzung);
        yield return new("DELETE", BeschreibungApi.Klasseneinzelweg, $"{boards}/unbekannt/klassen/BUG", null, _sitzung);
        yield return new("DELETE", BeschreibungApi.Klasseneinzelweg, $"{boards}/unbekannt/klassen/none", null, _sitzung);
        yield return new("POST", BeschreibungApi.Termineweg, $"{boards}/unbekannt/termine", """{"name":"Release","datum":"2026-12-15","farbe":"red","linie":"gestrichelt","staerke":"dick"}""", _sitzung);
        yield return new("POST", BeschreibungApi.Termineweg, $"{boards}/unbekannt/termine", """{"name":"Release"}""", _sitzung);
        yield return new("PUT", BeschreibungApi.Termineinzelweg, $"{boards}/unbekannt/termine/1",
            """{"name":"Release","datum":"2026-12-15","farbe":"red","linie":"gestrichelt","staerke":"dick","version":1}""", _sitzung);
        yield return new("PUT", BeschreibungApi.Termineinzelweg, $"{boards}/unbekannt/termine/abc",
            """{"name":"Release","datum":"2026-12-15","farbe":"red","linie":"gestrichelt","staerke":"dick","version":1}""", _sitzung);
        yield return new("DELETE", BeschreibungApi.Termineinzelweg, $"{boards}/unbekannt/termine/1", null, _sitzung);
        yield return new("DELETE", BeschreibungApi.Termineinzelweg, $"{boards}/unbekannt/termine/abc", null, _sitzung);
        yield return new("GET", BeschreibungApi.Termineweg, $"{boards}/unbekannt/termine", null, _sitzung);
        yield return new("PUT", BeschreibungApi.Anwendungsbindungsweg, $"{boards}/unbekannt/anwendungen/kd", null, _sitzung);
        yield return new("PUT", BeschreibungApi.Anwendungsbindungsweg, $"{boards}/unbekannt/anwendungen/KD", null, _sitzung);
        yield return new("DELETE", BeschreibungApi.Anwendungsbindungsweg, $"{boards}/unbekannt/anwendungen/kd", null, _sitzung);
        yield return new("DELETE", BeschreibungApi.Anwendungsbindungsweg, $"{boards}/unbekannt/anwendungen/KD", null, _sitzung);
        const string aufgabe = "/api/aufgaben/{guid}";
        var unbekannteAufgabe = "/api/aufgaben/" + Guid.Empty.ToString("D");
        yield return new("PATCH", aufgabe, unbekannteAufgabe, """{"beschreibung":"x"}""", _sitzung);
        yield return new("PATCH", aufgabe, "/api/aufgaben/abc", """{"beschreibung":"x"}""", _sitzung);
        yield return new("PATCH", aufgabe, unbekannteAufgabe, "[", _sitzung);
        yield return new("PATCH", aufgabe, unbekannteAufgabe, """{"beschreibung":5}""", _sitzung);
        yield return new("PATCH", aufgabe, unbekannteAufgabe, """{"version":0}""", _sitzung);
        yield return new("PATCH", aufgabe, unbekannteAufgabe, $$"""{"beschreibung":"{{new string('a', 20_001)}}"}""", _sitzung);
        const string fortschritt = aufgabe + "/fortschritt";
        var fortschrittsabruf = "/api/aufgaben/" + Guid.NewGuid().ToString("D") + "/fortschritt";
        yield return new("PUT", fortschritt, fortschrittsabruf, """{"prozent":101}""", _sitzung);
        yield return new("PUT", fortschritt, fortschrittsabruf, """{"kurzstatus":"mehr\nals eine Zeile"}""", _sitzung);
        yield return new("PUT", fortschritt, fortschrittsabruf, "{}", _sitzung);
        yield return new("DELETE", fortschritt, fortschrittsabruf, null, _sitzung);
        // I0109: die vier Wege der Abhängigkeiten weisen vor jeder Wirkung ab; jeder Code steht beschrieben (Form, Selbstbezug, unbekannte Aufgabe, Körper).
        foreach (var (art, vorlage) in new[] { ("braucht", "/api/aufgaben/{guid}/braucht/{vorgaenger}"), ("verwandt", "/api/aufgaben/{guid}/verwandt/{andere}") })
        {
            var gleich = Guid.NewGuid().ToString("D");
            foreach (var methode in new[] { "PUT", "DELETE" })
            {
                yield return new(methode, vorlage, $"/api/aufgaben/abc/{art}/{Guid.NewGuid():D}", null, _sitzung);
                yield return new(methode, vorlage, $"/api/aufgaben/{Guid.NewGuid():D}/{art}/abc", null, _sitzung);
                yield return new(methode, vorlage, $"/api/aufgaben/{gleich}/{art}/{gleich}", null, _sitzung);
                yield return new(methode, vorlage, $"/api/aufgaben/{Guid.NewGuid():D}/{art}/{Guid.NewGuid():D}", null, _sitzung);
            }
        }

        yield return new("GET", BeschreibungApi.Stromweg, BeschreibungApi.Stromweg, null, _sitzung);
        yield return new("GET", BeschreibungApi.Stromweg, BeschreibungApi.Stromweg + "?board=unbekannt", null, _sitzung);
        yield return new("POST", board + "/benutzt", $"{boards}/unbekannt/benutzt", null, _sitzung);
        yield return new("POST", BeschreibungApi.Boardkopierweg, $"{boards}/unbekannt/kopien", """{"titel":"Vertragskopie"}""", _sitzung);
        yield return new("POST", BeschreibungApi.Boardkopierweg, $"{boards}/unbekannt/kopien", """{"titel":5}""", _sitzung);
        const string unbekannteArchivierung = "/api/boards/unbekannt/archivierung";
        yield return new("PUT", BeschreibungApi.Archivierungsweg, unbekannteArchivierung, null, _sitzung);
        yield return new("DELETE", BeschreibungApi.Archivierungsweg, unbekannteArchivierung, null, _sitzung);
        yield return new("GET", BeschreibungApi.Archivliste, BeschreibungApi.Archivliste + "?proSeite=0", null, _sitzung);
        yield return new("GET", BeschreibungApi.Boarduebersicht, BeschreibungApi.Boarduebersicht + "?zustand=weg", null, _sitzung);
        yield return new("GET", BeschreibungApi.Loeschfolgenweg, "/api/boards/unbekannt/loeschfolgen", null, _sitzung);
        yield return new("DELETE", BeschreibungApi.Boardloeschweg, "/api/boards/unbekannt", null, _sitzung);
        yield return new("GET", "/api/benutzer", "/api/benutzer?seite=0", null, _sitzung);
        yield return new("GET", "/api/benutzer", "/api/benutzer?proSeite=0", null, _sitzung);
        yield return new("GET", "/api/benutzer", "/api/benutzer?q=a&q=b", null, _sitzung);
        yield return new("GET", "/api/benutzer-suche", "/api/benutzer-suche", null, _sitzung);
        yield return new("GET", "/api/benutzer/{kuerzel}/verlauf", "/api/benutzer/sa/verlauf?limit=0", null, _sitzung);
        yield return new("GET", "/api/benutzer/{kuerzel}/verlauf", "/api/benutzer/zz/verlauf", null, _sitzung);
        yield return new("PUT", "/api/benutzer/{kuerzel}/passwort", "/api/benutzer/zz/passwort", """{"neues":"neu-gesetztes-passwort-42"}""", _sitzung);
        yield return new("PUT", "/api/benutzer/{kuerzel}/passwort", "/api/benutzer/sa/passwort", """{"neues":"neu-gesetztes-passwort-42"}""", _sitzung);
        yield return new("PUT", "/api/benutzer/{kuerzel}/passwort", "/api/benutzer/sa/passwort", """{"neues":"kurz"}""", _sitzung);
        yield return new("PUT", "/api/benutzer/{kuerzel}/passwort", "/api/benutzer/sa/passwort", """{"neues":7}""", _sitzung);
        yield return new("DELETE", BenutzerverwaltungApi.Einzelroute, "/api/benutzer/zz", null, _sitzung);
        yield return new("DELETE", BenutzerverwaltungApi.Einzelroute, "/api/benutzer/sa", null, _sitzung);
        yield return new("GET", KuerzelApi.Folgenroute, KuerzelApi.Folgenweg("zz", "x1"), null, _sitzung);
        yield return new("GET", KuerzelApi.Folgenroute, "/api/personen/sa/kuerzel-folgen", null, _sitzung);
        yield return new("GET", KuerzelApi.Folgenroute, KuerzelApi.Folgenweg("sa", "X-1"), null, _sitzung);
        yield return new("GET", KuerzelApi.Folgenroute, KuerzelApi.Folgenweg("sa", "sa"), null, _sitzung);
        yield return new("PUT", KuerzelApi.Wechselroute, KuerzelApi.Wechselweg("zz"), KuerzelApi.Bestaetigt("x1"), _sitzung);
        yield return new("PUT", KuerzelApi.Wechselroute, KuerzelApi.Wechselweg("sa"), "[", _sitzung);
        yield return new("PUT", KuerzelApi.Wechselroute, KuerzelApi.Wechselweg("sa"), """{"neu":"x1"}""", _sitzung);
        yield return new("PUT", KuerzelApi.Wechselroute, KuerzelApi.Wechselweg("sa"), KuerzelApi.Bestaetigt("sa"), _sitzung);
    }

    private static IEnumerable<Abweisung> OhneAnmeldung(Dictionary<(string Methode, string Pfad), System.Text.Json.JsonElement> operationen)
    {
        foreach (var ((methode, pfad), operation) in operationen.Where(eintrag => Text(eintrag.Value, "x-anonym") == "nein"))
        {
            var abruf = pfad.Replace("{slug}", "x", StringComparison.Ordinal).Replace("{id}", "1", StringComparison.Ordinal);
            var koerper = operation.TryGetProperty("requestBody", out _) ? "{}" : null;
            yield return new(methode, pfad, abruf, koerper, null);
        }
    }

    private sealed record Abweisung(string Methode, string Pfad, string Abruf, string? Koerper, string? Cookie);
}
