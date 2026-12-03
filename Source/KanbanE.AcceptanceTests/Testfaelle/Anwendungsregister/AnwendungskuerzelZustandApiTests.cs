using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testfaelle.Anwendungsregister;

// Angriffsmatrix I0201 über das echte Programm, Testwelt der Matrix: Kontrollpaar K1–K4, Z1 (nur Zahlen), F1–F4 (nie wieder frei),
// R1–R3 (zwei Namensräume), H3/H4 (genau eine Änderung, Historie unverändert). Je Test steht der Zustand vorher/nachher als Zeichenvergleich.
[TestFixture, Category("Akzeptanz")]
public sealed class AnwendungskuerzelZustandApiTests
{
    private const string Vergeben = "anwendung.kuerzel-vergeben";

    [Test]
    public async Task K1_K2_K3_K4_Z1_H3_H4_Wenn_der_Superadmin_bestaetigt_dann_aendert_sich_genau_eine_Anwendung_und_ein_Registereintrag()
    {
        await using var welt = await AufgabeLesen.GegebenDieMatrixweltAsync();
        var kd = await welt.AnwendungIdVonAsync("kd");
        Assert.That(kd, Is.EqualTo(3), "die Testwelt lässt Id und Kürzel auseinanderfallen");
        var vorher = await welt.StandAsync();
        var registerVorher = await welt.RegisterzeilenAsync();
        var anwendungenVorher = await welt.AnwendungenAsync();

        var folgen = await welt.FolgenAsync(welt.Superadmin, "kd", "kx");

        Assert.That(folgen.Status, Is.EqualTo(200), folgen.Inhalt);
        using (var zahlen = JsonDocument.Parse(folgen.Inhalt))
        {
            var felder = zahlen.RootElement.EnumerateObject().ToDictionary(feld => feld.Name, feld => feld.Value.GetInt32());
            Assert.That(felder, Is.EquivalentTo(new Dictionary<string, int>
            {
                ["aufgabenMitHerkunft"] = 3, ["aufgabenMitErwaehnung"] = 3, ["infobereicheMitErwaehnung"] = 1
            }), "Z1/K1: genau die drei Zahlen, „Geheim“ zählt mit");
        }

        Assert.That(folgen.Inhalt, Does.Not.Contain("Login").And.Not.Contain("Geheim").And.Not.Contain("entwicklung").And.Not.Contain("personal"),
            "Z1: kein Titel, kein Board, keine Kennung");
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher), "K1: die Zählung ändert nichts");

        var wechsel = await welt.WechselAsync(welt.Superadmin, "kd", "kx");

        Assert.That(wechsel.Status, Is.EqualTo(200), wechsel.Inhalt);
        using (var anwendung = JsonDocument.Parse(wechsel.Inhalt))
        {
            Assert.That(anwendung.RootElement.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(new[] { "kuerzel", "name", "repository" }));
            Assert.That(anwendung.RootElement.GetProperty("kuerzel").GetString(), Is.EqualTo("kx"));
            Assert.That(anwendung.RootElement.GetProperty("name").GetString(), Is.EqualTo("kanbanD"));
            Assert.That(anwendung.RootElement.GetProperty("repository").GetString(), Is.EqualTo("ssh://host/kanbanD"));
        }

        await ErwarteGenauEineAnwendungGeaendertAsync(welt, vorher, registerVorher, kd);
        Assert.That((await welt.AnwendungenAsync()).Count, Is.EqualTo(anwendungenVorher.Count), "K2: Anzahl im Register der Liste unverändert");
        var agent = await welt.MiAsync();
        await ErwarteHerkunftNachDemWechselAsync(welt, agent);
        var registerNachNameAendern = await welt.RegisterzeilenAsync();
        var umbenannt = await welt.Anwendungen.AendereAsync(welt.Superadmin, new("kx", "kanbanD 2", "ssh://host/kanbanD"));
        Anwendungskuerzel_ErwarteOk(umbenannt);
        Assert.That(await welt.RegisterzeilenAsync(), Is.EqualTo(registerNachNameAendern), "K4: Name ändern lässt das Register unverändert");
    }

    [Test]
    public async Task F1_F2_F4_Wenn_ein_Kuerzel_abgeloest_ist_dann_bleibt_es_an_jedem_Eingang_vergeben_und_ohne_Folgen()
    {
        await using var welt = await AufgabeLesen.GegebenDieMatrixweltAsync();
        Assert.That((await welt.WechselAsync(welt.Superadmin, "kd", "kx")).Status, Is.EqualTo(200));
        Assert.That((await welt.WechselAsync(welt.Superadmin, "kx", "ky")).Status, Is.EqualTo(200));
        var vorher = await welt.StandAsync();

        var angelegt = await welt.Anwendungen.LegeAnAsync(welt.Superadmin, new("kd", "Wieder da", null));
        var gwNachKd = await welt.WechselAsync(welt.Superadmin, "gw", "kd");
        var folgenNachKd = await welt.FolgenAsync(welt.Superadmin, "gw", "kd");
        var zurueckAufKd = await welt.WechselAsync(welt.Superadmin, "ky", "kd");
        var zurueckAufKx = await welt.WechselAsync(welt.Superadmin, "ky", "kx");
        var folgenZurueck = await welt.FolgenAsync(welt.Superadmin, "ky", "kx");

        foreach (var antwort in new[] { angelegt, gwNachKd, folgenNachKd, zurueckAufKd, zurueckAufKx, folgenZurueck })
        {
            Assert.That((antwort.Status, antwort.Inhalt), Is.EqualTo((409, $"{{\"fehler\":\"{Vergeben}\"}}")));
        }

        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher), "nichts geschrieben, auch nicht für dieselbe Anwendung (F2)");
        var inGebrauch = await welt.Anwendungen.EntferneAsync(welt.Superadmin, "ky");
        Assert.That((inGebrauch.Status, JsonDocument.Parse(inGebrauch.Inhalt).RootElement.GetProperty("fehler").GetString()),
            Is.EqualTo((409, "anwendung.verwendet")), "F4: Entfernen mit Herkunft bleibt abgewiesen");
        Assert.That(await welt.StandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task F3_Wenn_eine_gewechselte_Anwendung_entfernt_wird_dann_gelingt_es_und_nur_das_aktuelle_Kuerzel_wird_frei()
    {
        await using var welt = await AufgabeLesen.GegebenDieMatrixweltAsync();
        var ursprung = await welt.AnwendungIdVonAsync("kd");
        Assert.That((await welt.WechselAsync(welt.Superadmin, "kd", "kx")).Status, Is.EqualTo(200));
        var herkuenfte = new[] { (welt.Login, "I0007"), (welt.Login, "I0008"), (welt.Suche, "I0009"), (welt.Gehalt, "I0050") };
        foreach (var (aufgabe, verweis) in herkuenfte)
        {
            var entfernt = await welt.WennHerkunftEntferntWirdAsync(welt.Superadmin, aufgabe, $"kx%3A{verweis}");
            Assert.That(entfernt.Status, Is.EqualTo(200), AufgabeLesen.Text(entfernt));
        }

        var entfernen = await welt.Anwendungen.EntferneAsync(welt.Superadmin, "kx");
        var kxNeu = await welt.Anwendungen.LegeAnAsync(welt.Superadmin, new("kx", "Neue Anwendung", null));
        var kdNeu = await welt.Anwendungen.LegeAnAsync(welt.Superadmin, new("kd", "Wieder da", null));

        Assert.That(entfernen.Status, Is.EqualTo(204), entfernen.Inhalt);
        Assert.That(kxNeu.Status, Is.EqualTo(201), kxNeu.Inhalt);
        Assert.That((kdNeu.Status, kdNeu.Inhalt), Is.EqualTo((409, $"{{\"fehler\":\"{Vergeben}\"}}")));
        var neuId = await welt.AnwendungIdVonAsync("kx");
        Assert.That(neuId, Is.Not.EqualTo(ursprung));
        Assert.That(await welt.RegisterzeilenAsync(), Is.EqualTo(new Registerzeile[]
        {
            new("5", 2, false), new("gw", 1, false), new("kd", ursprung, true), new("kdabcdef", 4, false), new("kx", neuId, false)
        }), "kd bleibt abgelöst an der alten Id, kx gehört der neuen Anwendung, die alte Id hat keine aktuelle Zeile mehr");

        var gwEntfernt = await welt.Anwendungen.EntferneAsync(welt.Superadmin, "gw");
        var gwNeu = await welt.Anwendungen.LegeAnAsync(welt.Superadmin, new("gw", "gitreviewA neu", null));
        Assert.That((gwEntfernt.Status, gwNeu.Status), Is.EqualTo((204, 201)), "Regression: ohne Wechsel wird das Kürzel beim Entfernen frei");
    }

    [Test]
    public async Task R1_R2_R3_Wenn_Anwendungs_und_Personenkuerzel_gleich_lauten_dann_aendert_jeder_Weg_nur_seinen_Namensraum()
    {
        await using var welt = await AufgabeLesen.GegebenDieMatrixweltAsync();
        var personenVorher = await Task.WhenAll(Anwendungsbestand.TabelleAsync(welt.Verbindung, "Kuerzelregister"),
            Anwendungsbestand.TabelleAsync(welt.Verbindung, "Person"));

        Assert.That((await welt.WechselAsync(welt.Superadmin, "kd", "kx")).Status, Is.EqualTo(200), "R1: Person kx existiert");
        var personenNachher = await Task.WhenAll(Anwendungsbestand.TabelleAsync(welt.Verbindung, "Kuerzelregister"),
            Anwendungsbestand.TabelleAsync(welt.Verbindung, "Person"));
        Assert.That(personenNachher, Is.EqualTo(personenVorher), "R1/R3: das Personenregister bleibt Zeichen für Zeichen gleich");

        Assert.That((await welt.WechselAsync(welt.Superadmin, "gw", "gw2")).Status, Is.EqualTo(200));
        Assert.That((await welt.LegePersonAnAsync("ab", "Agent ab")).Status, Is.EqualTo(201));
        Assert.That((await welt.PersonWechselAsync("ab", "gw")).Status, Is.EqualTo(200), "R2: das Anwendungsregister sperrt keine Personen");
        Assert.That((await welt.LegePersonAnAsync("pk", "Agent pk")).Status, Is.EqualTo(201));
        Assert.That((await welt.PersonWechselAsync("pk", "pko")).Status, Is.EqualTo(200));
        Assert.That((await welt.WechselAsync(welt.Superadmin, "5", "pk")).Status, Is.EqualTo(200), "R2: das Personenregister sperrt keine Anwendungen");

        Assert.That((await welt.WechselAsync(welt.Superadmin, "kx", "kq")).Status, Is.EqualTo(200));
        Assert.That(await Anwendungsbestand.TabelleAsync(welt.Verbindung, "Person"), Does.Contain("\"Kuerzel\":\"kx\""),
            "R3: der Anwendungsweg ändert nie die Person kx");

        var vorPersonenweg = await Task.WhenAll(Anwendungsbestand.TabelleAsync(welt.Verbindung, "Anwendung"),
            Anwendungsbestand.TabelleAsync(welt.Verbindung, "Anwendungskuerzelregister"));
        var personKd = await welt.PersonWechselAsync("kd", "kz");
        Assert.That(personKd.Status, Is.EqualTo(200), personKd.Inhalt);
        var nachPersonenweg = await Task.WhenAll(Anwendungsbestand.TabelleAsync(welt.Verbindung, "Anwendung"),
            Anwendungsbestand.TabelleAsync(welt.Verbindung, "Anwendungskuerzelregister"));
        Assert.That(nachPersonenweg, Is.EqualTo(vorPersonenweg), "R3: der Personenweg ändert nie eine Anwendung");
        Assert.That(await Anwendungsbestand.TabelleAsync(welt.Verbindung, "Person"), Does.Contain("\"Kuerzel\":\"kz\""));
    }

    private static async Task ErwarteGenauEineAnwendungGeaendertAsync(AufgabeLesen welt, IReadOnlyDictionary<string, string> vorher,
        IReadOnlyList<Registerzeile> registerVorher, int anwendungId)
    {
        var nachher = await welt.StandAsync();
        foreach (var tabelle in Anwendungsbestand.Historientabellen.Append("Kuerzelregister"))
        {
            Assert.That(nachher[tabelle], Is.EqualTo(vorher[tabelle]), $"H3/H4: {tabelle} bleibt Zeichen für Zeichen gleich");
        }

        var geaendert = GeaenderteZeilen(vorher["Anwendung"], nachher["Anwendung"]);
        Assert.That(geaendert.Select(zeile => zeile.Id), Is.EqualTo(new[] { anwendungId }), "H4: genau eine Zeile Anwendung");
        Assert.That(geaendert.Single().Spalten, Does.Contain("Kuerzel").And.Contain("GeaendertAm"));
        Assert.That(geaendert.Single().Spalten, Is.SubsetOf(new[] { "Kuerzel", "GeaendertAm", "GeaendertVonBenutzerId" }),
            "H4: Name und Repository-Text bleiben, nur Kürzel und Änderungsvermerk ändern sich");
        var register = await welt.RegisterzeilenAsync();
        Assert.That(register.Count, Is.EqualTo(registerVorher.Count + 1), "H4: ein neues Registerkürzel");
        Assert.That(register.Except(registerVorher), Is.EquivalentTo(new Registerzeile[] { new("kx", anwendungId, false), new("kd", anwendungId, true) }),
            "kd wird abgelöst, nicht gelöscht; kx ist das neue aktuelle Kürzel");
        Assert.That(registerVorher.Except(register), Is.EquivalentTo(new Registerzeile[] { new("kd", anwendungId, false) }));
    }

    private static async Task ErwarteHerkunftNachDemWechselAsync(AufgabeLesen welt, string agent)
    {
        var gesetzt = await welt.WennHerkunftGerufenWirdAsync("PUT", agent, AufgabeLesen.Herkunftsweg(welt.Login, "kx%3AI0008"));
        Assert.That(gesetzt.Status, Is.EqualTo(200), AufgabeLesen.Text(gesetzt));
        Assert.That(await welt.HerkunftDerAufgabeAsync(welt.Login), Is.EquivalentTo(new[] { "kx:I0007", "kx:I0008" }), "K3");
        var alt = await welt.WennHerkunftGerufenWirdAsync("PUT", agent, AufgabeLesen.Herkunftsweg(welt.Login, "kd%3AI0008"));
        AufgabeLesen.DannWurdeRohAbgewiesen(alt, 400, "herkunft.anwendung-unbekannt");
    }

    private static void Anwendungskuerzel_ErwarteOk(Apiantwort antwort) => Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);

    private sealed record GeaenderteZeile(int Id, string[] Spalten);

    private static IReadOnlyList<GeaenderteZeile> GeaenderteZeilen(string vorher, string nachher)
    {
        using var alt = JsonDocument.Parse(vorher);
        using var neu = JsonDocument.Parse(nachher);
        var altZeilen = alt.RootElement.EnumerateArray().ToDictionary(zeile => zeile.GetProperty("Id").GetInt32());
        var ergebnis = new List<GeaenderteZeile>();
        foreach (var zeile in neu.RootElement.EnumerateArray())
        {
            var id = zeile.GetProperty("Id").GetInt32();
            var spalten = zeile.EnumerateObject()
                .Where(feld => altZeilen[id].GetProperty(feld.Name).GetRawText() != feld.Value.GetRawText())
                .Select(feld => feld.Name).ToArray();
            if (spalten.Length > 0)
            {
                ergebnis.Add(new GeaenderteZeile(id, spalten));
            }
        }

        Assert.That(neu.RootElement.GetArrayLength(), Is.EqualTo(alt.RootElement.GetArrayLength()), "keine Anwendung kam hinzu oder fiel weg");
        return ergebnis;
    }
}
