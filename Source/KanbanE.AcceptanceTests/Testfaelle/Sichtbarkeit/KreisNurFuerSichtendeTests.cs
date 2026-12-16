using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Sichtbarkeit;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Sichtbarkeit;

// B1639 (R00158 US-1, Angriffsmatrix I0260 A1–A8, C1–C4, D1, D3–D5, K1–K4): wer das Board eines Kreises nicht sieht, bekommt die Nummer der Aufgabe nirgends — weder an der Aufgabe
// noch als Karte noch in der Liste noch in der Antwort eines Schreibwegs. API-Treiber gegen die echte Instanz, jeder Weg mit Sitzung und mit Key. Positivkontrolle ist mi, die
// „Personal“ sieht: ohne sie ist der Scan blind.
[TestFixture]
[Category("Akzeptanz")]
public class KreisNurFuerSichtendeTests
{
    private const string Urlaub = "zqx7personal#2";
    private const string Raum = "zqx7personal#3";
    private const string Ausgegliedert = "entwicklung#4";

    // Alle Karten der Spalten in der ersten Seite: sonst schnitte die Standardgröße die geteilten Aufgaben aus der Sicht.
    private const string Boardsicht = "/api/boards/entwicklung?kartenProSpalte=50";

    [Test]
    public async Task A1_A2_A3_K1_K3_Wenn_jb_die_geteilten_Aufgaben_ueber_die_Guid_liest_dann_fehlt_die_Nummer_auch_an_der_Quelle_und_alles_andere_gleicht_dem_was_mi_liest()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true, mitGeteiltenAufgaben: true);

        foreach (var name in new[] { Urlaub, Raum, Ausgegliedert })
        {
            var mi = await Kreisprobe.LiesAufgabeAsync(welt, name, Kreisprobe.Mi(welt));
            foreach (var ausweis in Kreisprobe.JbAusweise(welt))
            {
                var antwort = await Sichtbarkeitsprobe.RufeAsync(welt, $"/api/aufgaben/{welt.Aufgaben[name]}", ausweis);
                Assert.That(antwort.Status, Is.EqualTo(200), $"K3 {ausweis.Name} {name}: die Aufgabe selbst ist sichtbar: {antwort.Inhalt}");
                Assert.That(Markerscan.Funde(antwort, [Marker.Text]), Is.Empty, $"{ausweis.Name} {name}: nirgends steht zqx7personal");
                var jb = JsonDocument.Parse(antwort.Inhalt).RootElement;
                var erwartet = name == Ausgegliedert ? "entwicklung#4" : null;
                Assert.That(Kreisprobe.Anzeige(jb), Is.EqualTo(erwartet), $"{ausweis.Name} {name}: Nummer");
                foreach (var feld in new[] { "titel", "version", "beschreibung" })
                {
                    Assert.That(jb.GetProperty(feld).ToString(), Is.EqualTo(mi.GetProperty(feld).ToString()), $"K3 {ausweis.Name} {name}: {feld} wie bei mi");
                }
            }
        }
    }

    [Test]
    public async Task A3_K1_Wenn_jb_die_ausgegliederte_Aufgabe_liest_dann_nennt_die_Quelle_Titel_und_Id_ohne_Nummer_und_mi_liest_die_Nummer_der_Quelle()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true, mitGeteiltenAufgaben: true);
        var urlaub = welt.Aufgaben[Urlaub].ToString();

        var mi = (await Kreisprobe.LiesAufgabeAsync(welt, Ausgegliedert, Kreisprobe.Mi(welt))).GetProperty("ausgegliedertAus");
        Assert.That(Kreisprobe.Anzeige(mi), Is.EqualTo(Urlaub), "K1: mi liest die Nummer der Quelle");
        foreach (var ausweis in Kreisprobe.JbAusweise(welt))
        {
            var quelle = (await Kreisprobe.LiesAufgabeAsync(welt, Ausgegliedert, ausweis)).GetProperty("ausgegliedertAus");
            Assert.That(quelle.GetProperty("id").GetString(), Is.EqualTo(urlaub), $"{ausweis.Name}: die Quelle ist da, Id unverändert");
            Assert.That(quelle.GetProperty("titel").GetString(), Is.EqualTo("Urlaubsplan abstimmen"), $"{ausweis.Name}: Titel unverändert");
            Assert.That(Kreisprobe.Anzeige(quelle), Is.Null, $"{ausweis.Name}: die Nummer der Quelle fehlt");
        }
    }

    [Test]
    public async Task K2_K4_Wenn_jb_Aufgaben_mit_dem_Kreis_seines_Boards_oder_dem_globalen_Kreis_liest_dann_tragen_sie_ihre_Nummer_unveraendert()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true, mitGeteiltenAufgaben: true);

        foreach (var ausweis in Kreisprobe.JbAusweise(welt))
        {
            foreach (var (name, anzeige) in new[] { ("entwicklung#1", "entwicklung#1"), ("entwicklung#3", "entwicklung#3"), ("NUM#1", "NUM-1") })
            {
                var aufgabe = await Kreisprobe.LiesAufgabeAsync(welt, name, ausweis);
                Assert.That(Kreisprobe.Anzeige(aufgabe), Is.EqualTo(anzeige), $"{ausweis.Name} {name}");
            }
        }
    }

    [Test]
    public async Task A4_A8_Wenn_jb_die_Boardsicht_und_die_Karten_der_Spalte_liest_dann_antwortet_jeder_Weg_200_und_die_geteilten_Aufgaben_tragen_keine_Nummer_in_jeder_Seite()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true, mitGeteiltenAufgaben: true);
        var spalte = $"/api/boards/{Marker.Entwicklung}/spalten/{welt.Spalte}/karten";

        var miSicht = Kreisprobe.Nummern((await Sichtbarkeitsprobe.RufeAsync(welt, Boardsicht, Kreisprobe.Mi(welt))).Inhalt);
        Assert.That(miSicht[welt.Aufgaben[Urlaub]], Is.EqualTo(Urlaub), "K1: mi sieht die Nummer an der Karte");
        Assert.That(miSicht[welt.Aufgaben[Raum]], Is.EqualTo(Raum), "K1");
        foreach (var ausweis in Kreisprobe.JbAusweise(welt))
        {
            var sicht = await Sichtbarkeitsprobe.RufeAsync(welt, Boardsicht, ausweis);
            Assert.That(sicht.Status, Is.EqualTo(200), $"A8 {ausweis.Name}: die Boardsicht antwortet 200, nie 500: {sicht.Inhalt}");
            var antworten = new List<Apiantwort> { sicht };
            foreach (var limit in new[] { 1, 50 })
            {
                antworten.AddRange(await Kreisprobe.LiesSeitenAsync(welt, spalte, ausweis, limit));
            }

            var gesehen = new Dictionary<Guid, string?>();
            foreach (var antwort in antworten)
            {
                Assert.That(Markerscan.Funde(antwort, [Marker.Text]), Is.Empty, $"{ausweis.Name}: zqx7personal in einer Seite");
                foreach (var (guid, anzeige) in Kreisprobe.Nummern(antwort.Inhalt))
                {
                    Assert.That(gesehen.TryGetValue(guid, out var frueher) && frueher != anzeige, Is.False, $"{ausweis.Name}: dieselbe Karte trägt in jeder Seite dieselbe Nummer");
                    gesehen[guid] = anzeige;
                }
            }

            Assert.That(gesehen[welt.Aufgaben[Urlaub]], Is.Null, $"A4 {ausweis.Name}: {Urlaub} ohne Nummer");
            Assert.That(gesehen[welt.Aufgaben[Raum]], Is.Null, $"A4 {ausweis.Name}: {Raum} ohne Nummer");
            Assert.That(gesehen[welt.Aufgaben["entwicklung#1"]], Is.EqualTo("entwicklung#1"), $"K2 {ausweis.Name}");
        }
    }

    [Test]
    public async Task A5_A8_Wenn_jb_die_Aufgabenliste_mit_ihren_Filtern_und_Seiten_liest_dann_tragen_die_geteilten_Aufgaben_keine_Nummer_und_keine_Seite_nennt_den_Kreis()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true, mitGeteiltenAufgaben: true);
        string[] wege = ["/api/aufgaben", $"/api/aufgaben?board={Marker.Entwicklung}", "/api/aufgaben?klasse=none", "/api/aufgaben?zustaendige=mi", "/api/aufgaben?label=gemeinsam"];

        foreach (var weg in wege)
        {
            var mi = await Kreisprobe.LiesSeitenAsync(welt, weg, Kreisprobe.Mi(welt), 50);
            var miNummern = mi.SelectMany(seite => Kreisprobe.Nummern(seite.Inhalt)).ToDictionary(eintrag => eintrag.Key, eintrag => eintrag.Value);
            foreach (var ausweis in Kreisprobe.JbAusweise(welt))
            {
                foreach (var limit in new[] { 1, 50 })
                {
                    var seiten = await Kreisprobe.LiesSeitenAsync(welt, weg, ausweis, limit);
                    var gesehen = new Dictionary<Guid, string?>();
                    foreach (var seite in seiten)
                    {
                        Assert.That(Markerscan.Funde(seite, [Marker.Text]), Is.Empty, $"{weg} {ausweis.Name} limit {limit}: zqx7personal in einer Seite");
                        foreach (var (guid, anzeige) in Kreisprobe.Nummern(seite.Inhalt))
                        {
                            gesehen[guid] = anzeige;
                        }
                    }

                    foreach (var name in new[] { Urlaub, Raum })
                    {
                        var guid = welt.Aufgaben[name];
                        var beiMiDa = miNummern.TryGetValue(guid, out var beiMi);
                        Assert.That(gesehen.ContainsKey(guid), Is.EqualTo(beiMiDa), $"{weg} {ausweis.Name}: {name} steht in der Liste von jb genau dann, wenn sie bei mi steht");
                        if (beiMiDa)
                        {
                            Assert.That(beiMi, Is.EqualTo(name), $"K1 {weg}: mi liest die Nummer");
                        }

                        if (gesehen.TryGetValue(guid, out var beiJb))
                        {
                            Assert.That(beiJb, Is.Null, $"A5 {weg} {ausweis.Name} limit {limit}: {name} ohne Nummer");
                        }
                    }
                }
            }
        }

        var alle = await Kreisprobe.LiesSeitenAsync(welt, "/api/aufgaben", Kreisprobe.Mi(welt), 50);
        Assert.That(alle.SelectMany(seite => Kreisprobe.Nummern(seite.Inhalt)).Count(eintrag => eintrag.Value == Urlaub || eintrag.Value == Raum), Is.EqualTo(2),
            "Positivkontrolle: mi findet beide Aufgaben mit Nummer in der ungefilterten Liste");
    }

    [Test]
    public async Task A6_Wenn_jb_jeden_lesenden_Weg_der_Beschreibung_mit_den_geteilten_Aufgaben_als_Ziel_ruft_dann_steht_zqx7personal_in_keinem_Rumpf_und_keinem_Kopf_und_mi_findet_den_Marker()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true, mitGeteiltenAufgaben: true);
        var wege = (await Lesewege.LiesAsync(welt)).Where(weg => weg.Muster != "/api/ereignisse").ToList();
        var ziele = new List<Adressziel> { Adressziel.Entwicklung(welt) };
        foreach (var name in new[] { Urlaub, Raum, Ausgegliedert })
        {
            ziele.Add(Adressziel.Entwicklung(welt) with { Aufgabe = welt.Aufgaben[name].ToString() });
        }

        var befunde = new List<string>();
        var aufrufe = 0;
        var markerFuerMi = 0;
        foreach (var weg in wege)
        {
            foreach (var ziel in ziele)
            {
                var pfad = Lesewege.Pfad(weg, ziel);
                foreach (var ausweis in Kreisprobe.JbAusweise(welt).Where(ausweis => ausweis.Bearer is null || weg.NimmtKey))
                {
                    var antwort = await Sichtbarkeitsprobe.RufeAsync(welt, pfad, ausweis);
                    aufrufe++;
                    befunde.AddRange(Markerscan.Funde(antwort, Marker.Suchwerte).Select(fund => $"GET {pfad} {ausweis.Name} ({antwort.Status}): {fund}"));
                }

                var beiMi = await Sichtbarkeitsprobe.RufeAsync(welt, pfad, Kreisprobe.Mi(welt));
                if (Markerscan.Funde(beiMi, Marker.Suchwerte).Count > 0)
                {
                    markerFuerMi++;
                }
            }
        }

        TestContext.Out.WriteLine($"Markerscan: {wege.Count} lesende Wege, {ziele.Count} Ziele, {aufrufe} Aufrufe von jb; mi findet den Marker in {markerFuerMi} Aufrufen.");
        Assert.That(markerFuerMi, Is.GreaterThanOrEqualTo(8), "Positivkontrolle: der Scan ist nicht blind");
        Assert.That(befunde, Is.Empty, string.Join('\n', befunde));
    }

    [Test]
    public async Task C1_C4_Wenn_ae_die_geteilte_Aufgabe_ueber_jeden_Schreibweg_aendert_dann_antwortet_jeder_Weg_200_ohne_Nummer_und_mi_bekommt_dieselbe_Antwort_mit_Nummer()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true, mitGeteiltenAufgaben: true);
        await welt.ReicheAsync("POST", "/api/signale", new { schluessel = "probe", bezeichnung = "Probe", farbe = "amber" }, welt.Superadmin);
        var urlaub = welt.Aufgaben[Urlaub];
        var aufrufe = new (string Methode, string Pfad, object? Koerper)[]
        {
            ("PATCH", $"/api/aufgaben/{urlaub}", new { beschreibung = "## Neu" }),
            ("PUT", $"/api/aufgaben/{urlaub}/zustaendige/ae", null),
            ("PUT", $"/api/aufgaben/{urlaub}/herkunft/kd:abc", null),
            ("PUT", $"/api/aufgaben/{urlaub}/signale/probe", null),
            ("POST", $"/api/aufgaben/{urlaub}/commits", new { commits = new[] { "kd:3f2a9c1" } })
        };

        foreach (var (methode, pfad, koerper) in aufrufe)
        {
            string? text = null;
            if (koerper is not null)
            {
                text = Sichtbarkeitswelt.Koerper(koerper);
            }

            var beiAe = await welt.SendeAsync(methode, pfad, text, welt.AeSitzung);
            Assert.That(beiAe.Status, Is.InRange(200, 299), $"C {methode} {pfad} als ae: {beiAe.Inhalt}");
            Assert.That(Markerscan.Funde(beiAe, [Marker.Text]), Is.Empty, $"C {methode} {pfad}: zqx7personal in der Antwort an ae");
            Assert.That(Kreisprobe.Anzeige(JsonDocument.Parse(beiAe.Inhalt).RootElement), Is.Null, $"C {methode} {pfad}: ae bekommt die Aufgabe ohne Nummer");

            var beiMi = await welt.SendeAsync(methode, pfad, text, welt.Mi);
            Assert.That(beiMi.Status, Is.InRange(200, 299), $"C {methode} {pfad} als mi: {beiMi.Inhalt}");
            Assert.That(Kreisprobe.Anzeige(JsonDocument.Parse(beiMi.Inhalt).RootElement), Is.EqualTo(Urlaub), $"C {methode} {pfad}: mi bekommt dieselbe Antwort mit Nummer");
        }
    }

    [Test]
    public async Task D3_D4_D5_Wenn_Personal_archiviert_oder_geloescht_wird_dann_sieht_die_Nummer_nur_der_Superadmin_und_mi_nach_dem_Zurueckholen_wieder()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true, mitGeteiltenAufgaben: true);
        var urlaub = $"/api/aufgaben/{welt.Aufgaben[Urlaub]}";
        var liste = "/api/aufgaben?board=" + Marker.Entwicklung;

        await AssertNummernAsync(welt, urlaub, liste, mi: Urlaub, superadmin: Urlaub, "aktiv");

        await welt.ReicheAsync("PUT", $"/api/boards/{Marker.Slug}/archivierung", null);
        await AssertNummernAsync(welt, urlaub, liste, mi: null, superadmin: Urlaub, "archiviert: mi verliert die Nummer, der Superadmin behält sie (D3, D5)");

        await welt.ReicheAsync("DELETE", $"/api/boards/{Marker.Slug}/archivierung", null);
        await AssertNummernAsync(welt, urlaub, liste, mi: Urlaub, superadmin: Urlaub, "zurückgeholt: mi liest wieder die Nummer");

        var geloescht = await welt.SendeAsync("DELETE", $"/api/boards/{Marker.Slug}", null, welt.Mi);
        Assert.That(geloescht.Status, Is.EqualTo(200), geloescht.Inhalt);
        await AssertNummernAsync(welt, urlaub, liste, mi: null, superadmin: Urlaub, "gelöscht: der Superadmin sieht die Nummer weiter (D4, D5)");
    }

    [Test]
    public async Task D1_Wenn_mi_jb_das_Recht_auf_Personal_gibt_und_wieder_entzieht_dann_liest_jb_in_derselben_Sitzung_und_mit_demselben_Key_erst_die_Nummer_und_danach_nicht_mehr()
    {
        await using var welt = await Sichtbarkeitswelt.GegebenAsync(mitPersonal: true, mitGeteiltenAufgaben: true);
        var urlaub = $"/api/aufgaben/{welt.Aufgaben[Urlaub]}";

        Assert.That(await NummerFuerAsync(welt, urlaub, Kreisprobe.JbAusweise(welt)), Is.EqualTo(new string?[] { null, null }), "ohne Recht");
        await welt.ReicheAsync("PUT", $"/api/boards/{Marker.Slug}/rechte/jb", new { stufe = "eingeladen" });
        Assert.That(await NummerFuerAsync(welt, urlaub, Kreisprobe.JbAusweise(welt)), Is.EqualTo(new[] { Urlaub, Urlaub }), "eingeladen auf Personal: die Stufe reicht, Sitzung und Key");
        await welt.ReicheAsync("DELETE", $"/api/boards/{Marker.Slug}/rechte/jb", null);
        Assert.That(await NummerFuerAsync(welt, urlaub, Kreisprobe.JbAusweise(welt)), Is.EqualTo(new string?[] { null, null }), "Recht entzogen: dieselbe Sitzung und derselbe Key lesen neu");
    }

    private static async Task<string?[]> NummerFuerAsync(Sichtbarkeitswelt welt, string pfad, IReadOnlyList<Ausweis> ausweise)
    {
        var ergebnis = new List<string?>();
        foreach (var ausweis in ausweise)
        {
            var antwort = await Sichtbarkeitsprobe.RufeAsync(welt, pfad, ausweis);
            Assert.That(antwort.Status, Is.EqualTo(200), $"{ausweis.Name}: {antwort.Inhalt}");
            ergebnis.Add(Kreisprobe.Anzeige(JsonDocument.Parse(antwort.Inhalt).RootElement));
        }

        return [.. ergebnis];
    }

    private static async Task AssertNummernAsync(Sichtbarkeitswelt welt, string urlaub, string liste, string? mi, string? superadmin, string zustand)
    {
        foreach (var (ausweis, erwartet) in new[] { (Kreisprobe.Mi(welt), mi), (Kreisprobe.Superadmin(welt), superadmin) })
        {
            var guid = Guid.Parse(urlaub[(urlaub.LastIndexOf('/') + 1)..]);
            var gelesen = await Sichtbarkeitsprobe.RufeAsync(welt, urlaub, ausweis);
            Assert.That(gelesen.Status, Is.EqualTo(200), $"{zustand} {ausweis.Name}: {gelesen.Inhalt}");
            Assert.That(Kreisprobe.Anzeige(JsonDocument.Parse(gelesen.Inhalt).RootElement), Is.EqualTo(erwartet), $"{zustand} {ausweis.Name}: Aufgabe über die Guid");
            foreach (var seite in await Kreisprobe.LiesSeitenAsync(welt, liste, ausweis, 50))
            {
                Assert.That(Kreisprobe.Nummern(seite.Inhalt)[guid], Is.EqualTo(erwartet), $"{zustand} {ausweis.Name}: Aufgabenliste");
            }

            var sicht = await Sichtbarkeitsprobe.RufeAsync(welt, Boardsicht, ausweis);
            Assert.That(sicht.Status, Is.EqualTo(200), sicht.Inhalt);
            Assert.That(Kreisprobe.Nummern(sicht.Inhalt)[guid], Is.EqualTo(erwartet), $"{zustand} {ausweis.Name}: Boardsicht");
        }
    }
}
