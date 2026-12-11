using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Agenten;
using KanbanE.AcceptanceTests.Testsprache.Keys;

namespace KanbanE.AcceptanceTests.Testfaelle.Agenten;

// R00111 K12, K13 (I0032, F0066, B1123, B1124, B1127): Leser (hier der Superadmin, der alle Boards liest) sehen bei Kommentar, Fortschritt und Board-Info, über wessen Key gehandelt wurde — nur Kürzel und Name,
// nie den Anmeldenamen, und nur bei einer fremden Person.
[TestFixture]
[Category("Akzeptanz")]
public sealed class AlsAgentZeigenTests
{
    [Test]
    public async Task K12_Wenn_entw_ueber_den_Key_von_mi_schreibt_dann_nennen_Kommentar_Fortschritt_und_Info_entw_ueber_mi_und_nie_den_Anmeldenamen()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        await fall.BenenneAnmeldenamenVonMiUmAsync("stefan.h");
        var aufgabe = await fall.SchreibeAlsAgentAsync("entw");

        var leser = fall.Keys.Superadmin;
        var kommentare = await fall.Keys.RufeAsync("GET", $"/api/aufgaben/{aufgabe}/kommentare", cookie: leser);
        var lesen = await fall.Keys.RufeAsync("GET", $"/api/aufgaben/{aufgabe}", cookie: leser);
        var info = await fall.Keys.RufeAsync("GET", $"/api/boards/{fall.Keys.Entwicklung.Slug}/info", cookie: leser);

        Assert.That(new[] { kommentare.Status, lesen.Status, info.Status }, Is.All.EqualTo(200), kommentare.Inhalt + lesen.Inhalt + info.Inhalt);
        var eintrag = JsonDocument.Parse(kommentare.Inhalt).RootElement.GetProperty("kommentare").EnumerateArray().Single(k => k.GetProperty("text").GetString() == "Build grün");
        Assert.That(Kuerzel(eintrag.GetProperty("person")), Is.EqualTo("entw"));
        Assert.That(Kuerzel(eintrag.GetProperty("ueber")), Is.EqualTo("mi"));
        Assert.That(eintrag.GetProperty("ueber").GetProperty("name").GetString(), Is.Not.Empty);
        var fortschritt = JsonDocument.Parse(lesen.Inhalt).RootElement.GetProperty("fortschritt");
        Assert.That((Kuerzel(fortschritt.GetProperty("von")), Kuerzel(fortschritt.GetProperty("ueber"))), Is.EqualTo(("entw", "mi")));
        var infostand = JsonDocument.Parse(info.Inhalt).RootElement;
        Assert.That((Kuerzel(infostand.GetProperty("geaendertVon")), Kuerzel(infostand.GetProperty("ueber"))), Is.EqualTo(("entw", "mi")));
        foreach (var antwort in new[] { kommentare, lesen, info })
        {
            Assert.That(antwort.Inhalt, Does.Not.Contain("stefan.h"), "der Anmeldename von mi steht in keinem Feld (Matrix H1)");
        }
    }

    [Test]
    public async Task K13_Wenn_mi_ohne_Kopf_oder_mit_Sitzung_schreibt_dann_ist_ueber_null()
    {
        await using var fall = await AlsAgent.GegebenAsync();
        var angelegt = await fall.LegeAufgabeAnAsync("Freigabe");
        var aufgabe = JsonDocument.Parse(angelegt.Inhalt).RootElement.GetProperty("id").GetGuid();
        var mi = await fall.Keys.MiAsync();
        Assert.That((await fall.RufeAsync("POST", $"/api/aufgaben/{aufgabe}/kommentare", KeyAufrufe.Koerper(new { text = "ohne Kopf" }))).Status, Is.EqualTo(201));
        Assert.That((await fall.RufeAsync("POST", $"/api/aufgaben/{aufgabe}/kommentare", KeyAufrufe.Koerper(new { text = "eigenes Kürzel" }), "mi")).Status, Is.EqualTo(201));
        Assert.That((await fall.Keys.RufeAsync("POST", $"/api/aufgaben/{aufgabe}/kommentare", cookie: mi, inhalt: KeyAufrufe.Koerper(new { text = "Sitzung" }))).Status, Is.EqualTo(201));
        Assert.That((await fall.Keys.RufeAsync("PUT", $"/api/aufgaben/{aufgabe}/fortschritt", cookie: mi, inhalt: KeyAufrufe.Koerper(new { prozent = 10 }))).Status, Is.EqualTo(200));

        var leser = fall.Keys.Superadmin;
        var kommentare = await fall.Keys.RufeAsync("GET", $"/api/aufgaben/{aufgabe}/kommentare", cookie: leser);
        var lesen = await fall.Keys.RufeAsync("GET", $"/api/aufgaben/{aufgabe}", cookie: leser);

        var ueber = JsonDocument.Parse(kommentare.Inhalt).RootElement.GetProperty("kommentare").EnumerateArray().Select(eintrag => ArtVon(eintrag, "ueber")).ToList();
        Assert.That(ueber, Is.EqualTo(new[] { JsonValueKind.Null, JsonValueKind.Null, JsonValueKind.Null }), kommentare.Inhalt);
        Assert.That(ArtVon(JsonDocument.Parse(lesen.Inhalt).RootElement.GetProperty("fortschritt"), "ueber"), Is.EqualTo(JsonValueKind.Null), lesen.Inhalt);
    }

    private static JsonValueKind ArtVon(JsonElement element, string feld)
    {
        var hatFeld = element.TryGetProperty(feld, out var wert);
        if (!hatFeld)
        {
            return JsonValueKind.Undefined;
        }

        return wert.ValueKind;
    }

    private static string Kuerzel(JsonElement person) => person.GetProperty("kuerzel").GetString()!;
}
