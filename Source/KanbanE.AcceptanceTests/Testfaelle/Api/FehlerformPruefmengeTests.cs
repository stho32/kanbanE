using System.Collections.Immutable;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Api;
using KanbanE.AcceptanceTests.Testumgebung;

namespace KanbanE.AcceptanceTests.Testfaelle.Api;

// B1134 (R00112 K9): die Prüfmenge und ihre Provokationen sind reine Daten; das Programm läuft hier nicht.
[TestFixture]
[Category("I0034")]
public class FehlerformPruefmengeTests
{
    private const string Beschreibung = """
        {"paths":{
          "/api/aufgaben/{guid}":{"patch":{"requestBody":{"content":{"application/json":{"schema":{"$ref":"#/components/schemas/Aenderung"}}}}},"get":{}},
          "/api/boards":{"get":{"parameters":[{"in":"query","name":"q"},{"in":"query","name":"seite"}]},"post":{"requestBody":{"content":{"application/json":{"schema":{"$ref":"#/components/schemas/Anlage"}}}}}},
          "/api/boards/{slug}/spalten/{id}/karten":{"get":{"parameters":[{"in":"query","name":"limit"}]}},
          "/api/instanz":{"get":{}}
        },"components":{"schemas":{
          "Aenderung":{"properties":{"beschreibung":{"type":"string"},"version":{"type":"integer"}}},
          "Anlage":{"properties":{"titel":{"type":"string"},"archiviert":{"type":"boolean"}}}
        }}}
        """;

    private static readonly ImmutableArray<string> Zeilen =
    [
        Zeile("GET", "/api/instanz", "immer", "keine"),
        Zeile("GET", "/api/aufgaben/{guid}", "nein", "auch-key"),
        Zeile("PATCH", "/api/aufgaben/{guid}", "nein", "auch-key"),
        Zeile("GET", "/api/boards", "nein", "auch-key"),
        Zeile("POST", "/api/boards", "nein", "sitzung"),
        Zeile("GET", "/api/boards/{slug}/spalten/{id:int}/karten", "nein", "auch-key"),
        Zeile("*", "/api/{**rest}", "nein", "auch-key")
    ];

    [Test]
    public void Wenn_die_prueffmenge_gebildet_wird_dann_enthaelt_sie_jede_zeile_ausser_dem_fangweg_mit_koerper_und_abfragen()
    {
        var wege = LiesWege();

        Assert.That(wege.Select(weg => $"{weg.Methode} {weg.Muster}"), Is.EquivalentTo(new[]
        {
            "GET /api/instanz", "GET /api/aufgaben/{guid}", "PATCH /api/aufgaben/{guid}", "GET /api/boards", "POST /api/boards",
            "GET /api/boards/{slug}/spalten/{id}/karten"
        }));
        Assert.That(Fehlerweg.FehlendeWege(Wegzeilen(), wege), Is.Null);
        var anlage = wege.Single(weg => weg.Methode == "POST");
        Assert.That(anlage.Koerperfelder, Is.EqualTo(new[] { new Koerperfeld("titel", "string"), new Koerperfeld("archiviert", "boolean") }));
        Assert.That(wege.Single(weg => weg.Muster == "/api/boards" && weg.Methode == "GET").Abfragen, Is.EqualTo(new[] { "q", "seite" }));
        Assert.That(wege.Single(weg => weg.Methode == "PATCH").Parameternamen(), Is.EqualTo(new[] { "guid" }));
    }

    [Test]
    public void Wenn_ein_weg_in_der_prueffmenge_fehlt_dann_nennt_die_positivkontrolle_ihn()
    {
        var wege = LiesWege().Where(weg => !(weg.Methode == "POST" && weg.Muster == "/api/boards")).ToList();

        var befund = Fehlerweg.FehlendeWege(Wegzeilen(), wege);

        Assert.That(befund, Does.Contain("POST /api/boards"));
    }

    [Test]
    public void Wenn_proben_gebildet_werden_dann_hat_jeder_weg_pfad_koerper_abfrage_methode_anmeldung_und_key_proben()
    {
        var proben = Fehlerproben.Bilde(LiesWege());

        var patch = proben.Where(probe => probe.Weg.Methode == "PATCH").Select(probe => probe.Art).ToList();
        Assert.That(patch, Is.SupersetOf(new[]
        {
            "Pfadwert guid abc", "Pfadwert guid leer", "Pfadwert guid 300 Zeichen", "Pfadwert guid Nil-GUID", "Pfadwert guid %FF",
            "Körper []", "Körper Text", "Körper 123", "Körper null", "Körper {", "Körper leer", "Körper Feld beschreibung falscher Typ",
            "Körper Feld version falscher Typ", "Körper falscher Inhaltstyp", "Körper 16 KiB + 1", "Methode ohne Weg", "ohne Anmeldung"
        }));
        var karten = proben.Where(probe => probe.Weg.Muster.EndsWith("/karten", StringComparison.Ordinal)).Select(probe => probe.Art).ToList();
        Assert.That(karten, Is.SupersetOf(new[] { "Pfadwert slug abc", "Pfadwert id abc", "Abfrage limit doppelt", "Abfrage limit abc", "Methode ohne Weg", "ohne Anmeldung" }));
        var instanz = proben.Where(probe => probe.Weg.Muster == "/api/instanz").Select(probe => probe.Art).ToList();
        Assert.That(instanz, Does.Not.Contain("ohne Anmeldung"), "der anonyme Weg hat keine Anmeldung zu verlangen");
        Assert.That(proben.Where(probe => probe.Art == "Key an Sitzungsweg").Select(probe => $"{probe.Weg.Methode} {probe.Weg.Muster}"),
            Is.EqualTo(new[] { "POST /api/boards" }));
    }

    [Test]
    public void Wenn_proben_gebildet_werden_dann_traegt_jede_eine_eigene_marke_und_kein_ziel_hat_einen_platzhalter()
    {
        var proben = Fehlerproben.Bilde(LiesWege());

        Assert.That(proben.Select(probe => probe.Marke), Is.Unique);
        Assert.That(proben.Select(probe => probe.Marke.Length), Has.All.GreaterThanOrEqualTo(12));
        Assert.That(proben.Select(probe => probe.Ziel), Has.None.Contain("{"));
        var pfadwert = proben.Single(probe => probe.Weg.Methode == "PATCH" && probe.Art == "Pfadwert guid abc");
        Assert.That(pfadwert.Ziel, Is.EqualTo($"/api/aufgaben/{pfadwert.Marke}"));
        var lang = proben.Single(probe => probe.Weg.Methode == "PATCH" && probe.Art == "Pfadwert guid 300 Zeichen");
        Assert.That(lang.Ziel.Length, Is.EqualTo("/api/aufgaben/".Length + lang.Marke.Length + 300));
        var anderer = proben.Single(probe => probe.Weg.Muster.EndsWith("/karten", StringComparison.Ordinal) && probe.Art == "Pfadwert id abc");
        Assert.That(anderer.Ziel, Is.EqualTo($"/api/boards/nicht-da/spalten/{anderer.Marke}/karten"), "jeder andere Parameter ist ein Wert, den es nicht gibt");
    }

    [Test]
    public void Wenn_der_koerper_zu_gross_ist_dann_hat_er_genau_ein_byte_mehr_als_die_grenze()
    {
        var proben = Fehlerproben.Bilde(LiesWege());

        var gross = proben.Where(probe => probe.Art == "Körper 16 KiB + 1").ToList();

        Assert.That(gross, Is.Not.Empty);
        Assert.That(gross.Select(probe => probe.Rumpflaenge), Has.All.EqualTo(16 * 1024 + 1));
    }

    [Test]
    public void Wenn_proben_gebildet_werden_dann_bleibt_jede_ohne_nebenwirkung_ein_ungueltiges_oder_fehlendes_ziel()
    {
        var proben = Fehlerproben.Bilde(LiesWege());

        var ungueltigeKoerper = proben.Where(probe => probe.Art.StartsWith("Körper", StringComparison.Ordinal) && probe.Rumpf is not null).ToList();
        Assert.That(ungueltigeKoerper.Select(probe => probe.Rumpf), Has.None.EqualTo("{\"titel\":\"Probe\"}"));
        Assert.That(proben.Where(probe => probe.Ziel.Contains("entwicklung", StringComparison.Ordinal)), Is.Empty, "kein Ziel nennt ein echtes Board");
    }

    private static IReadOnlyList<Fehlerweg> LiesWege()
    {
        using var dokument = JsonDocument.Parse(Beschreibung);
        return Fehlerweg.Lies(Wegzeilen(), dokument.RootElement.Clone());
    }

    private static IReadOnlyList<Protokollzeile> Wegzeilen() => Zeilen.Select(zeile => Protokollzeile.Lies(zeile)!).ToList();

    private static string Zeile(string methode, string pfad, string anonym, string zugangsgrenze) =>
        JsonSerializer.Serialize(new { ereignis = "api.endpunkt", methode, pfad, anonym, zugangsgrenze, passwortpflicht = "gesperrt" });

    [Test]
    public void Wenn_die_marke_einer_probe_ohne_pfadwert_im_protokoll_steht_dann_meldet_die_pruefung_sie_und_den_pfadwert_nicht()
    {
        var proben = Fehlerproben.Bilde(LiesWege());
        var koerper = proben.First(probe => probe.Art.StartsWith("Körper", StringComparison.Ordinal));
        var pfad = proben.First(probe => probe.Art.StartsWith("Pfadwert", StringComparison.Ordinal));
        var antwort = new KanbanE.AcceptanceTests.Treiber.Rohantwort(400, [], []);
        var ergebnisse = new[] { new Fehlerform.Ergebnis(koerper, antwort, antwort), new Fehlerform.Ergebnis(pfad, antwort, antwort) };
        var zeilen = new[] { $"{{\"ereignis\":\"x\",\"pfad\":\"/api/{pfad.Marke}\"}}", "{\"ereignis\":\"y\"}" };

        Assert.That(Fehlerform.MarkenImProtokoll(ergebnisse, zeilen), Is.Empty, "Pfadwerte dürfen gekappt im Pfad stehen (Angriffsmatrix H2, Sollte)");
        Assert.That(Fehlerform.MarkenImProtokoll(ergebnisse, [.. zeilen, $"{{\"nachricht\":\"{koerper.Marke}\"}}"]), Has.Count.EqualTo(1));
    }
}
