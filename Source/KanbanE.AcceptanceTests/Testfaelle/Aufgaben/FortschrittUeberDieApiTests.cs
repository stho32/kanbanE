using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

[TestFixture]
[Category("Akzeptanz")]
public sealed class FortschrittUeberDieApiTests
{
    [Test]
    public async Task Wenn_der_Agent_den_Fortschritt_meldet_wiederholt_ersetzt_und_entfernt_dann_bleibt_der_Aufgabenstand()
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        var agent = await welt.GegebenMiHatEinenKeyAsync();
        var mi = await welt.MiAsync();
        var vorher = await welt.BestandAsync();
        const string meldung = """{"prozent":75,"kurzstatus":"Teste Abschnitt 3"}""";

        var erster = await welt.WennFortschrittGesetztWirdAsync(welt.Rechnung, meldung, key: agent);
        var gesetzt = AufgabeLesen.DannLiefertDieAntwortFortschritt(erster);
        Assert.That(gesetzt.GetProperty("von").GetProperty("name").GetString(), Is.EqualTo("Mira Imhof"));
        Assert.That(gesetzt.GetProperty("prozent").GetInt32(), Is.EqualTo(75));
        Assert.That(gesetzt.GetProperty("kurzstatus").GetString(), Is.EqualTo("Teste Abschnitt 3"));
        await welt.DannTraegtDieAufgabeDenFortschrittAsync(mi, welt.Rechnung, gesetzt);
        await welt.DannTraegtDieKarteDenFortschrittAsync(mi, "entwicklung", welt.Rechnung, gesetzt);
        var wiederholung = await welt.WennFortschrittGesetztWirdAsync(welt.Rechnung, meldung, cookie: mi);
        Assert.That(AufgabeLesen.DannLiefertDieAntwortFortschritt(wiederholung).GetRawText(), Is.EqualTo(gesetzt.GetRawText()));
        var ersetzt = await welt.WennFortschrittGesetztWirdAsync(welt.Rechnung, """{"prozent":0}""", key: agent);
        var nullProzent = AufgabeLesen.DannLiefertDieAntwortFortschritt(ersetzt);
        Assert.That(nullProzent.GetProperty("prozent").GetInt32(), Is.Zero);
        Assert.That(nullProzent.GetProperty("kurzstatus").ValueKind, Is.EqualTo(JsonValueKind.Null));
        await welt.DannTraegtDieAufgabeDenFortschrittAsync(mi, welt.Rechnung, nullProzent);
        await welt.DannTraegtDieKarteDenFortschrittAsync(welt.Superadmin, "personal", welt.Rechnung, nullProzent);
        for (var versuch = 0; versuch < 2; versuch++)
        {
            var entfernt = await welt.WennFortschrittEntferntWirdAsync(welt.Rechnung, key: agent);
            Assert.That(entfernt.Status, Is.EqualTo(204));
            Assert.That(entfernt.Inhalt, Is.Empty);
            using var keinStand = JsonDocument.Parse("null");
            await welt.DannTraegtDieAufgabeDenFortschrittAsync(mi, welt.Rechnung, keinStand.RootElement);
            await welt.DannTraegtDieKarteDenFortschrittAsync(mi, "entwicklung", welt.Rechnung, keinStand.RootElement);
        }

        Assert.That(await welt.BestandAsync(), Is.EqualTo(vorher));
    }

    [Test]
    public async Task Wenn_die_vorhandenen_Boardrechte_und_die_Koerpergrenze_gelten_dann_ist_der_Zugang_mit_Key_und_Sitzung_gleich()
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await welt.MiAsync();
        var agent = await welt.GegebenMiHatEinenKeyAsync();
        var jb = await welt.JbAsync();
        const string meldung = """{"prozent":75}""";
        var unbekannt = Guid.NewGuid();

        AufgabeLesen.DannLiefertDieAntwortDenFortschrittsfehler(
            await welt.WennFortschrittGesetztWirdAsync(welt.Rechnung, meldung, cookie: jb), 403, "recht.fehlt");
        AufgabeLesen.DannLiefertDieAntwortDenFortschrittsfehler(
            await welt.WennFortschrittGesetztWirdAsync(welt.Rechnung, meldung, cookie: mi, inhaltstyp: "text/plain"), 415, "anfrage.kein-json");
        AufgabeLesen.DannLiefertDieAntwortDenFortschrittsfehler(
            await welt.WennFortschrittMitKennungUndHerkunftGesetztWirdAsync("abc", mi), 400, "aufgabe.ungueltig");
        AufgabeLesen.DannLiefertDieAntwortDenFortschrittsfehler(
            await welt.WennFortschrittMitKennungUndHerkunftGesetztWirdAsync(welt.Rechnung.ToString(), mi, herkunft: "https://fremd.invalid"),
            403, "herkunft.unzulaessig");
        AufgabeLesen.DannLiefertDieAntwortDenFortschrittsfehler(
            await welt.WennFortschrittMitKennungUndHerkunftGesetztWirdAsync(welt.Rechnung.ToString(), mi, abrufstelle: "cross-site"),
            403, "herkunft.unzulaessig");
        foreach (var (cookie, key) in new (string?, string?)[] { (mi, null), (null, agent) })
        {
            var fremd = await welt.WennFortschrittGesetztWirdAsync(welt.Gehalt, meldung, cookie, key);
            var fehlt = await welt.WennFortschrittGesetztWirdAsync(unbekannt, meldung, cookie, key);
            AufgabeLesen.DannLiefertDieAntwortDenFortschrittsfehler(fremd, 404, "aufgabe.nicht-gefunden");
            DannSindDieAntwortenGleich(fehlt, fremd);
            var entferneFremd = await welt.WennFortschrittEntferntWirdAsync(welt.Gehalt, cookie, key);
            var entferneFehlt = await welt.WennFortschrittEntferntWirdAsync(unbekannt, cookie, key);
            AufgabeLesen.DannLiefertDieAntwortDenFortschrittsfehler(entferneFremd, 404, "aufgabe.nicht-gefunden");
            DannSindDieAntwortenGleich(entferneFehlt, entferneFremd);
        }

        AufgabeLesen.DannLiefertDieAntwortDenFortschrittsfehler(
            await welt.WennFortschrittGesetztWirdAsync(welt.Rechnung, meldung), 401, "anmeldung.erforderlich");
        AufgabeLesen.DannLiefertDieAntwortDenFortschrittsfehler(
            await welt.WennFortschrittGesetztWirdAsync(welt.Rechnung, meldung.PadRight(4097), key: agent), 413, "anfrage.zu-gross");
        AufgabeLesen.DannLiefertDieAntwortDenFortschrittsfehler(
            await welt.WennFortschrittGesetztWirdAsync(welt.Rechnung, meldung.PadRight(1024 * 1024), key: agent, gestueckelt: true), 413, "anfrage.zu-gross");
        using var leer = JsonDocument.Parse("null");
        await welt.DannTraegtDieAufgabeDenFortschrittAsync(mi, welt.Rechnung, leer.RootElement);

        AufgabeLesen.DannLiefertDieAntwortFortschritt(await welt.WennFortschrittGesetztWirdAsync(welt.Rechnung, meldung, cookie: welt.Superadmin));
        AufgabeLesen.DannLiefertDieAntwortFortschritt(
            await welt.WennFortschrittGesetztWirdAsync(welt.Rechnung, meldung.PadRight(4096), key: agent));
    }

    [Test]
    public async Task Wenn_der_Agent_mehrfach_meldet_dann_bleibt_der_Kurzstatus_aus_Protokoll_und_Strom()
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        var mi = await welt.MiAsync();
        var agent = await welt.GegebenMiHatEinenKeyAsync();
        const string kurzstatus = "Zebrafink-4711";
        const string meldung = """{"prozent":75,"kurzstatus":"Zebrafink-4711"}""";

        await welt.LiesStromAsync(mi, "entwicklung", async entwicklung =>
        {
            await welt.LiesStromAsync(welt.Superadmin, "personal", async personal =>
            {
                AufgabeLesen.DannLiefertDieAntwortFortschritt(await welt.WennFortschrittGesetztWirdAsync(welt.Rechnung, meldung, key: agent));
                AufgabeLesen.DannLiefertDieAntwortFortschritt(await welt.WennFortschrittGesetztWirdAsync(welt.Rechnung, meldung, key: agent));
                AufgabeLesen.DannLiefertDieAntwortFortschritt(
                    await welt.WennFortschrittGesetztWirdAsync(welt.Rechnung, """{"prozent":0}""", key: agent));
                Assert.That((await welt.WennFortschrittEntferntWirdAsync(welt.Rechnung, key: agent)).Status, Is.EqualTo(204));
                Assert.That((await welt.WennFortschrittEntferntWirdAsync(welt.Rechnung, key: agent)).Status, Is.EqualTo(204));
                await welt.WennDerSuperadminDieFelderSetztAsync(welt.Rechnung, new { titel = "Kontrollrahmen" });
                await AufgabeLesen.DannMeldetDerStromDreiFortschritteAsync(entwicklung, welt.Rechnung, "entwicklung");
                await AufgabeLesen.DannMeldetDerStromDreiFortschritteAsync(personal, welt.Rechnung, "personal");
            });
        });

        welt.DannProtokolliertFortschrittNurKennungUndLaenge(kurzstatus, 14);
    }

    private static void DannSindDieAntwortenGleich(Treiber.Apiantwort unbekannt, Treiber.Apiantwort unsichtbar)
    {
        Assert.That(unbekannt.Status, Is.EqualTo(unsichtbar.Status));
        Assert.That(unbekannt.Koerperbytes.ToArray(), Is.EqualTo(unsichtbar.Koerperbytes.ToArray()));
        Assert.That(OhneDatum(unbekannt.Kopfzeilen), Is.EquivalentTo(OhneDatum(unsichtbar.Kopfzeilen)));
    }

    private static IEnumerable<string> OhneDatum(string[] koepfe) =>
        koepfe.Where(kopf => !kopf.StartsWith("date:", StringComparison.OrdinalIgnoreCase));

    [Test]
    public async Task Wenn_nur_gueltige_Staende_gemeldet_werden_dann_gelten_die_Grenzen_auch_ausserhalb_der_Grundebene()
    {
        await using var welt = await AufgabeLesen.GegebenDieTestweltAsync();
        var agent = await welt.GegebenMiHatEinenKeyAsync();
        var testwerte = new Dictionary<string, string>
        {
            ["""{"prozent":101}"""] = "fortschritt.prozent-ungueltig",
            ["""{"prozent":-1}"""] = "fortschritt.prozent-ungueltig",
            ["""{"prozent":75.5}"""] = "fortschritt.prozent-ungueltig",
            ["""{"prozent":"75"}"""] = "fortschritt.prozent-ungueltig",
            ["""{"prozent":true}"""] = "fortschritt.prozent-ungueltig",
            ["""{"kurzstatus":"a\nb"}"""] = "fortschritt.kurzstatus-ungueltig",
            ["""{"kurzstatus":"a\u202eb"}"""] = "fortschritt.kurzstatus-ungueltig",
            [JsonSerializer.Serialize(new { kurzstatus = new string('a', 121) })] = "fortschritt.kurzstatus-ungueltig",
            [JsonSerializer.Serialize(new { kurzstatus = Notenschluessel(121) })] = "fortschritt.kurzstatus-ungueltig",
            ["{}"] = "fortschritt.leer",
            ["""{"kurzstatus":"   "}"""] = "fortschritt.leer",
            ["""{"prozent":75,"farbe":1}"""] = "anfrage.ungueltig"
        };
        var vorher = await welt.WennFortschrittGesetztWirdAsync(welt.Rechnung, """{"prozent":75}""", key: agent);
        var stand = AufgabeLesen.DannLiefertDieAntwortFortschritt(vorher);
        var fachlicheAbfragenVorher = await welt.FachlicheAbfragenAsync();
        foreach (var (meldung, fehler) in testwerte)
        {
            var antwort = await welt.WennFortschrittGesetztWirdAsync(welt.Rechnung, meldung, key: agent);
            AufgabeLesen.DannLiefertDieAntwortDenFortschrittsfehler(antwort, 400, fehler);
        }

        Assert.That(await welt.FachlicheAbfragenAsync(), Is.EqualTo(fachlicheAbfragenVorher), "Formfehler vor jedem fachlichen Lesen");
        await welt.DannTraegtDieAufgabeDenFortschrittAsync(await welt.MiAsync(), welt.Rechnung, stand);
        foreach (var meldung in new[] { """{"prozent":0}""", """{"prozent":100}""",
            JsonSerializer.Serialize(new { kurzstatus = new string('a', 120) }), JsonSerializer.Serialize(new { kurzstatus = Notenschluessel(120) }) })
        {
            AufgabeLesen.DannLiefertDieAntwortFortschritt(await welt.WennFortschrittGesetztWirdAsync(welt.Rechnung, meldung, key: agent));
        }

        Assert.That(await welt.FachlicheAbfragenAsync(), Is.GreaterThan(fachlicheAbfragenVorher), "gültige Anfragen erreichen den fachlichen Zähler");
    }

    private static string Notenschluessel(int anzahl) => string.Concat(Enumerable.Repeat("\U0001D11E", anzahl));
}
