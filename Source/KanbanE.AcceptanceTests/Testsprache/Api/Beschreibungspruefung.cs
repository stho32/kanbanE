using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

internal sealed partial class Beschreibungspruefung(Geruest geruest, Testinstanz instanz) : IAsyncDisposable
{
    private readonly BeschreibungApi _api = new(instanz);
    private string? _sitzung;

    public static async Task<Beschreibungspruefung> StarteAsync()
    {
        var geruest = await Geruest.GegebenEineLeereTestdatenbankUndEinFreierPort();
        try
        {
            var instanz = await geruest.WennDasProgrammStartet();
            await instanz.WarteAufStartzeileAsync();
            return new Beschreibungspruefung(geruest, instanz);
        }
        catch
        {
            await geruest.DisposeAsync();
            throw;
        }
    }

    public async Task RichteEinAsync() => _sitzung = await _api.RichteEinAsync();

    public ValueTask DisposeAsync() => geruest.DisposeAsync();

    public async Task PruefeFreieSichtenBeiOffenerEinrichtungAsync()
    {
        await PruefeFreieSichtenAsync(einrichtungOffen: true);
        var anonymitaet = (await _api.WeglisteAsync()).EnumerateArray().ToDictionary(WegAus, eintrag => Text(eintrag, "anonym"));
        Assert.That(anonymitaet[("POST", BeschreibungApi.Einrichtungsweg)], Is.EqualTo("einrichtung"));
        Assert.That(anonymitaet[("GET", BeschreibungApi.Boardanlageweg)], Is.EqualTo("nein"));
    }

    public Task PruefeFreieSichtenNachEinrichtungAsync() => PruefeFreieSichtenAsync(einrichtungOffen: false);

    public async Task PruefeVollstaendigkeitAsync()
    {
        var wege = ProtokollierteWege().Keys;
        var dokument = await _api.DokumentAsync();
        var liste = await _api.WeglisteAsync();
        var seite = await _api.SichtAsync(2);
        Assert.That(OperationenAus(dokument).Keys, Is.EquivalentTo(wege), "OpenAPI");
        Assert.That(liste.EnumerateArray().Select(WegAus), Is.EquivalentTo(wege), "Wegliste");
        Assert.That(BeschreibungApi.Seitenwege(seite), Is.EquivalentTo(wege), "HTML");
        TestContext.Out.WriteLine($"{wege.Count} Wege in allen drei Sichten, ein Fangweg nur im Startprotokoll.");
    }

    public async Task PruefePflichtangabenAsync()
    {
        var dokument = await _api.DokumentAsync();
        var info = dokument.GetProperty("info");
        var instanzauskunft = await instanz.RufeInstanzAsync();
        Assert.That(Text(info, "title"), Is.EqualTo("kanbanE API"));
        Assert.That(Text(info, "version"), Is.EqualTo(instanzauskunft.Version));
        var anonymitaet = ProtokollierteWege();
        var zugangsgrenzen = ProtokollierteZugangsgrenzen();
        var komponenten = dokument.GetProperty("components");
        var warteschema = komponenten.GetProperty("schemas").GetProperty("Wartezeitantwort");
        Assert.That(warteschema.GetProperty("properties").TryGetProperty("wartezeitSekunden", out _), Is.True);
        var sitzung = komponenten.GetProperty("securitySchemes").GetProperty("Sitzung");
        Assert.That(Text(sitzung, "type"), Is.EqualTo("apiKey"), "OpenAPI bezeichnet auch Cookies mit dem Typ apiKey.");
        Assert.That(Text(sitzung, "in"), Is.EqualTo("cookie"));
        Assert.That(Text(sitzung, "name"), Is.EqualTo("__Host-kanbanE-sitzung"));
        PruefeSchemaKey(komponenten.GetProperty("securitySchemes"), info);
        foreach (var ((methode, pfad), operation) in OperationenAus(dokument))
        {
            var weg = $"{methode} {pfad}";
            var zusammenfassung = operation.TryGetProperty("summary", out var titel) && !string.IsNullOrWhiteSpace(titel.GetString());
            Assert.That(zusammenfassung, Is.True, $"{weg}: .Beschreibe fehlt oder ist leer.");
            var anonym = Text(operation, "x-anonym");
            Assert.That(anonym, Is.EqualTo(anonymitaet[(methode, pfad)]), weg);
            Assert.That(operation.TryGetProperty("security", out var sicherheit), Is.True, weg);
            if (anonym == "immer")
            {
                Assert.That(sicherheit.GetArrayLength(), Is.Zero, weg);
            }
            if (anonym == "einrichtung")
            {
                Assert.That(sicherheit.GetArrayLength(), Is.EqualTo(2), weg);
                Assert.That(sicherheit[0].EnumerateObject(), Is.Empty, weg);
                Assert.That(sicherheit[1].TryGetProperty("Sitzung", out _), Is.True, weg);
            }

            var antworten = operation.GetProperty("responses");
            Assert.That(antworten.EnumerateObject().Any(antwort => antwort.Name.StartsWith('2')), Is.True, $"{weg}: .Produces fehlt.");
            if (anonym == "nein")
            {
                PruefeSicherheit(sicherheit, antworten, zugangsgrenzen[(methode, pfad)], weg);
                var fehler = SchemaZu(dokument, SchemaVon(AntwortZu(antworten, "401", weg)));
                Assert.That(fehler.GetProperty("properties").TryGetProperty("fehler", out _), Is.True, weg);
            }

            if (!BeschreibungApi.BeiOffenerEinrichtungFrei(methode, pfad))
            {
                PruefeFehlercodes(antworten, "409", "einrichtung.offen");
            }

            if (operation.TryGetProperty("requestBody", out var koerper))
            {
                // Ein PATCH ändert nur, was er nennt: er hat keine Pflichtfelder (R00043, „fehlend heißt bleibt“).
                // Der Sammelweg nennt die Liste der Änderungen als einziges Pflichtfeld (R00144); jede Änderung darin ist eine Teiländerung.
                var hatKeineEinzelpflichtfelder = (methode == "PATCH" && pfad != "/api/aufgaben") || pfad == Koerperproben.FortschrittswegVorlage;
                if (hatKeineEinzelpflichtfelder)
                {
                    Assert.That(Pflichtfelder(dokument, koerper), Is.Empty, weg);
                }
                else
                {
                    Assert.That(Pflichtfelder(dokument, koerper), Is.Not.Empty, weg);
                }
                foreach (var status in new[] { "400", "408", "413", "415" })
                {
                    AntwortZu(antworten, status, weg);
                }

                PruefeFehlercodes(antworten, "408", "anfrage.zu-langsam");
            }

            // Herkunfts- und Signalwege lesen nur, um einen nicht leeren Körper abzuweisen.
            var liestKoerperOhneBeschreibung = pfad is Koerperproben.HerkunftswegVorlage or Koerperproben.AufgabenSignalwegVorlage
                || (methode == "DELETE" && pfad == Koerperproben.FortschrittswegVorlage);
            if (liestKoerperOhneBeschreibung)
            {
                PruefeFehlercodes(antworten, "408", "anfrage.zu-langsam");
            }
        }
    }

    public async Task PruefeBoardanlageAsync()
    {
        var dokument = await _api.DokumentAsync();
        var operation = OperationenAus(dokument)[("POST", BeschreibungApi.Boardanlageweg)];
        Assert.That(Pflichtfelder(dokument, operation.GetProperty("requestBody")), Is.EqualTo(new[] { "titel" }));
        var antworten = operation.GetProperty("responses");
        Assert.That(SchemaZu(dokument, SchemaVon(antworten.GetProperty("201"))).TryGetProperty("properties", out _), Is.True);
        PruefeFehlercodes(antworten, "400", "anfrage.ungueltig", "board.titel-leer", "board.titel-zu-lang", "board.titel-ohne-adresse",
            "board.titel-ungueltig");
        PruefeFehlercodes(antworten, "401", "anmeldung.erforderlich");
        PruefeFehlercodes(antworten, "409", "board.adresse-vergeben", "einrichtung.offen");
        PruefeFehlercodes(antworten, "413", "anfrage.zu-gross");
        PruefeFehlercodes(antworten, "415", "anfrage.kein-json");
        var varianten = SchemaVon(antworten.GetProperty("409")).GetProperty("oneOf");
        var gesamt = varianten.EnumerateArray().Select(schema => SchemaZu(dokument, schema).GetProperty("properties"));
        Assert.That(gesamt.Any(felder => felder.TryGetProperty("fehler", out _) && felder.TryGetProperty("slug", out _)), Is.True);
        var ohneTitel = await _api.SendeJsonAsync("POST", BeschreibungApi.Boardanlageweg, "{}", _sitzung);
        BeschreibungApi.PruefeUngueltig(ohneTitel, "Board anlegen ohne Titel");
    }

    public async Task PruefeInfowegeAsync()
    {
        var dokument = await _api.DokumentAsync();
        var operationen = OperationenAus(dokument);
        var lesen = operationen[("GET", BeschreibungApi.Infoweg)].GetProperty("responses");
        Assert.That(SchemaZu(dokument, SchemaVon(lesen.GetProperty("200"))).GetProperty("properties").TryGetProperty("version", out _), Is.True);
        PruefeFehlercodes(lesen, "401", "anmeldung.erforderlich");
        PruefeFehlercodes(lesen, "404", "board.nicht-gefunden");
        var setzen = operationen[("PUT", BeschreibungApi.Infoweg)];
        Assert.That(Pflichtfelder(dokument, setzen.GetProperty("requestBody")), Is.EqualTo(new[] { "text" }));
        var antworten = setzen.GetProperty("responses");
        PruefeFehlercodes(antworten, "400", "anfrage.ungueltig", "info.text-ungueltig", "info.text-zu-lang", "info.version-ungueltig");
        PruefeFehlercodes(antworten, "401", "anmeldung.erforderlich");
        PruefeFehlercodes(antworten, "403", "recht.fehlt", "herkunft.unzulaessig");
        PruefeFehlercodes(antworten, "404", "board.nicht-gefunden");
        PruefeFehlercodes(antworten, "408", "anfrage.zu-langsam");
        PruefeFehlercodes(antworten, "409", "info.veraltet", "einrichtung.offen");
        PruefeFehlercodes(antworten, "413", "anfrage.zu-gross");
        PruefeFehlercodes(antworten, "415", "anfrage.kein-json");
        PruefeFehlercodes(antworten, "503", "info.zu-schnell");
    }

    public async Task PruefeBoardtitelwegAsync()
    {
        var dokument = await _api.DokumentAsync();
        var wege = OperationenAus(dokument);
        var setzen = wege[("PUT", BeschreibungApi.Boardtitelweg)];
        Assert.That(Pflichtfelder(dokument, setzen.GetProperty("requestBody")), Is.EqualTo(new[] { "titel" }));
        var antworten = setzen.GetProperty("responses");
        var erfolg = SchemaZu(dokument, SchemaVon(antworten.GetProperty("200"))).GetProperty("properties");
        Assert.That(erfolg.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(new[] { "slug", "titel" }));
        PruefeFehlercodes(antworten, "400", "anfrage.ungueltig", "board.titel-leer", "board.titel-zu-lang", "board.titel-ohne-adresse",
            "board.titel-ungueltig");
        PruefeFehlercodes(antworten, "401", "anmeldung.erforderlich");
        PruefeFehlercodes(antworten, "403", "recht.fehlt", "anmeldung.sitzung-erforderlich", "herkunft.unzulaessig");
        PruefeFehlercodes(antworten, "404", "board.nicht-gefunden");
        PruefeFehlercodes(antworten, "413", "anfrage.zu-gross");
        PruefeFehlercodes(antworten, "415", "anfrage.kein-json");
        var hatAbfragefelder = setzen.TryGetProperty("parameters", out var parameter)
            && parameter.EnumerateArray().Any(feld => Text(feld, "in") == "query");
        Assert.That(hatAbfragefelder, Is.False);
    }

    public async Task PruefePersonenanlageAsync()
    {
        var liste = await _api.WeglisteAsync();
        Assert.That(liste.EnumerateArray().Select(WegAus), Does.Contain(("POST", BeschreibungApi.Personenweg)));
        var dokument = await _api.DokumentAsync();
        var operation = OperationenAus(dokument)[("POST", BeschreibungApi.Personenweg)];
        Assert.That(Pflichtfelder(dokument, operation.GetProperty("requestBody")),
            Is.EquivalentTo(new[] { "kuerzel", "name", "art" }));
        var antworten = operation.GetProperty("responses");
        PruefeFehlercodes(antworten, "400", "anfrage.ungueltig", "kuerzel.ungueltig", "name.ungueltig", "art.ungueltig");
        PruefeFehlercodes(antworten, "401", "anmeldung.erforderlich");
        PruefeFehlercodes(antworten, "409", "person.kuerzel-vergeben", "person.zu-viele", "einrichtung.offen");
        PruefeFehlercodes(antworten, "413", "anfrage.zu-gross");
        PruefeFehlercodes(antworten, "415", "anfrage.kein-json");
        var antwortschema = SchemaZu(dokument, SchemaVon(antworten.GetProperty("201")));
        Assert.That(antwortschema.GetProperty("properties").EnumerateObject().Select(feld => feld.Name),
            Is.EquivalentTo(new[] { "kuerzel", "name", "art" }));
    }

    public async Task PruefeStromwegAsync()
    {
        var dokument = await _api.DokumentAsync();
        var strom = OperationenAus(dokument)[("GET", BeschreibungApi.Stromweg)];
        var parameter = strom.GetProperty("parameters").EnumerateArray().Single(eintrag => Text(eintrag, "name") == "board");
        Assert.That(Text(parameter, "in"), Is.EqualTo("query"));
        var antworten = strom.GetProperty("responses");
        Assert.That(antworten.GetProperty("200").GetProperty("content").TryGetProperty("text/event-stream", out _), Is.True);
        PruefeFehlercodes(antworten, "400", "board.ungueltig");
        PruefeFehlercodes(antworten, "401", "anmeldung.erforderlich");
        PruefeFehlercodes(antworten, "403", "herkunft.unzulaessig");
        PruefeFehlercodes(antworten, "404", "board.nicht-gefunden");
        PruefeFehlercodes(antworten, "503", "strom.zu-viele");
    }

    // R00134: die Zusammenfassung steht nur in der Vollform; die Prüfungen der bisherigen Liste fragen sie ausdrücklich.
    public async Task PruefeWeglisteAsync()
    {
        var liste = (await _api.VollformWurzelAsync()).GetProperty("endpunkte").EnumerateArray().ToArray();
        var sortiert = liste.Select(WegAus).OrderBy(weg => weg.Pfad, StringComparer.Ordinal).ThenBy(weg => weg.Methode, StringComparer.Ordinal);
        Assert.That(liste.Select(WegAus), Is.EqualTo(sortiert));
        var dokument = OperationenAus(await _api.DokumentAsync());
        var zugangsgrenzen = ProtokollierteZugangsgrenzen();
        foreach (var eintrag in liste)
        {
            var felder = eintrag.EnumerateObject().Select(feld => feld.Name).ToArray();
            Assert.That(felder, Is.SupersetOf(new[] { "methode", "pfad", "anonym", "zugangsgrenze", "zusammenfassung" }));
            Assert.That(felder, Is.SubsetOf(new[] { "methode", "pfad", "anonym", "zugangsgrenze", "zusammenfassung" }.Concat(Kurzformfelder.RechtNachI0089)));
            var weg = WegAus(eintrag);
            Assert.That(Text(eintrag, "zusammenfassung"), Is.EqualTo(Text(dokument[weg], "summary")), weg.ToString());
            Assert.That(Text(eintrag, "anonym"), Is.EqualTo(Text(dokument[weg], "x-anonym")), weg.ToString());
            Assert.That(Text(eintrag, "zugangsgrenze"), Is.EqualTo(zugangsgrenzen[weg]), $"{weg}: gleich der Zeile api.endpunkt");
        }

        Assert.That(liste.Select(WegAus), Is.EquivalentTo(zugangsgrenzen.Keys), "jeder Weg der Liste hat seine Zeile api.endpunkt");
    }

    // K6, K8: der Kopf „ausweis“ sagt einem Agenten ohne Vorwissen, wie er den Key sendet; Kopfzeile, Form und Weg stammen nur von hier.
    public async Task PruefeAusweisDerWeglisteAsync()
    {
        var wurzel = await _api.VollformWurzelAsync();
        Assert.That(wurzel.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(new[] { "ausweis", "endpunkte" }));
        var ausweis = wurzel.GetProperty("ausweis");
        Assert.That(ausweis.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(new[] { "kopf", "form", "beispiel", "woher", "ohne", "nurSitzung", "flut", "wer" }));
        Assert.That(Text(ausweis, "kopf"), Is.EqualTo("Authorization"));
        Assert.That(Text(ausweis, "form"), Is.EqualTo("Bearer kbe_<43 Zeichen>"));
        Assert.That(Text(ausweis, "beispiel"), Is.EqualTo("GET /api/wer"));
        Assert.That(Text(ausweis, "woher"), Does.Contain("Eigene API-Keys"));
        Assert.That(Text(ausweis, "ohne"), Does.Contain("401").And.Contain("anmeldung.erforderlich").And.Contain("WWW-Authenticate"));
        Assert.That(Text(ausweis, "nurSitzung"), Does.Contain("403").And.Contain("anmeldung.sitzung-erforderlich"));
        Assert.That(Text(ausweis, "flut"), Does.Contain("503").And.Contain("anfrage.zu-viele").And.Contain("Retry-After: 1"));
        Assert.That(Text(ausweis, "form"), Does.Not.Match(@"kbe_[A-Za-z0-9_-]{43}"), "kein Beispielwert ist ein gültiger Key");
        var liste = wurzel.GetProperty("endpunkte").EnumerateArray().ToArray();
        var wer = liste.Single(eintrag => Text(eintrag, "methode") == "GET" && Text(eintrag, "pfad") == "/api/wer");
        var passwort = liste.Single(eintrag => Text(eintrag, "methode") == "PUT" && Text(eintrag, "pfad") == "/api/wer/passwort");
        var instanzweg = liste.Single(eintrag => Text(eintrag, "methode") == "GET" && Text(eintrag, "pfad") == "/api/instanz");
        Assert.That((Text(wer, "zugangsgrenze"), Text(passwort, "zugangsgrenze"), Text(instanzweg, "zugangsgrenze")), Is.EqualTo(("auch-key", "sitzung", "anonym")));
    }

    // K7: die Seite führt die Spalte „Zugang“ mit dem Wert je Weg und den Abschnitt „Anmelden“ mit demselben Satz wie der Kopf „ausweis“.
    public async Task PruefeZugangAufDerSeiteAsync()
    {
        var seite = await _api.SichtAsync(2);
        BeschreibungApi.PruefeLokaleSeite(seite);
        Assert.That(seite.Inhalt, Does.Not.Contain("Anonymität"));
        Assert.That(seite.Inhalt, Does.Not.Match(@"kbe_[A-Za-z0-9_-]{43}"), "D3: kein Beispielwert auf der Seite ist ein gültiger Key");
        Assert.That((await _api.SichtAsync(0)).Inhalt, Does.Not.Match(@"kbe_[A-Za-z0-9_-]{43}"), "D3: auch nicht im OpenAPI-Dokument");
        Assert.That(seite.Inhalt, Does.Contain("<th scope=\"col\">Zugang</th>"));
        var wurzel = await _api.WeglisteWurzelAsync();
        var ausweis = wurzel.GetProperty("ausweis");
        var anmelden = Regex.Match(seite.Inhalt, "<h2 id=\"anmelden\">Anmelden</h2>(?<abschnitt>.*?)<h2", RegexOptions.Singleline).Groups["abschnitt"].Value;
        var abschnitt = WebUtility.HtmlDecode(anmelden);
        Assert.That(abschnitt, Does.Contain(Text(ausweis, "kopf")).And.Contain(Text(ausweis, "form")).And.Contain(Text(ausweis, "beispiel")));
        var erwartet = new Dictionary<string, string> { ["anonym"] = "anonym", ["auch-key"] = "Key oder Sitzung", ["sitzung"] = "nur Sitzung" };
        foreach (var eintrag in wurzel.GetProperty("endpunkte").EnumerateArray())
        {
            var zelle = $"<tr><th scope=\"row\">{Text(eintrag, "methode")}</th><td>{erwartet[Text(eintrag, "zugangsgrenze")]}</td>";
            var tabellenanfang = seite.Inhalt.IndexOf($"<h2>{WebUtility.HtmlEncode(Text(eintrag, "pfad"))}</h2>", StringComparison.Ordinal);
            Assert.That(tabellenanfang, Is.GreaterThanOrEqualTo(0), Text(eintrag, "pfad"));
            var tabelle = seite.Inhalt[tabellenanfang..seite.Inhalt.IndexOf("</table>", tabellenanfang, StringComparison.Ordinal)];
            Assert.That(tabelle, Does.Contain(zelle), $"{Text(eintrag, "methode")} {Text(eintrag, "pfad")}");
        }
    }

    private static void PruefeSchemaKey(JsonElement schemas, JsonElement info)
    {
        var key = schemas.GetProperty("Key");
        Assert.That(Text(key, "type"), Is.EqualTo("http"));
        Assert.That(Text(key, "scheme"), Is.EqualTo("bearer"));
        Assert.That(Text(key, "bearerFormat"), Does.StartWith("kbe_"));
        Assert.That(Text(key, "description"), Does.Contain("Authorization: Bearer kbe_").And.Contain("GET /api/wer"));
        Assert.That(Text(info, "description"), Does.Contain("Authorization").And.Contain("GET /api/wer"));
        Assert.That(Text(key, "description") + Text(info, "description"), Does.Not.Match(@"kbe_[A-Za-z0-9_-]{43}"));
    }

    // K5: security je Weg nach der Zugangsgrenze der Zeile api.endpunkt; Sitzungswege nennen die 403.
    private static void PruefeSicherheit(JsonElement sicherheit, JsonElement antworten, string zugangsgrenze, string weg)
    {
        var namen = sicherheit.EnumerateArray().Select(alternative => string.Join('+', alternative.EnumerateObject().Select(schema => schema.Name))).ToArray();
        if (zugangsgrenze == "auch-key")
        {
            Assert.That(namen, Is.EqualTo(new[] { "Key", "Sitzung" }), weg);
            return;
        }

        Assert.That(namen, Is.EqualTo(new[] { "Sitzung" }), weg);
        PruefeFehlercodes(antworten, "403", "anmeldung.sitzung-erforderlich");
    }

    private Dictionary<(string Methode, string Pfad), string> ProtokollierteZugangsgrenzen()
    {
        var zeilen = instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "api.endpunkt" && zeile.Text("methode") != "*");
        return zeilen.ToDictionary(zeile => (zeile.Text("methode") ?? "", BeschreibungApi.OhneRoutenbedingung(zeile.Text("pfad") ?? "")),
            zeile => zeile.Text("zugangsgrenze") ?? "");
    }

    public async Task PruefeSeiteAsync()
    {
        var seite = await _api.SichtAsync(2);
        BeschreibungApi.PruefeLokaleSeite(seite);
        var dokument = await _api.DokumentAsync();
        var parameter = OperationenAus(dokument)[("GET", BeschreibungApi.Seitenweg)].GetProperty("parameters");
        var limit = parameter.EnumerateArray().Single(eintrag => Text(eintrag, "name") == "limit");
        Assert.That(parameter.EnumerateArray().Select(eintrag => Text(eintrag, "name")),
            Is.EquivalentTo(new[] { "slug", "id", "nach", "limit", "X-KanbanE-Wer" }));
        var spaltenId = parameter.EnumerateArray().Single(eintrag => Text(eintrag, "name") == "id");
        Assert.That(Text(spaltenId, "in"), Is.EqualTo("path"));
        Assert.That(spaltenId.GetProperty("required").GetBoolean(), Is.True);
        var beschreibung = Text(limit, "description");
        Assert.That(beschreibung, Does.Contain("<"));
        Assert.That(seite.Inhalt, Does.Contain(WebUtility.HtmlEncode(beschreibung)).And.Not.Contain(beschreibung));
    }

    public async Task PruefePfadueberschriftenAufSchmalenSeitenAsync()
    {
        await _api.SichtAsync(2);
        foreach (var breite in new[] { 320, 360, 375, 1280 })
        {
            foreach (var dunkel in new[] { false, true })
            {
                var fall = $"{breite} px, {(dunkel ? "dunkel" : "hell")}";
                var messung = await instanz.MessePfadueberschriftDerBeschreibungAsync(new Seitenbreite(breite, 800), dunkel, BeschreibungApi.Seitenweg);
                Assert.That(messung.RechterRand, Is.LessThanOrEqualTo(messung.Sichtbar), $"{fall}: Die Pfadüberschrift ragt über den sichtbaren Bereich.");
                Assert.That(messung.Dokumentbreite, Is.LessThanOrEqualTo(messung.Sichtbar), $"{fall}: Die Seite braucht eine horizontale Geste.");
            }
        }
    }

    public async Task PruefeGleichzeitigenErstenAufrufAsync()
    {
        var aufrufe = Enumerable.Range(0, 16).Select(index => _api.SichtAsync(index % 3)).ToArray();
        await Task.WhenAll(aufrufe);
        var bauzeilen = instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "api.beschreibung-gebaut").ToArray();
        Assert.That(bauzeilen, Has.Length.EqualTo(1), "Gleichzeitige erste Aufrufe bauen die Beschreibung genau einmal.");
        var dokumente = aufrufe.Where((_, index) => index % 3 == 0).Select(aufruf => aufruf.Result.Inhalt).Distinct().ToArray();
        Assert.That(dokumente, Has.Length.EqualTo(1));
    }

    public async Task PruefeEinmaligenBauAsync()
    {
        var zuerst = await _api.SichtAsync(0, BeschreibungApi.FremderHost);
        var dokument = BeschreibungApi.LiesJson(zuerst);
        Assert.That(dokument.TryGetProperty("servers", out _), Is.False);
        Assert.That(zuerst.Inhalt, Does.Not.Contain(BeschreibungApi.FremderHost));
        // Budget der OpenAPI-Beschreibung (R00016 Ergänzung 2026-12-07, ADR-0024, PO-Entscheidung #199): die Grenze steht einmal in Endpunktgrenzen.OpenapiInByte.
        // Der Weg „Anmeldung einrichten“ braucht mit Körper und sieben Fehlerklassen 4 807 Byte, jeder weitere Weg kommt dazu.
        Assert.That(zuerst.Koerperbytes.Length, Is.InRange(1, Endpunktgrenzen.OpenapiInByte));
        var listenlaenge = 0;
        for (var index = 1; index < 200; index++)
        {
            var sicht = index % 3;
            var danach = await _api.SichtAsync(sicht);
            Assert.That(danach.Inhalt, Does.Not.Contain(BeschreibungApi.FremderHost));
            if (sicht == 0)
            {
                Assert.That(danach.Koerperbytes.Span.SequenceEqual(zuerst.Koerperbytes.Span), Is.True,
                    "OpenAPI muss mit anderem Host byte-gleich sein.");
            }
            if (sicht == 1)
            {
                listenlaenge = danach.Koerperbytes.Length;
                // PO #287 (ADR-0090): die Kurzform ist die Standardantwort, ihre Grenze steht in Endpunktgrenzen.
                Assert.That(listenlaenge, Is.InRange(1, Endpunktgrenzen.Kurzform));
            }
        }

        var bauzeilen = instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "api.beschreibung-gebaut").ToArray();
        Assert.That(bauzeilen, Has.Length.EqualTo(1));
        Assert.That(bauzeilen.Single().Zahl("anzahl"), Is.EqualTo(ProtokollierteWege().Count));
        TestContext.Out.WriteLine($"200 Abrufe, ein Bau, OpenAPI: {zuerst.Koerperbytes.Length} Byte, Wegliste: {listenlaenge} Byte.");
    }

    private async Task PruefeFreieSichtenAsync(bool einrichtungOffen)
    {
        var dokument = await _api.SichtAsync(0);
        var liste = await _api.SichtAsync(1);
        var seite = await _api.SichtAsync(2);
        BeschreibungApi.PruefeInhaltstyp(dokument, BeschreibungApi.Json);
        BeschreibungApi.PruefeInhaltstyp(liste, BeschreibungApi.Json);
        BeschreibungApi.PruefeInhaltstyp(seite, BeschreibungApi.Html);
        Assert.That(Text(BeschreibungApi.LiesJson(dokument), "openapi"), Does.StartWith("3.1."));
        await _api.PruefeAnmeldegrenzeAsync(einrichtungOffen);
    }

    private Dictionary<(string Methode, string Pfad), string> ProtokollierteWege()
    {
        var zeilen = instanz.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "api.endpunkt").ToArray();
        var fangwege = zeilen.Where(zeile => zeile.Text("methode") == "*").Select(zeile => zeile.Text("pfad"));
        Assert.That(fangwege, Is.EqualTo(new[] { "/api/{**rest}" }));
        return zeilen.Where(zeile => zeile.Text("methode") != "*").ToDictionary(
            zeile => (zeile.Text("methode") ?? "", BeschreibungApi.OhneRoutenbedingung(zeile.Text("pfad") ?? "")),
            zeile => zeile.Text("anonym") ?? "");
    }

    private static Dictionary<(string Methode, string Pfad), JsonElement> OperationenAus(JsonElement dokument)
    {
        var operationen = new Dictionary<(string Methode, string Pfad), JsonElement>();
        foreach (var pfad in dokument.GetProperty("paths").EnumerateObject())
        {
            foreach (var operation in pfad.Value.EnumerateObject())
            {
                operationen.Add((operation.Name.ToUpperInvariant(), pfad.Name), operation.Value);
            }
        }

        return operationen;
    }

    private static (string Methode, string Pfad) WegAus(JsonElement eintrag) => (Text(eintrag, "methode"), Text(eintrag, "pfad"));

    private static string Text(JsonElement json, string feld) => json.GetProperty(feld).GetString() ?? "";

    private static JsonElement AntwortZu(JsonElement antworten, string status, string weg)
    {
        Assert.That(antworten.TryGetProperty(status, out var antwort), Is.True, $"{weg}: .Fehler({status}, …) fehlt.");
        return antwort;
    }

    private static void PruefeFehlercodes(JsonElement antworten, string status, params string[] codes)
    {
        var beschrieben = Text(antworten.GetProperty(status), "description").Split(" | ");
        Assert.That(beschrieben, Is.SupersetOf(codes), status);
    }

    private static string[] Pflichtfelder(JsonElement dokument, JsonElement koerper)
    {
        var hatPflichtfelder = SchemaZu(dokument, SchemaVon(koerper)).TryGetProperty("required", out var pflicht);
        if (!hatPflichtfelder)
        {
            return [];
        }

        return pflicht.EnumerateArray().Select(feld => feld.GetString() ?? "").ToArray();
    }

    private static JsonElement SchemaVon(JsonElement nachricht) =>
        nachricht.GetProperty("content").GetProperty(BeschreibungApi.Json).GetProperty("schema");

    private static JsonElement SchemaZu(JsonElement dokument, JsonElement schema)
    {
        if (schema.TryGetProperty("$ref", out var verweis))
        {
            var name = (verweis.GetString() ?? "").Split('/').Last();
            return dokument.GetProperty("components").GetProperty("schemas").GetProperty(name);
        }

        return schema;
    }
}
