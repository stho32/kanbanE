using KanbanE.BL.Aufgaben.Lesen;
using KanbanE.BL.Benutzer.Verzeichnis;
using KanbanE.BL.IntegrationTests.Testhilfen;

namespace KanbanE.BL.IntegrationTests.Aufgaben.Liste;

// B1466 (R00143, ADR-0097 Entscheidung 4; Angriffsmatrix I0035 C1, C2, C7): Kreis und Nummer lösen dieselbe Aufgabe auf wie die GUID; unbekannter Kreis, Nummer ohne Aufgabe und nicht
// sichtbare Aufgabe sind eine Antwort mit demselben Zähler (die Sichtbarkeit steht in der Auflösung, vor Kopf und Zuständigen).
[TestFixture]
public sealed class AufgabeUeberNummernadresseTests
{
    private Aufgabenlistenwelt _welt = null!;

    [SetUp]
    public async Task SetUp() => _welt = await Aufgabenlistenwelt.AnlegenAsync();

    [TearDown]
    public async Task TearDown() => await _welt.DisposeAsync();

    [Test]
    public async Task C6_Wenn_Kreis_und_Nummer_eine_sichtbare_Aufgabe_nennen_dann_liest_der_Weg_dieselbe_Aufgabe_wie_ueber_die_Guid()
    {
        var lesen = new AufgabeLesen(_welt.Verbindung, TimeProvider.System);

        var ueberNummer = await lesen.AusfuehrenAsync(_welt.Ei, "entwicklung", "1");
        var ueberGuid = await lesen.AusfuehrenAsync(_welt.Ei, _welt.AE.ToString("D"));

        Assert.That(ueberNummer, Is.TypeOf<Aufgabenleseergebnis.AufgabeGelesen>());
        var gelesen = ((Aufgabenleseergebnis.AufgabeGelesen)ueberNummer).Aufgabe;
        Assert.That(gelesen.Kopf.Kennung.Wert, Is.EqualTo(_welt.AE));
        Assert.That(gelesen.Kopf, Is.EqualTo(((Aufgabenleseergebnis.AufgabeGelesen)ueberGuid).Aufgabe.Kopf));
    }

    [Test]
    public async Task C2_Wenn_ein_globaler_Kreis_NUM_die_Aufgabe_fuehrt_dann_trifft_NUM_7_und_num_7_ist_unbekannt()
    {
        await Datenbank.FuehreAusAsync(_welt.Verbindung, $"""
            INSERT INTO dbo.Nummernkreis (Art, Kennung, Letzte) VALUES ('global', 'NUM', 7);
            UPDATE dbo.Aufgabe
               SET NummernkreisId = (SELECT Id FROM dbo.Nummernkreis WHERE Art = 'global' AND Kennung = 'NUM'), Nummer = 7
             WHERE Id = '{_welt.AE}';
            """);
        var lesen = new AufgabeLesen(_welt.Verbindung, TimeProvider.System);

        var gross = await lesen.AusfuehrenAsync(_welt.Ei, "NUM", "7");
        var klein = await lesen.AusfuehrenAsync(_welt.Ei, "num", "7");
        var alterKreis = await lesen.AusfuehrenAsync(_welt.Ei, "entwicklung", "1");

        Assert.That(gross, Is.TypeOf<Aufgabenleseergebnis.AufgabeGelesen>());
        Assert.That(klein, Is.TypeOf<Aufgabenleseergebnis.KeineSichtbareAufgabe>(), "num ist ein gültiger Slug, aber kein eigener Kreis");
        Assert.That(alterKreis, Is.TypeOf<Aufgabenleseergebnis.KeineSichtbareAufgabe>(), "die Aufgabe hat jetzt den globalen Kreis");
    }

    [Test]
    public async Task C1_Wenn_die_Form_falsch_ist_dann_ist_das_Ergebnis_UngueltigeAufgabenkennung_ohne_eine_Abfrage()
    {
        var lesen = new AufgabeLesen(_welt.Verbindung, TimeProvider.System);

        foreach (var (kreis, nummer) in new[] { ("Entwicklung", "1"), ("entwicklung", "0"), ("entwicklung", "01"), ("entwicklung", "9223372036854775808"), ("a_b", "1"), ("NUM", "+1") })
        {
            Assert.That(await lesen.AusfuehrenAsync(_welt.Sa, kreis, nummer), Is.EqualTo(new Aufgabenleseergebnis.UngueltigeAufgabenkennung()), $"{kreis}/{nummer}");
        }
    }

    // C7: kein 404-Fall verrät sich über Zähler: dieselbe Zahl Abfragen und gelieferter Zeilen für unbekannten Kreis, Nummer ohne Aufgabe, nicht sichtbare Aufgabe, nicht sichtbare verwaiste.
    [Test]
    public async Task C7_Wenn_die_Aufgabe_unbekannt_oder_unsichtbar_ist_dann_zaehlen_alle_Faelle_dieselben_Abfragen_und_Zeilen()
    {
        var lesen = new AufgabeLesen(_welt.Verbindung, TimeProvider.System);
        var faelle = new[]
        {
            ("unbekannter Kreis", "gibt-es-nicht", "1"),
            ("Nummer ohne Aufgabe", "entwicklung", "999999"),
            ("unsichtbare Aufgabe auf Personal", "personal", "1"),
            ("unsichtbare Aufgabe auf Gemeinsam", "gemeinsam", "1"),
            ("falsch geschriebener globaler Kreis", "NUM", "7"),
            ("Aufgabe nur auf archiviertem Board", "archiv", "1")
        };

        var masse = new List<(string Fall, Lesemass Mass)>();
        foreach (var (name, kreis, nummer) in faelle)
        {
            var ergebnis = await lesen.AusfuehrenAsync(_welt.Ei, kreis, nummer);
            Assert.That(ergebnis, Is.TypeOf<Aufgabenleseergebnis.KeineSichtbareAufgabe>(), name);
            masse.Add((name, ((Aufgabenleseergebnis.KeineSichtbareAufgabe)ergebnis).Lesemass));
        }

        Assert.That(masse.Select(eintrag => eintrag.Mass).Distinct().Count(), Is.EqualTo(1), string.Join("; ", masse.Select(eintrag => $"{eintrag.Fall}: {eintrag.Mass}")));
        Assert.That(masse[0].Mass.Abfragen, Is.EqualTo(1), "eine Abfrage: Auflösung samt Sichtbarkeit");
    }

    [Test]
    public async Task B5_Wenn_die_Aufgabe_verwaist_ist_dann_kennt_sie_der_Direktweg_nur_dem_Superadmin_ueber_ihren_Kreis()
    {
        await Datenbank.FuehreAusAsync(_welt.Verbindung, $"""
            UPDATE dbo.Aufgabe
               SET NummernkreisId = (SELECT Id FROM dbo.Nummernkreis WHERE Art = 'eigen' AND Kennung = 'entwicklung'), Nummer = 99
             WHERE Id = '{_welt.AV}';
            """);
        var lesen = new AufgabeLesen(_welt.Verbindung, TimeProvider.System);

        Assert.That(await lesen.AusfuehrenAsync(_welt.Sa, "entwicklung", "99"), Is.TypeOf<Aufgabenleseergebnis.AufgabeGelesen>());
        foreach (var benutzer in new[] { _welt.Ad, _welt.Ei, _welt.Ke, _welt.Fr })
        {
            Assert.That(await lesen.AusfuehrenAsync(benutzer, "entwicklung", "99"), Is.TypeOf<Aufgabenleseergebnis.KeineSichtbareAufgabe>());
        }
    }
}
