using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using KanbanE.AcceptanceTests.Treiber;
using static KanbanE.AcceptanceTests.Testsprache.Api.Feldart;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

internal sealed partial class Beschreibungspruefung
{
    public async Task PruefePflichtfelderAsync()
    {
        var dokument = await _api.DokumentAsync();
        var proben = new Koerperproben(_api, instanz);
        await proben.PruefeAsync(dokument, proben.PruefeBeispielAsync);
    }

    // R00060 K4, Angriffsmatrix I0207 E: jeder Weg mit Körper im Zustand, in dem sein Beispiel angenommen wird.
    public async Task PruefeTuerUeberJedenWegAsync()
    {
        var dokument = await _api.DokumentAsync();
        var proben = new Koerperproben(_api, instanz);
        await proben.PruefeAsync(dokument, proben.TasteDieTuerAbAsync);
        proben.DannStehtJedeAbweisungOhneFehlschlagImProtokoll();
    }

    // R00113 (I0041) Angriffsmatrix G1/G2: jeder andere Weg mit Körper weist `zeitpunkt` ab, auch null und die Schreibvariante des Namens;
    // die Fälle kommen aus der Wegeliste der Beschreibung, nicht aus Beispielen.
    public async Task PruefeNachtragUeberJedenWegAsync()
    {
        var dokument = await _api.DokumentAsync();
        var proben = new Koerperproben(_api, instanz);
        await proben.PruefeAsync(dokument, proben.TasteDenNachtragAb);
        proben.DannWurdeJederAndereWegDreimalAbgetastet();
    }

    // R00061 K5, Abtastung (d): jedes als einzeilig markierte Feld jedes Wegs mit Körper.
    public async Task PruefeEinzeilerUeberJedesFeldAsync()
    {
        var dokument = await _api.DokumentAsync();
        var proben = new Koerperproben(_api, instanz);
        await proben.PruefeAsync(dokument, proben.TasteDieEinzeilerAbAsync);
        proben.DannWurdeJedesEinzeiligeFeldAbgetastet();
        proben.DannStehtJedeEinzeilerAbweisungOhneFehlschlagImProtokoll();
    }

    // R00120 (I0241) Angriffsmatrix F4: jeder Weg der Ausnahmeliste nennt `zeitpunkt` in seinem Körper und die Codes des Nachtragens in seinen Antworten.
    public async Task PruefeDieNachtragswegeNennenIhreCodesAsync()
    {
        var dokument = await _api.DokumentAsync();
        var operationen = OperationenAus(dokument);
        foreach (var weg in BeschreibungApi.WegeMitNachtrag)
        {
            Assert.That(operationen.TryGetValue(weg, out var operation), Is.True, $"{weg}: der Weg fehlt in der Beschreibung");
            var schema = SchemaZu(dokument, SchemaVon(operation.GetProperty("requestBody")));
            Assert.That(schema.GetProperty("properties").EnumerateObject().Select(feld => feld.Name), Does.Contain("zeitpunkt"), $"{weg}: Körperfeld zeitpunkt");
            var antworten = operation.GetProperty("responses");
            PruefeFehlercodes(antworten, "400", "zeitpunkt.ungueltig", "zeitpunkt.zukunft", "zeitpunkt.zu-frueh");
            PruefeFehlercodes(antworten, "403", "zeitpunkt.recht-fehlt");
            var istDerKommentarweg = weg == ("POST", BeschreibungApi.Kommentarweg);
            if (istDerKommentarweg)
            {
                PruefeFehlercodes(antworten, "409", "zeitpunkt.vor-verlauf");
            }
        }
    }

    // R00075 K2: an jeden JSON-Weg und an beide Herkunfts- und Signalwege kommt der Anfang des Beispiels mit 5 Bytes je
    // Sekunde. Die Proben laufen gleichzeitig, jede in dem Zustand, in dem das Beispiel angenommen würde: der Test dauert so etwa eine Schonfrist.
    public async Task PruefeTroepfelnUeberJedenWegAsync()
    {
        var dokument = await _api.DokumentAsync();
        var proben = new Koerperproben(_api, instanz);
        await proben.PruefeAsync(dokument, proben.StarteTroepfelnAsync);
        await proben.DannAntwortetJederWegZuLangsamAsync(KoerperschemasAus(dokument).Count);
    }

    // R00060 K4, Angriffsmatrix I0207 E3: die Feldart je Zeichenkettenfeld jedes Körperschemas.
    public async Task PruefeFeldartenAsync()
    {
        var dokument = await _api.DokumentAsync();
        var mitKoerper = KoerperschemasAus(dokument);
        var abweichungen = new List<string>();
        foreach (var beispiel in Koerperproben.Beispiele(null!))
        {
            var schemafelder = Zeichenkettenfelder(dokument, mitKoerper[beispiel.Weg]).Select(feld => feld.Name).ToHashSet();
            var tabellenfelder = beispiel.Feldarten.Select(eintrag => eintrag.Feld).ToHashSet();
            abweichungen.AddRange(schemafelder.Except(tabellenfelder).Select(feld => $"{beispiel.Weg}: Feld '{feld}' ohne Art"));
            abweichungen.AddRange(tabellenfelder.Except(schemafelder).Select(feld => $"{beispiel.Weg}: Art für '{feld}', das das Schema nicht kennt"));
        }

        Assert.That(abweichungen, Is.Empty);
    }

    private static Dictionary<(string Methode, string Pfad), JsonElement> KoerperschemasAus(JsonElement dokument) =>
        OperationenAus(dokument)
            .Where(eintrag => eintrag.Value.TryGetProperty("requestBody", out _))
            .ToDictionary(eintrag => eintrag.Key, eintrag => eintrag.Value.GetProperty("requestBody"));

    private static IReadOnlyList<Zeichenkettenfeld> Zeichenkettenfelder(JsonElement dokument, JsonElement koerper)
    {
        var schema = SchemaZu(dokument, SchemaVon(koerper));
        var felder = new List<Zeichenkettenfeld>();
        if (!schema.TryGetProperty("properties", out var eigenschaften))
        {
            return felder;
        }

        foreach (var eigenschaft in eigenschaften.EnumerateObject())
        {
            var feldschema = SchemaZu(dokument, eigenschaft.Value);
            var istText = HatTyp(feldschema, "string") && !IstZahl(feldschema);
            var istTextliste = HatTyp(feldschema, "array") && feldschema.TryGetProperty("items", out var eintrag)
                && HatTyp(SchemaZu(dokument, eintrag), "string");
            if (istText || istTextliste)
            {
                felder.Add(new Zeichenkettenfeld(eigenschaft.Name, istTextliste));
            }
        }

        return felder;
    }

    // Die Beschreibung lässt Zahlen auch als Text zu ("type": ["integer", "string"]); sie sind keine Zeichenkettenfelder.
    private static bool IstZahl(JsonElement schema) => HatTyp(schema, "integer") || HatTyp(schema, "number");

    private static bool HatTyp(JsonElement schema, string typ)
    {
        if (!schema.TryGetProperty("type", out var angabe))
        {
            return false;
        }

        if (angabe.ValueKind == JsonValueKind.Array)
        {
            return angabe.EnumerateArray().Any(eintrag => eintrag.GetString() == typ);
        }

        return angabe.GetString() == typ;
    }

    private sealed class Koerperproben(BeschreibungApi api, Testinstanz instanz)
    {
        public const string HerkunftswegVorlage = "/api/aufgaben/{guid}/herkunft/{element}";
        public const string BrauchtwegVorlage = "/api/aufgaben/{guid}/braucht/{vorgaenger}";
        public const string VerwandtwegVorlage = "/api/aufgaben/{guid}/verwandt/{andere}";
        public const string AufgabenSignalwegVorlage = "/api/aufgaben/{guid}/signale/{schluessel}";
        public const string FortschrittswegVorlage = "/api/aufgaben/{guid}/fortschritt";
        private const string Platzhalter = "\"__ersatzzeichen__\"";
        private const string Ersatzzeichen = "\"\\ud800\"";
        private readonly Dictionary<(string Methode, string Pfad), JsonElement> _antworten = [];
        private string? _sitzung;
        private int _abtastungen;
        private readonly List<string> _einzeiligeFelder = [];
        private readonly Dictionary<string, Task<Lieferergebnis>> _troepfelproben = [];

        public async Task PruefeAsync(JsonElement dokument, Func<JsonElement, Koerperbeispiel, string, string, Task> probe)
        {
            var mitKoerper = KoerperschemasAus(dokument);
            var beispiele = Beispiele(this).ToArray();
            Assert.That(beispiele.Select(beispiel => beispiel.Weg), Is.EquivalentTo(mitKoerper.Keys),
                "Für jeden Weg mit Körper braucht die Pflichtfeldprobe genau einen Beispielkörper.");

            foreach (var beispiel in beispiele)
            {
                if (beispiel.Vorher is not null)
                {
                    await beispiel.Vorher();
                }

                var (pfad, vollstaendig) = beispiel.Inhalt();
                await probe(dokument, beispiel, pfad, vollstaendig);
                var antwort = await SendeAsync(beispiel.Weg.Methode, pfad, vollstaendig, beispiel.Anonym);
                BeschreibungApi.PruefeVollstaendigenKoerper(antwort, beispiel.Weg.ToString());
                if (antwort.GesetzteCookies.Length != 0 && antwort.Inhalt.Length != 0)
                {
                    _sitzung = antwort.GesetzteCookies.Single().Split(';')[0];
                }

                if (antwort.Inhalt.Length != 0)
                {
                    _antworten.Add(beispiel.Weg, BeschreibungApi.LiesJson(antwort));
                }
            }
        }

        public async Task PruefeBeispielAsync(JsonElement dokument, Koerperbeispiel beispiel, string pfad, string vollstaendig)
        {
            var (methode, _) = beispiel.Weg;
            var pflichtfelder = Pflichtfelder(dokument, KoerperschemasAus(dokument)[beispiel.Weg]);
            if (beispiel.Weg.Pfad == FortschrittswegVorlage)
            {
                Assert.That(pflichtfelder, Is.Empty, $"{pfad}: Prozent oder Kurzstatus genügt");
                var ohneStand = await SendeAsync(methode, pfad, "{}", beispiel.Anonym);
                Assert.That((ohneStand.Status, ohneStand.Inhalt), Is.EqualTo((400, """{"fehler":"fortschritt.leer"}""")));
                return;
            }

            if (methode == "PATCH" && beispiel.Weg.Pfad != "/api/aufgaben")
            {
                Assert.That(pflichtfelder, Is.Empty, $"{methode} {pfad}: eine Teiländerung hat keine Pflichtfelder");
                var leer = await SendeAsync(methode, pfad, "{}", beispiel.Anonym);
                if (IstTeilaufgabenaenderung(beispiel) || IstVorliebenaenderung(beispiel) || IstFeveraenderung(beispiel) || IstSpalteneinstellung(beispiel))
                {
                    // R00051 K2 und Angriffsmatrix I0104 T5, E6: an einer Teilaufgabe nennt eine Änderung mindestens ein Feld; „nichts genannt“ ist ein Fehler der Anfrage.
                    // Ebenso bei den Vorlieben (Angriffsmatrix I0163 E2) und den Fever-Einstellungen (Angriffsmatrix I0081 B2): eine leere Änderung ist 400 anfrage.ungueltig, nie 200 — ein leerer Körper
                    // darf nicht als „alles zurücksetzen“ oder als stille Änderung gelten.
                    Assert.That((leer.Status, leer.Inhalt), Is.EqualTo((400, """{"fehler":"anfrage.ungueltig"}""")), $"{methode} {pfad} mit {{}}: keine Änderung genannt");
                    return;
                }

                Assert.That(leer.Status, Is.EqualTo(200), $"{methode} {pfad} mit {{}}: nichts genannt, nichts geändert");
                return;
            }

            Assert.That(pflichtfelder, Is.Not.Empty, $"{methode} {pfad}");
            var vorlage = JsonNode.Parse(vollstaendig)?.AsObject() ?? throw new InvalidOperationException("Beispielkörper fehlt.");
            Assert.That(pflichtfelder, Is.EquivalentTo(vorlage.Select(feld => feld.Key)), $"{methode} {pfad}: Pflichtfelder des Minimalbeispiels");
            foreach (var feld in pflichtfelder)
            {
                var gekuerzt = vorlage.DeepClone().AsObject();
                Assert.That(gekuerzt.Remove(feld), Is.True, $"{methode} {pfad}: Pflichtfeld '{feld}' fehlt im Beispiel.");
                var antwort = await SendeAsync(methode, pfad, gekuerzt.ToJsonString(), beispiel.Anonym);
                BeschreibungApi.PruefeUngueltig(antwort, $"{methode} {pfad} ohne '{feld}'");
            }
        }

        // (a) Feldname mit Ersatzzeichen hinten und vorn, (b) jedes Zeichenkettenfeld des Schemas einzeln ersetzt, (c) erster Text als rohe Bytes.
        public async Task TasteDieTuerAbAsync(JsonElement dokument, Koerperbeispiel beispiel, string pfad, string vollstaendig)
        {
            var weg = $"{beispiel.Weg.Methode} {pfad}";
            var vergleich = new Lesesichtvergleich();
            var vorher = await LesesichtAsync(dokument, vergleich);
            Assert.That(vorher, Is.Not.Empty, $"{weg}: ohne Lesesicht prüft die Abtastung keinen Bestand");
            var vorlage = JsonNode.Parse(vollstaendig)?.AsObject() ?? throw new InvalidOperationException("Beispielkörper fehlt.");
            var varianten = new List<(string Name, byte[] Koerper)>
            {
                ("(a) Feldname hinten", Koerper.Text(vollstaendig[..vollstaendig.LastIndexOf('}')] + "," + Ersatzzeichen + ":1}")),
                ("(a') Feldname vorn", Koerper.Text("{" + Ersatzzeichen + ":1," + vollstaendig[(vollstaendig.IndexOf('{') + 1)..]))
            };
            foreach (var feld in Zeichenkettenfelder(dokument, KoerperschemasAus(dokument)[beispiel.Weg]))
            {
                varianten.Add(($"(b) {feld.Name}", Ersetzt(vorlage, feld)));
            }

            varianten.Add(("(c) erster Text roh", ErsterTextRoh(vorlage, weg)));
            foreach (var (name, koerper) in varianten)
            {
                var antwort = await api.SendeBytesAsync(beispiel.Weg.Methode, pfad, koerper, Sitzung(beispiel.Anonym));
                Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((400, """{"fehler":"anfrage.ungueltig"}""")), $"{weg} {name}");
                _abtastungen++;
            }

            Assert.That(await LesesichtAsync(dokument, vergleich), Is.EqualTo(vorher), $"{weg}: die Lesesicht bleibt unverändert");
        }

        private int _nachtragsproben;
        private int _wegeMitNachtrag;

        private static readonly ImmutableArray<(string Name, string Wert)> Nachtragsvarianten =
        [
            ("zeitpunkt", "\"2026-03-01T08:00:00Z\""), ("zeitpunkt", "null"), ("Zeitpunkt", "\"2026-03-01T08:00:00Z\""), ("ZEITPUNKT", "null")
        ];

        public async Task TasteDenNachtragAb(JsonElement dokument, Koerperbeispiel beispiel, string pfad, string vollstaendig)
        {
            var weg = $"{beispiel.Weg.Methode} {pfad}";
            var liestDenNachtrag = BeschreibungApi.WegeMitNachtrag.Contains(beispiel.Weg);
            if (liestDenNachtrag)
            {
                return;
            }

            _wegeMitNachtrag++;
            var vergleich = new Lesesichtvergleich();
            var vorher = await LesesichtAsync(dokument, vergleich);
            foreach (var (name, wert) in Nachtragsvarianten)
            {
                var koerper = vollstaendig[..vollstaendig.LastIndexOf('}')].TrimEnd();
                var trenner = koerper.EndsWith('{') ? "" : ",";
                var mitFeld = Koerper.Text($"{koerper}{trenner}\"{name}\":{wert}}}");
                var antwort = await api.SendeBytesAsync(beispiel.Weg.Methode, pfad, mitFeld, Sitzung(beispiel.Anonym));
                Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((400, """{"fehler":"anfrage.ungueltig"}""")), $"{weg} mit {name}={wert}");
                _nachtragsproben++;
            }

            Assert.That(await LesesichtAsync(dokument, vergleich), Is.EqualTo(vorher), $"{weg}: die Lesesicht bleibt unverändert");
        }

        public void DannWurdeJederAndereWegDreimalAbgetastet()
        {
            var mitKoerper = Beispiele(this).Count() - BeschreibungApi.WegeMitNachtrag.Length;
            Assert.That(_wegeMitNachtrag, Is.EqualTo(mitKoerper), "Positivkontrolle: jeder Weg mit Körper außer den Wegen der Ausnahmeliste");
            Assert.That(_nachtragsproben, Is.EqualTo(Nachtragsvarianten.Length * mitKoerper));
        }

        private static bool IstTeilaufgabenaenderung(Koerperbeispiel beispiel) =>
            beispiel.Weg.Methode == "PATCH" && beispiel.Weg.Pfad == "/api/aufgaben/{guid}/teilaufgaben/{id}";

        private static bool IstVorliebenaenderung(Koerperbeispiel beispiel) =>
            beispiel.Weg.Methode == "PATCH" && beispiel.Weg.Pfad == Vorlieben.ThemaJeBenutzer.Pfad;

        // Angriffsmatrix I0076 C2: eine leere Änderung der Spalteneinstellungen ist 400 anfrage.ungueltig, nie 200.
        private static bool IstSpalteneinstellung(Koerperbeispiel beispiel) =>
            beispiel.Weg.Methode == "PATCH" && beispiel.Weg.Pfad == BeschreibungApi.Spalteneinstellungenweg;

        private static bool IstFeveraenderung(Koerperbeispiel beispiel) =>
            beispiel.Weg.Methode == "PATCH" && beispiel.Weg.Pfad == BeschreibungApi.Feverweg;

        private static bool IstTeilaufgabentext(Koerperbeispiel beispiel, string feld) =>
            feld == "text" && beispiel.Weg.Pfad.Contains("/teilaufgaben", StringComparison.Ordinal);

        // (d) je einzeiligem Feld vier Verstöße einzeln; die Antwort trägt den Code dieses Felds, nie 2xx, nie 5xx.
        public async Task TasteDieEinzeilerAbAsync(JsonElement dokument, Koerperbeispiel beispiel, string pfad, string vollstaendig)
        {
            var weg = $"{beispiel.Weg.Methode} {pfad}";
            var vergleich = new Lesesichtvergleich();
            var vorher = await LesesichtAsync(dokument, vergleich);
            var vorlage = JsonNode.Parse(vollstaendig)?.AsObject() ?? throw new InvalidOperationException("Beispielkörper fehlt.");
            var einzeilig = beispiel.Feldarten.Where(eintrag => eintrag.Art == Einzeilig).Select(eintrag => eintrag.Feld).ToHashSet();
            var felder = Zeichenkettenfelder(dokument, KoerperschemasAus(dokument)[beispiel.Weg]).Where(feld => einzeilig.Contains(feld.Name));
            foreach (var feld in felder)
            {
                var feldname = $"{beispiel.Weg.Methode} {beispiel.Weg.Pfad} {feld.Name}";
                _einzeiligeFelder.Add(feldname);
                var istVerweis = feld.Name == Repository;
                if (istVerweis)
                {
                    _ausnahmen.Add(feldname);
                }

                // R00081 K3/K8: Füllzeichen und Kombinationszeichen ohne Träger gelten in jedem einzeiligen Feld, außer im Verweis „repository“.
                var verstoesse = istVerweis ? VerstoesseGegenDenVerweis : VerstoesseGegenJedesFeld;
                foreach (var verstoss in verstoesse)
                {
                    var antwort = await api.SendeBytesAsync(beispiel.Weg.Methode, pfad, MitWert(vorlage, feld, verstoss), Sitzung(beispiel.Anonym));
                    var fall = $"{weg} {feld.Name} = {verstoss}: {antwort.Status} {antwort.Inhalt}";
                    Assert.That(antwort.Status, Is.EqualTo(400), fall);
                    _einzeilerProben++;
                    var code = BeschreibungApi.LiesJson(antwort).GetProperty("fehler").GetString() ?? "";
                    // Der Text einer Teilaufgabe heißt im Körper „text“, sein Code laut R00051 „teilaufgabe.ungueltig“: die Abweichung ist ausdrücklich genannt.
                    var istCodeDesFelds = code.EndsWith("ungueltig", StringComparison.Ordinal) && code != "anfrage.ungueltig"
                        && (code.Contains(feld.Name, StringComparison.Ordinal) || (IstTeilaufgabentext(beispiel, feld.Name) && code == "teilaufgabe.ungueltig"));
                    Assert.That(istCodeDesFelds, Is.True, fall);
                }
            }

            Assert.That(await LesesichtAsync(dokument, vergleich), Is.EqualTo(vorher), $"{weg}: die Lesesicht bleibt unverändert");
        }

        // Verweis, keine Anzeige (PO Zeile 168): „repository“ nimmt Füllzeichen an und wird nicht gekürzt; das prüft FuellzeichenFelderTests (E10).
        private const string Repository = "repository";

        private static readonly ImmutableArray<string> VerstoesseGegenDenVerweis = [@"Al\u202Epha", @"Alpha\u200B", @"Al\u2028pha", @"Al\u0007pha"];

        private static readonly ImmutableArray<string> VerstoesseGegenJedesFeld =
        [
            ..VerstoesseGegenDenVerweis, @"\u3164", @"\u2800", @"\uFFA0", @"\u115F\u1160", @"Alpha\u3164\u034F", @"\u17B4\u3164Alpha"
        ];

        private readonly List<string> _ausnahmen = [];
        private int _einzeilerProben;

        public void DannWurdeJedesEinzeiligeFeldAbgetastet()
        {
            Assert.That(_ausnahmen, Is.EquivalentTo(new[] { "POST /api/anwendungen repository", "PUT /api/anwendungen/{kuerzel} repository" }),
                "die benannte Ausnahme „repository“ steht mit Grund im Mitschnitt der Abtastung");
            var erwartet = Beispiele(this)
                .SelectMany(beispiel => beispiel.Feldarten.Where(eintrag => eintrag.Art == Einzeilig)
                    .Select(eintrag => $"{beispiel.Weg.Methode} {beispiel.Weg.Pfad} {eintrag.Feld}"));
            Assert.That(_einzeiligeFelder, Is.EquivalentTo(erwartet), "jedes einzeilige Feld der Tabelle wurde geprobt");
        }

        private static byte[] MitWert(JsonObject vorlage, Zeichenkettenfeld feld, string maskiert)
        {
            var koerper = vorlage.DeepClone().AsObject();
            JsonNode wert = JsonValue.Create("__einzeiler__");
            if (feld.IstListe)
            {
                wert = new JsonArray(JsonValue.Create("__einzeiler__"));
            }

            koerper[feld.Name] = wert;
            return Koerper.Text(koerper.ToJsonString().Replace("__einzeiler__", maskiert, StringComparison.Ordinal));
        }

        // H2: je Probe eine Abweisung mit dem Code des Felds im Mitschnitt (Positivkontrolle), nie ein Fehlschlag (kein 5xx).
        public void DannStehtJedeEinzeilerAbweisungOhneFehlschlagImProtokoll()
        {
            var protokoll = instanz.Konsolenprotokoll();
            var abweisungen = protokoll.Count(zeile => zeile.Ereignis == "anfrage.abgewiesen"
                && (zeile.Text("grund") ?? "").EndsWith("ungueltig", StringComparison.Ordinal) && zeile.Text("grund") != "anfrage.ungueltig");
            Assert.That(_einzeilerProben, Is.GreaterThan(0));
            Assert.That(abweisungen, Is.GreaterThanOrEqualTo(_einzeilerProben), "Positivkontrolle: je Probe eine Abweisung mit dem Code des Felds");
            Assert.That(protokoll.Where(zeile => zeile.Ereignis == "anfrage.fehlgeschlagen").Select(zeile => zeile.Roh), Is.Empty);
        }

        // Startet die Tröpfelprobe des Wegs und wartet nicht: die Antwort kommt erst nach der Schonfrist, die anderen Wege laufen derweil.
        public Task StarteTroepfelnAsync(JsonElement dokument, Koerperbeispiel beispiel, string pfad, string vollstaendig)
        {
            _troepfelproben.Add(beispiel.Weg.ToString(), Troepfle(beispiel.Weg.Methode, pfad, vollstaendig, beispiel.Anonym));
            if (beispiel.Weg.Pfad == FortschrittswegVorlage)
            {
                _troepfelproben.Add("DELETE " + FortschrittswegVorlage, Troepfle("DELETE", pfad, "{}", anonym: false));
            }

            var istAufgabenaenderung = beispiel.Weg.Methode == "PATCH" && beispiel.Weg.Pfad == "/api/aufgaben/{guid}";
            if (istAufgabenaenderung)
            {
                // Die Herkunftswege haben keinen Körper in der Beschreibung, lesen ihn aber vor jeder Prüfung des Rechts.
                var herkunftsweg = $"/api/aufgaben/{Text(_antworten[("POST", BeschreibungApi.Aufgabenweg)], "id")}/herkunft/probe:1";
                _troepfelproben.Add("PUT " + HerkunftswegVorlage, Troepfle("PUT", herkunftsweg, "{}", anonym: false));
                _troepfelproben.Add("DELETE " + HerkunftswegVorlage, Troepfle("DELETE", herkunftsweg, "{}", anonym: false));
            }

            var istSignalvorgabeaenderung = beispiel.Weg.Methode == "PUT" && beispiel.Weg.Pfad == SignalApi.Einzelpfad;
            if (istSignalvorgabeaenderung)
            {
                var aufgabe = Text(_antworten[("POST", BeschreibungApi.Aufgabenweg)], "id");
                var signalweg = $"/api/aufgaben/{aufgabe}/signale/probe";
                _troepfelproben.Add("PUT " + AufgabenSignalwegVorlage, Troepfle("PUT", signalweg, "{}", anonym: false));
                _troepfelproben.Add("DELETE " + AufgabenSignalwegVorlage, Troepfle("DELETE", signalweg, "{}", anonym: false));
                // I0109: die vier Wege der Abhängigkeiten haben keinen Körper in der Beschreibung, lesen ihn aber vor jeder Prüfung des Rechts (Leerkörper).
                var brauchtweg = $"/api/aufgaben/{aufgabe}/braucht/{Guid.NewGuid():D}";
                var verwandtweg = $"/api/aufgaben/{aufgabe}/verwandt/{Guid.NewGuid():D}";
                _troepfelproben.Add("PUT " + BrauchtwegVorlage, Troepfle("PUT", brauchtweg, "{}", anonym: false));
                _troepfelproben.Add("DELETE " + BrauchtwegVorlage, Troepfle("DELETE", brauchtweg, "{}", anonym: false));
                _troepfelproben.Add("PUT " + VerwandtwegVorlage, Troepfle("PUT", verwandtweg, "{}", anonym: false));
                _troepfelproben.Add("DELETE " + VerwandtwegVorlage, Troepfle("DELETE", verwandtweg, "{}", anonym: false));
            }

            return Task.CompletedTask;
        }

        // 1 000 Bytes angekündigt (unter dem kleinsten Höchstmaß eines Wegs), vom Anfang des Beispiels höchstens ein paar Bytes je Sekunde gesendet.
        private Task<Lieferergebnis> Troepfle(string methode, string pfad, string beispielkoerper, bool anonym)
        {
            var lieferung = Koerpertransport.MitInhaltslaenge(pfad, Sitzung(anonym), beispielkoerper.PadRight(1000), 1000,
                Koerpertransport.FuenfBytesJeSekunde, methode);
            return instanz.LiefereKoerperAsync(lieferung);
        }

        public async Task DannAntwortetJederWegZuLangsamAsync(int wegeMitKoerper)
        {
            var ergebnisse = await Task.WhenAll(_troepfelproben.Select(async probe => (Weg: probe.Key, Ergebnis: await probe.Value)));
            var erwarteteProben = wegeMitKoerper + 9;
            Assert.That(ergebnisse, Has.Length.EqualTo(erwarteteProben), "Jeder JSON-Weg und alle körperlosen Elementwege der Probe sind abgetastet.");
            foreach (var (weg, ergebnis) in ergebnisse)
            {
                Assert.That((ergebnis.Status, ergebnis.Koerper.Trim()), Is.EqualTo((408, """{"fehler":"anfrage.zu-langsam"}""")), $"{weg}: {ergebnis.RohAntwort}");
            }

            var protokoll = instanz.Konsolenprotokoll();
            Assert.That(protokoll.Where(zeile => zeile.Stufe == "Error").Select(zeile => zeile.Roh), Is.Empty);
            Assert.That(protokoll.Any(zeile => zeile.Ereignis == "anfrage.fehlgeschlagen"), Is.False);
            var abweisungen = protokoll.Count(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Text("grund") == "anfrage.zu-langsam");
            Assert.That(abweisungen, Is.EqualTo(erwarteteProben), "je Probe genau eine Abweisung mit dem festen Grund");
        }

        public void DannStehtJedeAbweisungOhneFehlschlagImProtokoll()
        {
            var protokoll = instanz.Konsolenprotokoll();
            var abweisungen = protokoll.Count(zeile => zeile.Ereignis == "anfrage.abgewiesen" && zeile.Text("grund") == "anfrage.ungueltig");
            Assert.That(_abtastungen, Is.GreaterThan(0));
            Assert.That(abweisungen, Is.GreaterThanOrEqualTo(_abtastungen), "Positivkontrolle: je Variante eine Abweisung im Mitschnitt");
            Assert.That(protokoll.Where(zeile => zeile.Ereignis == "anfrage.fehlgeschlagen").Select(zeile => zeile.Roh), Is.Empty);
        }

        private static byte[] Ersetzt(JsonObject vorlage, Zeichenkettenfeld feld)
        {
            var koerper = vorlage.DeepClone().AsObject();
            JsonNode wert = JsonValue.Create("__ersatzzeichen__");
            if (feld.IstListe)
            {
                wert = new JsonArray(JsonValue.Create("__ersatzzeichen__"));
            }

            koerper[feld.Name] = wert;
            return Koerper.Text(koerper.ToJsonString().Replace(Platzhalter, Ersatzzeichen, StringComparison.Ordinal));
        }

        // Der erste Text eines Feldes der obersten Ebene; hat der Körper keinen (die Mengenwege tragen ihre Texte in einer Liste), der erste Text in der Tiefe.
        private static byte[] ErsterTextRoh(JsonObject vorlage, string weg)
        {
            var koerper = vorlage.DeepClone().AsObject();
            var erster = koerper.FirstOrDefault(feld => feld.Value?.GetValueKind() == JsonValueKind.String).Key;
            if (erster is not null)
            {
                koerper[erster] = "__ersatzzeichen__";
            }
            else
            {
                var istErsetzt = ErsetzeErstenTextInDerTiefe(koerper);
                if (!istErsetzt)
                {
                    return ErsterFeldnameRoh(koerper, weg);
                }
            }

            var teile = koerper.ToJsonString().Split("__ersatzzeichen__");
            return Koerper.MitRohenBytes(teile[0], "ED A0 80", teile[1]);
        }

        // Ein Körper ohne jeden Text (nur Wahrheitswerte oder Zahlen, R00098) trägt die rohen Bytes im Namen seines ersten Felds: die Tür prüft auch Feldnamen.
        private static byte[] ErsterFeldnameRoh(JsonObject vorlage, string weg)
        {
            Assert.That(vorlage, Is.Not.Empty, $"{weg}: das Beispiel trägt weder Text noch ein Feld");
            var json = vorlage.ToJsonString();
            var endeDesNamens = json.IndexOf('"', 2);
            var geteilt = (json[..endeDesNamens] + "__ersatzzeichen__" + json[endeDesNamens..]).Split("__ersatzzeichen__");
            return Koerper.MitRohenBytes(geteilt[0], "ED A0 80", geteilt[1]);
        }

        private static bool ErsetzeErstenTextInDerTiefe(JsonNode knoten)
        {
            if (knoten is JsonArray liste)
            {
                for (var index = 0; index < liste.Count; index++)
                {
                    if (liste[index]?.GetValueKind() == JsonValueKind.String)
                    {
                        liste[index] = "__ersatzzeichen__";
                        return true;
                    }

                    if (liste[index] is JsonNode kind && ErsetzeErstenTextInDerTiefe(kind))
                    {
                        return true;
                    }
                }

                return false;
            }

            if (knoten is JsonObject objekt)
            {
                foreach (var feld in objekt.ToArray())
                {
                    if (feld.Value?.GetValueKind() == JsonValueKind.String)
                    {
                        objekt[feld.Key] = "__ersatzzeichen__";
                        return true;
                    }

                    if (feld.Value is JsonNode kind && ErsetzeErstenTextInDerTiefe(kind))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // Alle Lesewege ohne offene Pfadangabe, die zweimal hintereinander dasselbe liefern; der Ereignisstrom endet nie.
        private async Task<IReadOnlyList<string>> LesesichtAsync(JsonElement dokument, Lesesichtvergleich vergleich)
        {
            var sicht = new List<string>();
            foreach (var ((methode, route), _) in OperationenAus(dokument))
            {
                var pfad = Lesepfad(route);
                var istLesbar = methode == "GET" && route != BeschreibungApi.Stromweg && !pfad.Contains('{', StringComparison.Ordinal);
                if (!istLesbar)
                {
                    continue;
                }

                var beginn = DateTimeOffset.UtcNow;
                var erste = await api.LiesMitSitzungAsync(pfad, _sitzung);
                var zweite = await api.LiesMitSitzungAsync(pfad, _sitzung);
                vergleich.Erfasse(sicht, pfad, erste, zweite, beginn, DateTimeOffset.UtcNow);
            }

            return sicht;
        }

        private string Lesepfad(string route)
        {
            var hatBoard = _antworten.ContainsKey(("POST", BeschreibungApi.Boardanlageweg));
            if (!hatBoard)
            {
                return route;
            }

            return route.Replace("{slug}", Boardslug(), StringComparison.Ordinal);
        }

        private string? Sitzung(bool anonym)
        {
            if (anonym)
            {
                return null;
            }

            return _sitzung ?? throw new InvalidOperationException("Testsitzung fehlt.");
        }

        private Task<Apiantwort> SendeAsync(string methode, string pfad, string koerper, bool anonym) =>
            api.SendeJsonAsync(methode, pfad, koerper, Sitzung(anonym));

        // Der Weg einer Spalte, die ein früheres Beispiel über den Weg des Anlegens erzeugt hat.
        public string Spaltenweg(string vorlage)
        {
            var angelegt = _antworten[("POST", BeschreibungApi.Spaltenweg)];
            return vorlage.Replace("{slug}", Boardslug(), StringComparison.Ordinal)
                .Replace("{id}", angelegt.GetProperty("id").GetInt32().ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal);
        }

        public static IEnumerable<Koerperbeispiel> Beispiele(Koerperproben proben)
        {
            const string einrichtung = BeschreibungApi.Einrichtungsweg;
            const string passwort = BeschreibungApi.SuperadminPasswort;
            yield return new(("POST", einrichtung), () => (einrichtung, $$"""{"passwort":"{{passwort}}"}"""), [("passwort", Geheim)], Anonym: true);
            yield return new(("POST", BeschreibungApi.Sitzungsweg),
                () => (BeschreibungApi.Sitzungsweg, $$"""{"anmeldename":"superadmin","passwort":"{{passwort}}"}"""),
                [("anmeldename", Form), ("passwort", Geheim)], Anonym: true);
            yield return new(("POST", BeschreibungApi.Ablageweg),
                () => (BeschreibungApi.Ablageweg, JsonSerializer.Serialize(new { pfad = proben.Api.NeuerAblageordner() })), [("pfad", Form)]);
            yield return new(("PUT", AblageApi.Pfad),
                () => (AblageApi.Pfad, JsonSerializer.Serialize(new { bisher = 1, pfad = proben.Api.NeuerAblageordner() })), [("pfad", Form)]);
            yield return new(("POST", ApiKeyApi.Keys), () => (ApiKeyApi.Keys, """{"name":"Vertragsprobe"}"""), [("name", Einzeilig)]);
            yield return new(("POST", BeschreibungApi.Boardanlageweg), () => (BeschreibungApi.Boardanlageweg, """{"titel":"Vertrag"}"""),
                [("titel", Einzeilig)]);
            yield return new(("POST", BeschreibungApi.Boardkopierweg),
                () => (BeschreibungApi.Boardkopierweg.Replace("{slug}", proben.Boardslug(), StringComparison.Ordinal), """{"titel":"Vertragskopie"}"""),
                [("titel", Einzeilig)]);
            yield return new(("PUT", BeschreibungApi.Infoweg),
                () => (BeschreibungApi.Infoweg.Replace("{slug}", proben.Boardslug(), StringComparison.Ordinal), """{"text":"Probe"}"""),
                [("text", Mehrzeilig)]);
            yield return new(("PUT", BeschreibungApi.Boardtitelweg),
                () => (BeschreibungApi.Boardtitelweg.Replace("{slug}", proben.Boardslug(), StringComparison.Ordinal), """{"titel":"Vertrag"}"""),
                [("titel", Einzeilig)]);
            // I0075: die Spalte des Anlegens heißt „Vertragsspalte“; Umbenennen und Ordnen arbeiten an ihr.
            yield return new(("POST", BeschreibungApi.Spaltenweg),
                () => (BeschreibungApi.Spaltenweg.Replace("{slug}", proben.Boardslug(), StringComparison.Ordinal), """{"name":"Vertragsspalte"}"""),
                [("name", Einzeilig)]);
            yield return new(("PUT", BeschreibungApi.Spaltennameweg),
                () => (proben.Spaltenweg(BeschreibungApi.Spaltennameweg), """{"name":"Vertragsspalte"}"""), [("name", Einzeilig)]);
            yield return new(("PUT", BeschreibungApi.Spaltenstelleweg),
                () => (proben.Spaltenweg(BeschreibungApi.Spaltenstelleweg), """{"index":0}"""), []);
            yield return new(("PATCH", BeschreibungApi.Spalteneinstellungenweg),
                () => (proben.Spaltenweg(BeschreibungApi.Spalteneinstellungenweg), """{"farbe":"teal"}"""), [("notiz", Einzeilig), ("farbe", Form), ("eigentuemer", Form)]);
            yield return new(("PUT", BeschreibungApi.Klassenquelleweg),
                () => (BeschreibungApi.Klassenquelleweg.Replace("{slug}", proben.Boardslug(), StringComparison.Ordinal), """{"quelle":"eigene"}"""), [("quelle", Form), ("erwartet", Form)]);
            // I0080: beide Wege nehmen null an (zurücksetzen); damit ist das Beispiel in jedem Zustand gültig.
            yield return new(("PUT", BeschreibungApi.Rechnenabweg),
                () => (BeschreibungApi.Rechnenabweg.Replace("{slug}", proben.Boardslug(), StringComparison.Ordinal), """{"datum":"2026-11-01"}"""), [("datum", Form)]);
            yield return new(("PUT", BeschreibungApi.Erledigtheisstweg),
                () => (BeschreibungApi.Erledigtheisstweg.Replace("{slug}", proben.Boardslug(), StringComparison.Ordinal), """{"spalteId":null}"""), []);
            // I0081: der Fever-Weg nimmt null an (zurücksetzen); kein Feld ist Pflicht, das Beispiel ist in jedem Zustand gültig.
            yield return new(("PATCH", BeschreibungApi.Feverweg),
                () => (BeschreibungApi.Feverweg.Replace("{slug}", proben.Boardslug(), StringComparison.Ordinal), """{"puffer":null}"""), [("aufloesung", Form), ("zieltermin", Form)]);
            // I0077: die Klasse des Anlegens heißt „Vertragsklasse“; Ändern arbeitet an ihr. Die Quelle „eigene“ steht durch das Beispiel davor.
            yield return new(("POST", BeschreibungApi.Klassenweg),
                () => (BeschreibungApi.Klassenweg.Replace("{slug}", proben.Boardslug(), StringComparison.Ordinal), """{"schluessel":"vertrag","bezeichnung":"Vertragsklasse","farbe":"red"}"""),
                [("schluessel", Form), ("bezeichnung", Einzeilig), ("farbe", Form)]);
            yield return new(("PUT", BeschreibungApi.Klasseneinzelweg),
                () => (BeschreibungApi.Klasseneinzelweg.Replace("{slug}", proben.Boardslug(), StringComparison.Ordinal).Replace("{schluessel}", "vertrag", StringComparison.Ordinal),
                    """{"bezeichnung":"Vertragsklasse 2","farbe":"blue"}"""),
                [("bezeichnung", Einzeilig), ("farbe", Form)]);
            // I0079: der Termin „Vertragstermin“ des Anlegens; Ändern arbeitet an ihm (Id 1 ist der erste des frischen Boards).
            yield return new(("POST", BeschreibungApi.Termineweg),
                () => (BeschreibungApi.Termineweg.Replace("{slug}", proben.Boardslug(), StringComparison.Ordinal),
                    """{"name":"Vertragstermin","datum":"2026-12-15","farbe":"red","linie":"gestrichelt","staerke":"dick"}"""),
                [("name", Einzeilig), ("datum", Form), ("farbe", Form), ("linie", Form), ("staerke", Form)]);
            yield return new(("PUT", BeschreibungApi.Termineinzelweg),
                () => (BeschreibungApi.Termineinzelweg.Replace("{slug}", proben.Boardslug(), StringComparison.Ordinal).Replace("{id}", "1", StringComparison.Ordinal),
                    """{"name":"Vertragstermin 2","datum":"2026-12-19","farbe":"blue","linie":"gepunktet","staerke":"duenn","version":1}"""),
                [("name", Einzeilig), ("datum", Form), ("farbe", Form), ("linie", Form), ("staerke", Form)]);
            yield return new(("POST", BeschreibungApi.Benutzerweg),
                () => (BeschreibungApi.Benutzerweg, """{"anmeldename":"beispiel","kuerzel":"bs","name":"Beispiel","passwort":"probe-passwort-42"}"""),
                [("anmeldename", Form), ("kuerzel", Form), ("name", Einzeilig), ("passwort", Geheim)]);
            yield return new(("PUT", RechteApi.Einzelroute), () => (RechteApi.Einzelweg(proben.Boardslug(), "bs"), RechteApi.Stufe("eingeladen")),
                [("stufe", Form)]);
            yield return new(("PATCH", Vorlieben.ThemaJeBenutzer.Pfad), () => (Vorlieben.ThemaJeBenutzer.Pfad, """{"thema":"dunkel"}"""), [("thema", Form)]);
            yield return new(("PUT", BenutzerverwaltungApi.Passwortweg("{kuerzel}")),
                () => (BenutzerverwaltungApi.Passwortweg("bs"), """{"neues":"neu-gesetztes-passwort-42"}"""), [("neues", Geheim)]);
            yield return new(("POST", BeschreibungApi.Personenweg),
                () => (BeschreibungApi.Personenweg, """{"kuerzel":"entw","name":"Entwickler","art":"agent"}"""),
                [("kuerzel", Form), ("name", Einzeilig), ("art", Form)]);
            // R00059: die Anmeldung braucht einen aktiven Menschen ohne Benutzer, den das Beispiel davor über den Personenweg anlegt.
            yield return new(("POST", AnmeldungApi.Route), () => (AnmeldungApi.Weg("mensch"), AnmeldungApi.Koerper("mensch1", "probe-passwort-42")),
                [("anmeldename", Form), ("passwort", Geheim)], Vorher: () => proben.LegeMenschAnAsync());
            yield return new(("PUT", ZustandApi.Route), () => (ZustandApi.Weg("entw"), ZustandApi.Koerper("stillgelegt")), [("zustand", Form)]);
            yield return new(("PUT", KuerzelApi.Wechselroute), () => (KuerzelApi.Wechselweg("entw"), KuerzelApi.Bestaetigt("entw2")),
                [("neu", Form)]);
            yield return new(("POST", BeschreibungApi.Aufgabenweg),
                () => (BeschreibungApi.Aufgabenweg, $$"""{"titel":"Probe","board":"{{proben.Boardslug()}}"}"""),
                [("titel", Einzeilig), ("board", Form), ("zustaendige", Form), ("zeitpunkt", Form), ("key", Einzeilig), ("klasse", Form), ("labels", Einzeilig), ("faellig", Form),
                    ("herkunft", Einzeilig)]);
            // I0098: die Aufgabe ohne Board kennt nur titel und zustaendige; jedes andere Feld weist der Weg als anfrage.ungueltig ab.
            yield return new(("POST", "/api/aufgaben/ohne-board"),
                () => ("/api/aufgaben/ohne-board", """{"titel":"Probe ohne Board"}"""),
                [("titel", Einzeilig), ("zustaendige", Form)]);
            // I0095: die Vorschau deutet den Text und legt nichts an; ein Zeilenumbruch oder Füllzeichen ist hier ein Befund im Bild (200), kein Statusfehler.
            yield return new(("POST", "/api/aufgaben/schnelleingabe"),
                () => ("/api/aufgaben/schnelleingabe", $$"""{"text":"Probe","board":"{{proben.Boardslug()}}"}"""),
                [("text", Mehrzeilig), ("board", Form)]);
            // I0096: die Liste legt in einem Zug an; Pflicht sind Board und Zeilen, ein Text je Zeile ist eine Zeile der Liste.
            yield return new(("POST", "/api/aufgaben/mehrere"),
                () => ("/api/aufgaben/mehrere", $$"""{"board":"{{proben.Boardslug()}}","aufgaben":["Probe"]}"""),
                [("board", Form), ("zustaendige", Form)]);
            yield return new(("PATCH", "/api/aufgaben/{guid}"),
                () => ("/api/aufgaben/" + Text(proben._antworten[("POST", BeschreibungApi.Aufgabenweg)], "id"), """{"beschreibung":"## Probe"}"""),
                [("beschreibung", Mehrzeilig), ("titel", Einzeilig), ("klasse", Form), ("labels", Einzeilig), ("faellig", Form)]);
            yield return new(("PATCH", "/api/aufgaben"),
                () => ("/api/aufgaben", "{\"aenderungen\":[{\"aufgabe\":\"" + Text(proben._antworten[("POST", BeschreibungApi.Aufgabenweg)], "id") + "\",\"titel\":\"Probe\"}]}"),
                []);
            yield return new(("PUT", FortschrittswegVorlage),
                () => ("/api/aufgaben/" + Text(proben._antworten[("POST", BeschreibungApi.Aufgabenweg)], "id") + "/fortschritt",
                    """{"kurzstatus":"Probe"}"""), [("kurzstatus", Einzeilig)]);
            yield return new(("POST", "/api/aufgaben/{guid}/kommentare"),
                () => ("/api/aufgaben/" + Text(proben._antworten[("POST", BeschreibungApi.Aufgabenweg)], "id") + "/kommentare", """{"text":"Probe"}"""),
                [("text", Mehrzeilig), ("zeitpunkt", Form)]);
            yield return new(("POST", "/api/aufgaben/{guid}/teilaufgaben"),
                () => ("/api/aufgaben/" + Text(proben._antworten[("POST", BeschreibungApi.Aufgabenweg)], "id") + "/teilaufgaben", """{"text":"Probe"}"""),
                [("id", Form), ("text", Einzeilig)]);
            yield return new(("PATCH", "/api/aufgaben/{guid}/teilaufgaben/{id}"),
                () => ("/api/aufgaben/" + Text(proben._antworten[("POST", BeschreibungApi.Aufgabenweg)], "id") + "/teilaufgaben/"
                    + Text(proben._antworten[("POST", "/api/aufgaben/{guid}/teilaufgaben")], "id"), """{"text":"Geänderte Probe"}"""),
                [("text", Einzeilig), ("nach", Form)]);
            // I0198: nach dem PATCH steht die Teilaufgabe in Stand 2; erst wird sie entfernt, dann aus der Historie wiederhergestellt.
            yield return new(("POST", "/api/aufgaben/{guid}/teilaufgaben/entfernen"),
                () => ("/api/aufgaben/" + Text(proben._antworten[("POST", BeschreibungApi.Aufgabenweg)], "id") + "/teilaufgaben/entfernen",
                    "{\"teilaufgaben\":[{\"id\":\"" + Text(proben._antworten[("POST", "/api/aufgaben/{guid}/teilaufgaben")], "id") + "\",\"version\":2}]}"),
                []);
            yield return new(("POST", "/api/aufgaben/{guid}/teilaufgaben/wiederherstellen"),
                () => ("/api/aufgaben/" + Text(proben._antworten[("POST", BeschreibungApi.Aufgabenweg)], "id") + "/teilaufgaben/wiederherstellen",
                    "{\"teilaufgaben\":[\"" + Text(proben._antworten[("POST", "/api/aufgaben/{guid}/teilaufgaben")], "id") + "\"]}"),
                [("teilaufgaben", Form)]);
            // I0229: nach dem Wiederherstellen steht die Teilaufgabe in Stand 3 (Entfernen bei 2, Wiederherstellen +1); das Ausgliedern ist der letzte Weg an ihr.
            yield return new(("POST", "/api/aufgaben/{guid}/teilaufgaben/{id}/ausgliedern"),
                () => ("/api/aufgaben/" + Text(proben._antworten[("POST", BeschreibungApi.Aufgabenweg)], "id") + "/teilaufgaben/"
                    + Text(proben._antworten[("POST", "/api/aufgaben/{guid}/teilaufgaben")], "id") + "/ausgliedern",
                    $$"""{"board":"{{proben.Boardslug()}}","version":3}"""),
                [("board", Form)]);
            yield return new(("POST", BeschreibungApi.Bewegungsroute), () => proben.Bewegung(), [("aufgabe", Form), ("zeitpunkt", Form)]);
            yield return new(("POST", "/api/boards/{slug}/ziehen"), () => ("/api/boards/" + proben.Boardslug() + "/ziehen", """{"von":"Zu erledigen"}"""), [("von", Form), ("nach", Form)]);
            yield return new(("POST", SignalApi.Pfad), () => (SignalApi.Pfad, """{"schluessel":"probe","bezeichnung":"Probe","farbe":"amber"}"""),
                [("schluessel", Form), ("bezeichnung", Einzeilig), ("farbe", Form)]);
            yield return new(("PUT", SignalApi.Einzelpfad), () => (SignalApi.Einzelweg("probe"), """{"bezeichnung":"Geänderte Probe","farbe":"blue"}"""),
                [("bezeichnung", Einzeilig), ("farbe", Form)]);
            yield return new(("POST", KlassenApi.Pfad),
                () => (KlassenApi.Pfad, """{"schluessel":"probe","bezeichnung":"Probe","farbe":"amber"}"""),
                [("schluessel", Form), ("bezeichnung", Einzeilig), ("farbe", Form)]);
            yield return new(("PUT", KlassenApi.Einzelroute),
                () => (KlassenApi.Pfad + "/probe", """{"bezeichnung":"Geänderte Probe","farbe":"blue"}"""),
                [("bezeichnung", Einzeilig), ("farbe", Form)]);
            yield return new(("POST", RemotesApi.Pfad), () => (RemotesApi.Pfad, """{"kuerzel":"probe","name":"Probe","basis":"ssh://probe/git/"}"""),
                [("kuerzel", Form), ("name", Einzeilig), ("basis", Form)]);
            yield return new(("PUT", RemotesApi.Pfad + "/{kuerzel}"),
                () => (RemotesApi.Einzelpfad("probe"), """{"kuerzel":"probe","name":"Geänderte Probe","basis":"ssh://probe/git2/"}"""),
                [("kuerzel", Form), ("name", Einzeilig), ("basis", Form)]);
            yield return new(("POST", "/api/anwendungen"), () => ("/api/anwendungen", """{"kuerzel":"probe","name":"Probe"}"""),
                [("kuerzel", Form), ("name", Einzeilig), ("repository", Einzeilig)]);
            yield return new(("PUT", "/api/anwendungen/{kuerzel}"), () => ("/api/anwendungen/probe", """{"name":"Geänderte Probe"}"""),
                [("name", Einzeilig), ("repository", Einzeilig)]);
            // R00138: der Verweis nennt die Anwendung „probe“, die der POST /api/anwendungen davor anlegt; sie heißt erst nach dem Kürzelwechsel anders.
            yield return new(("POST", "/api/aufgaben/{guid}/commits"),
                () => ("/api/aufgaben/" + Text(proben._antworten[("POST", BeschreibungApi.Aufgabenweg)], "id") + "/commits", """{"commits":["probe:3f2a9c1"]}"""),
                [("commits", Form)]);
            yield return new(("PUT", "/api/anwendungen/{kuerzel}/remotes"),
                () => ("/api/anwendungen/probe/remotes", """{"remotes":[{"remote":"probe","pfad":"a.git","klonenVon":true}]}"""), []);
            yield return new(("PUT", "/api/anwendungen/{kuerzel}/kuerzel"),
                () => ("/api/anwendungen/probe/kuerzel", """{"neu":"probe2","bestaetigt":true}"""), [("neu", Form)]);
            // I0082: das Feld des Boardwegs ist ein Wahrheitswert, das Beispiel in jedem Zustand gültig.
            yield return new(("PUT", BeschreibungApi.Transkriptweg),
                () => (BeschreibungApi.Transkriptweg.Replace("{slug}", proben.Boardslug(), StringComparison.Ordinal), """{"erfassen":false}"""), []);
            // R00098: ein Wahrheitswert ist kein Zeichenkettenfeld; das Beispiel nennt das einzige Pflichtfeld.
            yield return new(("PUT", TranskriptvorgabeApi.Pfad), () => (TranskriptvorgabeApi.Pfad, """{"erfassen":false}"""), []);
            // R00100: die Wege der Nummernkreise tragen je genau ein Formfeld; das Präfix des Beispiels besteht nach dem Anlegen, das Board ist das der Probe.
            yield return new(("POST", NummernkreiseApi.Pfad), () => (NummernkreiseApi.Pfad, """{"praefix":"PROBE"}"""), [("praefix", Form)]);
            yield return new(("PUT", NummernkreiseApi.Pfad + "/{praefix}"),
                () => (NummernkreiseApi.EinzelpfadVon("PROBE"), """{"praefix":"PROBE"}"""), [("praefix", Form)]);
            yield return new(("PUT", "/api/boards/{slug}/nummernkreis"),
                () => (NummernkreiseApi.ZuordnungspfadVon(proben.Boardslug()), """{"kreis":"PROBE"}"""), [("kreis", Form)]);
            yield return new(("PUT", BeschreibungApi.Passwortweg),
                () => (BeschreibungApi.Passwortweg, $$"""{"bisheriges":"{{passwort}}","neues":"neues-passwort-42"}"""),
                [("bisheriges", Geheim), ("neues", Geheim)]);
        }

        private BeschreibungApi Api => api;

        private async Task LegeMenschAnAsync()
        {
            var antwort = await SendeAsync("POST", BeschreibungApi.Personenweg, """{"kuerzel":"mensch","name":"Abgebildeter Mensch","art":"human"}""", false);
            Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        }

        private string Boardslug() => Text(_antworten[("POST", BeschreibungApi.Boardanlageweg)], "slug");

        private (string Pfad, string Inhalt) Bewegung()
        {
            var aufgabe = _antworten[("POST", BeschreibungApi.Aufgabenweg)];
            var id = Text(aufgabe, "id");
            var spalte = aufgabe.GetProperty("spalte").GetProperty("id").GetInt32();
            return (BeschreibungApi.Bewegungsweg(Boardslug()), $$"""{"aufgabe":"{{id}}","spalte":{{spalte}}}""");
        }
    }

    private sealed record Koerperbeispiel((string Methode, string Pfad) Weg, Func<(string Pfad, string Inhalt)> Inhalt,
        (string Feld, Feldart Art)[] Feldarten, bool Anonym = false, Func<Task>? Vorher = null);

    private sealed record Zeichenkettenfeld(string Name, bool IstListe);
}
