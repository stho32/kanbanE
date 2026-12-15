using System.Reflection;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Aufgaben;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;
using KanbanE.BL.Aufgaben.Aendern;

namespace KanbanE.AcceptanceTests.Testfaelle.Aufgaben;

// R00144 B1480 (Angriffsmatrix I0036 D8): ein Eintrag im Sammelweg ist wie der Aufruf am Einzelweg — gleicher Status, gleicher Code, gleicher Zustand, gleiche Historie.
// Die Abtastung ist eine Tabelle; ein neues Feld in `Aenderungsanfrage` ohne Zeile darin macht `Jedes_Feld_der_Anfrage_hat_eine_Zeile_der_Abtastung` rot.
[TestFixture]
[Category("Akzeptanz")]
public sealed class SammelnAequivalenzTests
{
    private static readonly string Lang = new('x', 201);

    // (Name, Felder wie im Einzelaufruf; der Sammelweg setzt `aufgabe` davor).
    public static IEnumerable<TestCaseData> Abtastung()
    {
        yield return Fall("titel neu", "\"titel\":\"Neu\"");
        yield return Fall("titel gleich", "\"titel\":\"Paar\"");
        yield return Fall("titel leer", "\"titel\":\"\"");
        yield return Fall("titel 201 Zeichen", $"\"titel\":\"{Lang}\"");
        yield return Fall("titel Zahl", "\"titel\":5");
        yield return Fall("titel null", "\"titel\":null");
        yield return Fall("beschreibung neu", "\"beschreibung\":\"Text\"");
        yield return Fall("beschreibung leer", "\"beschreibung\":\"\"");
        yield return Fall("beschreibung null", "\"beschreibung\":null");
        yield return Fall("beschreibung Zahl", "\"beschreibung\":5");
        yield return Fall("klasse gültig", "\"klasse\":\"bug\"");
        yield return Fall("klasse unbekannt", "\"klasse\":\"gibt-es-nicht\"");
        yield return Fall("klasse null", "\"klasse\":null");
        yield return Fall("klasse Zahl", "\"klasse\":5");
        yield return Fall("labels gültig", "\"labels\":[\"ui\",\"Team\"]");
        yield return Fall("labels leer", "\"labels\":[]");
        yield return Fall("labels 21", "\"labels\":[" + string.Join(',', Enumerable.Range(0, 21).Select(i => $"\"l{i}\"")) + "]");
        yield return Fall("labels Text", "\"labels\":\"ui\"");
        yield return Fall("labels null", "\"labels\":null");
        yield return Fall("faellig gültig", "\"faellig\":\"2026-12-24\"");
        yield return Fall("faellig null", "\"faellig\":null");
        yield return Fall("faellig unmöglich", "\"faellig\":\"2026-02-30\"");
        yield return Fall("faellig Wort", "\"faellig\":\"morgen\"");
        yield return Fall("version richtig", "\"version\":1,\"titel\":\"V\"");
        yield return Fall("version veraltet", "\"version\":7,\"titel\":\"V\"");
        yield return Fall("version null", "\"version\":null,\"titel\":\"V\"");
        yield return Fall("version null ohne Feld", "\"version\":null");
        yield return Fall("version 0", "\"version\":0,\"titel\":\"V\"");
        yield return Fall("version Text", "\"version\":\"1\",\"titel\":\"V\"");
        yield return Fall("version Bruch", "\"version\":1.5,\"titel\":\"V\"");
        yield return Fall("nur version", "\"version\":1");
        yield return Fall("unbekanntes Feld", "\"zustaendige\":\"x\"");
        yield return Fall("unbekanntes Feld und titel", "\"titel\":\"Neu\",\"nummer\":4");
        yield return Fall("titel doppelt", "\"titel\":\"a\",\"titel\":\"b\"");
        yield return Fall("alle Felder", "\"titel\":\"Alles\",\"beschreibung\":\"B\",\"klasse\":\"feature\",\"labels\":[\"a\"],\"faellig\":\"2026-12-24\",\"version\":1");
        yield return Fall("titel neu, faellig ungültig", "\"titel\":\"Neu\",\"faellig\":\"x\"");
        yield return Fall("jb ohne Recht", "\"titel\":\"Neu\"", akteur: "jb");
        yield return Fall("unbekannte Aufgabe", "\"titel\":\"Neu\"", unbekannt: true);
    }

    private static TestCaseData Fall(string name, string felder, string akteur = "mi", bool unbekannt = false) =>
        new TestCaseData(name, felder, akteur, unbekannt).SetName($"B1480_{name.Replace(' ', '_')}_Wenn_Einzel_und_Sammel_dasselbe_bekommen_dann_gleicher_Status_Code_Zustand_Historie");

    [TestCaseSource(nameof(Abtastung))]
    public async Task B1480_Wenn_derselbe_Eintrag_einzeln_und_gesammelt_kommt_dann_gleicher_Status_Code_Zustand_und_Historie(string name, string felder, string akteur, bool unbekannt)
    {
        await using var fall = await GegebenAsync();
        var mi = await fall.MiAsync();
        var cookie = akteur == "jb" ? await fall.JbAsync() : mi;
        var (einzeln, gesammelt) = (await LegeAnAsync(fall, mi), await LegeAnAsync(fall, mi));
        var zielEinzeln = unbekannt ? Guid.NewGuid() : einzeln;
        var zielGesammelt = unbekannt ? Guid.NewGuid() : gesammelt;

        var ersterWeg = await fall.WennGeaendertWirdAsync(cookie, zielEinzeln.ToString(), "{" + felder + "}");
        var zweiterWeg = await fall.WennSammelGesendetWirdAsync(cookie, AufgabeLesen.Sammelkoerper((zielGesammelt, felder)));

        Assert.That(zweiterWeg.Status, Is.EqualTo(ersterWeg.Status), $"{name}: Status; Einzel '{ersterWeg.Inhalt}' Sammel '{zweiterWeg.Inhalt}'");
        if (ersterWeg.Status == 200)
        {
            using var einzel = JsonDocument.Parse(ersterWeg.Inhalt);
            using var sammel = JsonDocument.Parse(zweiterWeg.Inhalt);
            Assert.That(sammel.RootElement.GetProperty("aufgaben")[0].GetProperty("version").GetInt32(), Is.EqualTo(einzel.RootElement.GetProperty("version").GetInt32()), $"{name}: Version");
        }
        else
        {
            Assert.That(OhneEintrag(zweiterWeg.Inhalt), Is.EqualTo(ersterWeg.Inhalt), $"{name}: derselbe Code, der Sammelweg trägt zusätzlich den Index 0");
            Assert.That(zweiterWeg.Inhalt, Does.EndWith(",\"eintrag\":0}"), $"{name}: Index des Eintrags");
        }

        if (!unbekannt)
        {
            Assert.That(await ZustandAsync(fall, gesammelt), Is.EqualTo(await ZustandAsync(fall, einzeln)), $"{name}: Zustand und Historie nach beiden Wegen");
        }
    }

    [Test]
    public void Jedes_Feld_der_Anfrage_hat_eine_Zeile_der_Abtastung()
    {
        var koerper = string.Concat(Abtastung().Select(fall => (string)fall.Arguments[1]!));
        var felder = typeof(Aenderungsanfrage).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(eigenschaft => eigenschaft.Name != "EqualityContract")
            .Select(eigenschaft => char.ToLowerInvariant(eigenschaft.Name[0]) + eigenschaft.Name[1..]);

        foreach (var feld in felder)
        {
            Assert.That(koerper, Does.Contain($"\"{feld}\":"), $"das Feld '{feld}' der Aenderungsanfrage hat keine Zeile der Abtastung in SammelnAequivalenzTests");
        }
    }

    [Test]
    public async Task B1480_Wenn_sechs_Aufgaben_einzeln_und_sechs_gesammelt_geaendert_werden_dann_ist_jedes_Paar_im_selben_Zustand()
    {
        await using var fall = await GegebenAsync();
        var mi = await fall.MiAsync();
        string[] aenderungen =
        [
            "\"titel\":\"Eins\"", "\"beschreibung\":\"Zwei\"", "\"klasse\":\"bug\",\"labels\":[\"a\",\"b\"]", "\"faellig\":\"2026-12-24\",\"titel\":\"Vier\"",
            "\"version\":1,\"titel\":\"Fünf\",\"beschreibung\":\"Text\"", "\"titel\":\"Paar\""
        ];
        var einzeln = new List<Guid>();
        var gesammelt = new List<Guid>();
        foreach (var _ in aenderungen)
        {
            einzeln.Add(await LegeAnAsync(fall, mi));
            gesammelt.Add(await LegeAnAsync(fall, mi));
        }

        for (var stelle = 0; stelle < aenderungen.Length; stelle++)
        {
            var antwort = await fall.WennGeaendertWirdAsync(mi, einzeln[stelle].ToString(), "{" + aenderungen[stelle] + "}");
            Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        }

        var sammel = await fall.WennSammelGesendetWirdAsync(mi, AufgabeLesen.Sammelkoerper(gesammelt.Select((kennung, stelle) => (kennung, aenderungen[stelle])).ToArray()));

        Assert.That(sammel.Status, Is.EqualTo(200), sammel.Inhalt);
        for (var stelle = 0; stelle < aenderungen.Length; stelle++)
        {
            Assert.That(await ZustandAsync(fall, gesammelt[stelle]), Is.EqualTo(await ZustandAsync(fall, einzeln[stelle])), $"Paar {stelle}: {aenderungen[stelle]}");
        }

        using var json = JsonDocument.Parse(sammel.Inhalt);
        Assert.That(json.RootElement.GetProperty("aufgaben").EnumerateArray().Select(zeile => zeile.GetProperty("aufgabe").GetString()), Is.EqualTo(gesammelt.Select(kennung => kennung.ToString())),
            "in der Reihenfolge der Anfrage");
    }

    private static string OhneEintrag(string inhalt) => inhalt.Replace(",\"eintrag\":0}", "}", StringComparison.Ordinal);

    private static async Task<Guid> LegeAnAsync(AufgabeLesen fall, string cookie)
    {
        var antwort = await fall.WennAngelegtWirdAsync(cookie, "Paar", "entwicklung", await fall.SpalteAsync("entwicklung", "Zu erledigen"));
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        return JsonDocument.Parse(antwort.Inhalt).RootElement.GetProperty("id").GetGuid();
    }

    private static async Task<string> ZustandAsync(AufgabeLesen fall, Guid aufgabe) =>
        string.Join('#', await fall.FelderbestandVonAsync(aufgabe), await fall.FelderhistorieVonAsync(aufgabe), await fall.BestandVonAsync(aufgabe), await fall.HistorieVonAsync(aufgabe));

    private static async Task<AufgabeLesen> GegebenAsync()
    {
        var fall = await AufgabeLesen.GegebenDieTestweltAsync();
        try
        {
            await fall.GegebenDieVorgabeBugUndFeatureAsync();
            return fall;
        }
        catch
        {
            await fall.DisposeAsync();
            throw;
        }
    }
}
