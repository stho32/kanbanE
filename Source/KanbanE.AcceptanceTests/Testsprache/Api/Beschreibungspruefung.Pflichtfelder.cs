using System.Text.Json;
using System.Text.Json.Nodes;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Api;

internal sealed partial class Beschreibungspruefung
{
    public async Task PruefePflichtfelderAsync()
    {
        var dokument = await _api.DokumentAsync();
        await new Koerperproben(_api).PruefeAsync(dokument);
    }

    private sealed class Koerperproben(BeschreibungApi api)
    {
        private readonly Dictionary<(string Methode, string Pfad), JsonElement> _antworten = [];
        private string? _sitzung;

        public async Task PruefeAsync(JsonElement dokument)
        {
            var mitKoerper = OperationenAus(dokument)
                .Where(eintrag => eintrag.Value.TryGetProperty("requestBody", out _))
                .ToDictionary(eintrag => eintrag.Key, eintrag => eintrag.Value.GetProperty("requestBody"));
            var beispiele = Beispiele().ToArray();
            Assert.That(beispiele.Select(beispiel => beispiel.Weg), Is.EquivalentTo(mitKoerper.Keys),
                "Für jeden Weg mit Körper braucht die Pflichtfeldprobe genau einen Beispielkörper.");

            foreach (var beispiel in beispiele)
            {
                var pflichtfelder = Pflichtfelder(dokument, mitKoerper[beispiel.Weg]);
                var (pfad, vollstaendig) = beispiel.Inhalt();
                await PruefeBeispielAsync(beispiel.Weg.Methode, pfad, vollstaendig, pflichtfelder, beispiel.Anonym);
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

        private async Task PruefeBeispielAsync(string methode, string pfad, string vollstaendig, string[] pflichtfelder, bool anonym)
        {
            if (methode == "PATCH")
            {
                Assert.That(pflichtfelder, Is.Empty, $"{methode} {pfad}: eine Teiländerung hat keine Pflichtfelder");
                var leer = await SendeAsync(methode, pfad, "{}", anonym);
                Assert.That(leer.Status, Is.EqualTo(200), $"{methode} {pfad} mit {{}}: nichts genannt, nichts geändert");
                return;
            }

            Assert.That(pflichtfelder, Is.Not.Empty, $"{methode} {pfad}");
            var beispiel = JsonNode.Parse(vollstaendig)?.AsObject() ?? throw new InvalidOperationException("Beispielkörper fehlt.");
            Assert.That(pflichtfelder, Is.EquivalentTo(beispiel.Select(feld => feld.Key)), $"{methode} {pfad}: Pflichtfelder des Minimalbeispiels");
            foreach (var feld in pflichtfelder)
            {
                var gekuerzt = beispiel.DeepClone().AsObject();
                Assert.That(gekuerzt.Remove(feld), Is.True, $"{methode} {pfad}: Pflichtfeld '{feld}' fehlt im Beispiel.");
                var antwort = await SendeAsync(methode, pfad, gekuerzt.ToJsonString(), anonym);
                BeschreibungApi.PruefeUngueltig(antwort, $"{methode} {pfad} ohne '{feld}'");
            }
        }

        private Task<Apiantwort> SendeAsync(string methode, string pfad, string koerper, bool anonym)
        {
            if (anonym)
            {
                return api.SendeJsonAsync(methode, pfad, koerper);
            }

            return api.SendeJsonAsync(methode, pfad, koerper, _sitzung ?? throw new InvalidOperationException("Testsitzung fehlt."));
        }

        private IEnumerable<Koerperbeispiel> Beispiele()
        {
            const string einrichtung = BeschreibungApi.Einrichtungsweg;
            const string passwort = BeschreibungApi.SuperadminPasswort;
            yield return new(("POST", einrichtung), () => (einrichtung, $$"""{"passwort":"{{passwort}}"}"""), Anonym: true);
            yield return new(("POST", BeschreibungApi.Sitzungsweg),
                () => (BeschreibungApi.Sitzungsweg, $$"""{"anmeldename":"superadmin","passwort":"{{passwort}}"}"""), Anonym: true);
            yield return new(("POST", BeschreibungApi.Ablageweg),
                () => (BeschreibungApi.Ablageweg, JsonSerializer.Serialize(new { pfad = api.NeuerAblageordner() })));
            yield return new(("PUT", AblageApi.Pfad),
                () => (AblageApi.Pfad, JsonSerializer.Serialize(new { bisher = 1, pfad = api.NeuerAblageordner() })));
            yield return new(("POST", ApiKeyApi.Keys), () => (ApiKeyApi.Keys, """{"name":"Vertragsprobe"}"""));
            yield return new(("POST", BeschreibungApi.Boardanlageweg), () => (BeschreibungApi.Boardanlageweg, """{"titel":"Vertrag"}"""));
            yield return new(("PUT", BeschreibungApi.Infoweg),
                () => (BeschreibungApi.Infoweg.Replace("{slug}", Boardslug(), StringComparison.Ordinal), """{"text":"Probe"}"""));
            yield return new(("POST", BeschreibungApi.Benutzerweg),
                () => (BeschreibungApi.Benutzerweg, """{"anmeldename":"beispiel","kuerzel":"bs","name":"Beispiel","passwort":"probe-passwort-42"}"""));
            yield return new(("PUT", RechteApi.Einzelroute), () => (RechteApi.Einzelweg(Boardslug(), "bs"), RechteApi.Stufe("eingeladen")));
            yield return new(("PUT", BenutzerverwaltungApi.Passwortweg("{kuerzel}")),
                () => (BenutzerverwaltungApi.Passwortweg("bs"), """{"neues":"neu-gesetztes-passwort-42"}"""));
            yield return new(("POST", BeschreibungApi.Personenweg),
                () => (BeschreibungApi.Personenweg, """{"kuerzel":"entw","name":"Entwickler","art":"agent"}"""));
            yield return new(("POST", BeschreibungApi.Aufgabenweg), () => (BeschreibungApi.Aufgabenweg, $$"""{"titel":"Probe","board":"{{Boardslug()}}"}"""));
            yield return new(("PATCH", "/api/aufgaben/{guid}"),
                () => ("/api/aufgaben/" + Text(_antworten[("POST", BeschreibungApi.Aufgabenweg)], "id"), """{"beschreibung":"## Probe"}"""));
            yield return new(("POST", BeschreibungApi.Bewegungsroute), Bewegung);
            yield return new(("POST", SignalApi.Pfad), () => (SignalApi.Pfad, """{"schluessel":"probe","bezeichnung":"Probe","farbe":"amber"}"""));
            yield return new(("PUT", SignalApi.Einzelpfad), () => (SignalApi.Einzelweg("probe"), """{"bezeichnung":"Geänderte Probe","farbe":"blue"}"""));
            yield return new(("POST", KlassenApi.Pfad),
                () => (KlassenApi.Pfad, """{"schluessel":"probe","bezeichnung":"Probe","farbe":"amber"}"""));
            yield return new(("PUT", KlassenApi.Einzelroute),
                () => (KlassenApi.Pfad + "/probe", """{"bezeichnung":"Geänderte Probe","farbe":"blue"}"""));
            yield return new(("POST", "/api/anwendungen"), () => ("/api/anwendungen", """{"kuerzel":"probe","name":"Probe"}"""));
            yield return new(("PUT", "/api/anwendungen/{kuerzel}"), () => ("/api/anwendungen/probe", """{"name":"Geänderte Probe"}"""));
            yield return new(("PUT", BeschreibungApi.Passwortweg),
                () => (BeschreibungApi.Passwortweg, $$"""{"bisheriges":"{{passwort}}","neues":"neues-passwort-42"}"""));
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

    private sealed record Koerperbeispiel((string Methode, string Pfad) Weg, Func<(string Pfad, string Inhalt)> Inhalt, bool Anonym = false);
}
