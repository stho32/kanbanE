using System.Text.Json;
using System.Text.RegularExpressions;
using KanbanE.AcceptanceTests.Testsprache.Agenten;
using KanbanE.AcceptanceTests.Testsprache.Keys;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Agenten;

// R00147 (I0046, ADR-0101 Festlegung 8 b): der Allquantor über die Routentabelle. Jeder Weg der Beschreibung mit Wirkung board, Mindeststufe administrator und schreibend ist ein Einstellungsweg;
// ein Agent bekommt an ihm genau die Antwort seiner Zugangsgrenze — 403 agent.einstellung-gesperrt (auch-key) oder 403 anmeldung.sitzung-erforderlich (sitzung) —, byte-gleich über
// sichtbares, unsichtbares und unbekanntes Board und über gültigen, kaputten und fehlenden Körper, und der Zustand bleibt. Ein neuer Einstellungsweg ist damit ohne weitere Zeile geprüft.
[TestFixture]
[Category("Akzeptanz")]
public sealed class AgentensperreAllquantorTests
{
    private const string Gesperrt = """{"fehler":"agent.einstellung-gesperrt"}""";
    private const string Sitzung = """{"fehler":"anmeldung.sitzung-erforderlich"}""";

    private sealed record Eintrag(string Methode, string Pfad, string Grenze, string Wirkung, string? Mindeststufe)
    {
        public string Name => $"{Methode} {Pfad}";
    }

    // Die feste Liste der 14 Wege, die der Key als eigene Person bedient (X00002: eine neue Zeile ist ein sichtbarer Diff; ein 15. Weg mit `.AuchMitKey()` bricht den Test, bis er hier steht).
    private static readonly System.Collections.Immutable.ImmutableArray<string> EinstellungsWege =
    [
        "POST /api/boards/{slug}/spalten", "PUT /api/boards/{slug}/spalten/{id}/name", "PUT /api/boards/{slug}/spalten/{id}/stelle", "PATCH /api/boards/{slug}/spalten/{id}/einstellungen", "DELETE /api/boards/{slug}/spalten/{id}",
        "POST /api/boards/{slug}/klassen", "PUT /api/boards/{slug}/klassen/{schluessel}", "DELETE /api/boards/{slug}/klassen/{schluessel}", "PUT /api/boards/{slug}/klassenquelle",
        "POST /api/boards/{slug}/termine", "PUT /api/boards/{slug}/termine/{id}", "DELETE /api/boards/{slug}/termine/{id}",
        "PUT /api/boards/{slug}/rechte/{kuerzel}", "DELETE /api/boards/{slug}/rechte/{kuerzel}"
    ];

    private static async Task<IReadOnlyList<Eintrag>> LiesAsync(AlsAgent fall)
    {
        var liste = await fall.Keys.RufeAsync("GET", "/api/endpunkte");
        Assert.That(liste.Status, Is.EqualTo(200), liste.Inhalt);
        using var dokument = JsonDocument.Parse(liste.Inhalt);
        var wege = new List<Eintrag>();
        foreach (var eintrag in dokument.RootElement.GetProperty("endpunkte").EnumerateArray())
        {
            var wirkung = eintrag.TryGetProperty("wirkung", out var w) ? w.GetString() : null;
            var stufe = eintrag.TryGetProperty("mindeststufe", out var s) ? s.GetString() : null;
            wege.Add(new Eintrag(eintrag.GetProperty("methode").GetString()!, eintrag.GetProperty("pfad").GetString()!, eintrag.GetProperty("zugangsgrenze").GetString()!,
                wirkung ?? "", stufe));
        }

        return wege;
    }

    private static string Beispiel(string muster, string slug) =>
        Regex.Replace(muster.Replace("{slug}", slug).Replace("{id}", "1").Replace("{kuerzel}", "jb").Replace("{schluessel}", "bug").Replace("{guid}", Guid.NewGuid().ToString())
            .Replace("{element}", "kd:probe"), @"\{[^}]+\}", "probe");

    private static string? Koerper(Eintrag weg, int variante)
    {
        if (weg.Methode == "DELETE" || weg.Methode == "GET")
        {
            return null;
        }

        return variante switch
        {
            0 => weg.Pfad.Contains("/rechte/", StringComparison.Ordinal) ? """{"stufe":"bearbeiten"}""" : weg.Pfad.Contains("/termine", StringComparison.Ordinal)
                ? """{"name":"Release","datum":"2026-12-15","farbe":"red","linie":"gestrichelt","staerke":"dick","version":1}"""
                : weg.Pfad.Contains("/klassen", StringComparison.Ordinal) ? """{"schluessel":"bug","bezeichnung":"Bug","farbe":"red","quelle":"eigene"}""" : """{"name":"Neu","index":0}""",
            1 => "kein json {{{",
            _ => ""
        };
    }

    [Test]
    public async Task Wenn_die_Einstellungswege_der_Beschreibung_gezaehlt_werden_dann_sind_es_genau_die_festen_und_nur_die_14_nehmen_den_Key_an()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var wege = await LiesAsync(fall);

        var einstellungen = wege.Where(weg => weg.Methode != "GET" && weg.Wirkung == "board" && weg.Mindeststufe == "administrator").ToList();
        var mitKey = einstellungen.Where(weg => weg.Grenze == "auch-key").Select(weg => weg.Name).ToList();

        Assert.That(mitKey, Is.EquivalentTo(EinstellungsWege), "genau die 14 geöffneten Wege nehmen den Key an");
        Assert.That(einstellungen, Has.Count.EqualTo(26), string.Join('\n', einstellungen.Select(weg => $"{weg.Name} {weg.Grenze}")));
        Assert.That(einstellungen.Where(weg => weg.Grenze != "auch-key" && weg.Grenze != "sitzung"), Is.Empty);
        // A2: an Wegen mit Wirkung board, Key-Zugang und Stufe bearbeiten gilt die Sperre nie (der Agent arbeitet an Karten).
        var arbeitswege = wege.Where(weg => weg.Methode != "GET" && weg.Wirkung == "board" && weg.Grenze == "auch-key" && weg.Mindeststufe == "bearbeiten").Select(weg => weg.Name);
        Assert.That(arbeitswege, Is.Not.Empty.And.Contain("PUT /api/boards/{slug}/info").And.Contain("POST /api/boards/{slug}/bewegen"), "die Arbeitswege der Agenten bleiben offen");
    }

    [Test]
    public async Task Wenn_ein_Agent_jeden_der_26_Einstellungswege_mit_jedem_Board_und_jedem_Koerper_ruft_dann_ist_die_Antwort_die_seiner_Zugangsgrenze_und_nichts_aendert_sich()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.Keys.SetzeStufeVonMiAufEntwicklungAsync(3);
        await AgentensperreTests.LegeArchiviertesBoardAnAsync(fall);
        var einstellungen = (await LiesAsync(fall)).Where(weg => weg.Methode != "GET" && weg.Wirkung == "board" && weg.Mindeststufe == "administrator").ToList();
        Assert.That(einstellungen, Has.Count.EqualTo(26), "Positivkontrolle: die Abtastung findet alle Einstellungswege");
        var vorher = await fall.Keys.ZustandAsync();

        foreach (var weg in einstellungen)
        {
            var erwartet = weg.Grenze == "auch-key" ? Gesperrt : Sitzung;
            for (var variante = 0; variante < 3; variante++)
            {
                var antworten = new List<(int, string)>();
                foreach (var slug in new[] { "entwicklung", "personal", "altsystem", "gibtesnicht" })
                {
                    var antwort = await fall.Keys.RufeAsync(weg.Methode, Beispiel(weg.Pfad, slug), fall.Factory, inhalt: Koerper(weg, variante), zusatzkoepfe: AlsAgent.Mit("entw"));
                    antworten.Add((antwort.Status, antwort.Inhalt));
                }

                Assert.That(antworten.Distinct().ToList(), Is.EqualTo(new[] { (403, erwartet) }), $"{weg.Name} Körper {variante}: Agent, byte-gleich über die Boards");
            }
        }

        Assert.That(await fall.Keys.ZustandAsync(), Is.EqualTo(vorher), "nichts hat sich geändert");
    }

    [Test]
    public async Task Wenn_ein_Key_als_eigene_Person_die_Sitzungswege_der_Einstellungen_ruft_dann_ist_es_403_sitzung_erforderlich_und_nichts_aendert_sich()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.Keys.SetzeStufeVonMiAufEntwicklungAsync(3);
        var einstellungen = (await LiesAsync(fall)).Where(weg => weg.Methode != "GET" && weg.Wirkung == "board" && weg.Mindeststufe == "administrator" && weg.Grenze == "sitzung").ToList();
        Assert.That(einstellungen, Has.Count.EqualTo(12), "Positivkontrolle: zwölf Sitzungswege");
        var vorher = await fall.Keys.ZustandAsync();

        foreach (var weg in einstellungen)
        {
            foreach (var kopf in new[] { Array.Empty<string>(), ["mi"] })
            {
                var antwort = await fall.Keys.RufeAsync(weg.Methode, Beispiel(weg.Pfad, "entwicklung"), fall.Factory, inhalt: Koerper(weg, 0), zusatzkoepfe: AlsAgent.Mit(kopf));
                Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((403, Sitzung)), $"{weg.Name} {string.Join(',', kopf)}");
            }
        }

        Assert.That(await fall.Keys.ZustandAsync(), Is.EqualTo(vorher));
    }
}
