using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

internal sealed partial class AufgabeLesen
{
    public Task<Apiantwort> WennFortschrittGesetztWirdAsync(Guid aufgabe, string meldung, string? cookie = null, string? key = null,
        bool gestueckelt = false, string inhaltstyp = "application/json") =>
        new FortschrittApi(_welt.Instanz).SetzeAsync(aufgabe, meldung, cookie, key, gestueckelt, inhaltstyp);

    public Task GegebenMiIstAufEntwicklungNurEingeladenAsync() =>
        Aufgabenbestand.SetzeStufeAsync(_welt.Testdatenbank, AufgabeAnlegen.Board, AnmeldenUndAbmelden.Mi, 1);

    public Task<Apiantwort> WennFortschrittEntferntWirdAsync(Guid aufgabe, string? cookie = null, string? key = null) =>
        new FortschrittApi(_welt.Instanz).EntferneAsync(aufgabe, cookie, key);

    public Task<Apiantwort> WennFortschrittMitKennungUndHerkunftGesetztWirdAsync(string aufgabe, string cookie,
        string? herkunft = null, string? abrufstelle = null) =>
        new FortschrittApi(_welt.Instanz).PruefeKennungUndHerkunftAsync(aufgabe, cookie, herkunft, abrufstelle);

    public async Task<Dictionary<Guid, int?>> GegebenFuenfzigKartenMitGemischtemFortschrittAsync()
    {
        var mi = await MiAsync();
        var karten = new Dictionary<Guid, int?> { [Login] = null };
        for (var index = 1; index < 50; index++)
        {
            var aufgabe = await LegeAnAsync(mi, $"Prüfkarte {index}", AufgabeAnlegen.Board, "In Arbeit");
            var hatProzent = index % 2 == 0;
            int? prozent = null;
            if (hatProzent)
            {
                prozent = index;
                DannLiefertDieAntwortFortschritt(await WennFortschrittGesetztWirdAsync(aufgabe,
                    JsonSerializer.Serialize(new { prozent }), cookie: mi));
            }

            karten.Add(aufgabe, prozent);
        }

        return karten;
    }

    public async Task DannTraegtDieAufgabeDenFortschrittAsync(string cookie, Guid aufgabe, JsonElement fortschritt)
    {
        var antwort = await WennGelesenWirdAsync(cookie, aufgabe.ToString());
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var bild = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(bild.RootElement.GetProperty("version").GetInt32(), Is.EqualTo(1));
        Assert.That(bild.RootElement.GetProperty("fortschritt").GetRawText(), Is.EqualTo(fortschritt.GetRawText()));
    }

    public async Task DannTraegtDieKarteDenFortschrittAsync(string cookie, string board, Guid aufgabe, JsonElement fortschritt)
    {
        var antwort = await new BoardApi(_welt.Instanz).LiesAsync(board, cookie);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var bild = JsonDocument.Parse(antwort.Inhalt);
        var spalte = bild.RootElement.GetProperty("spalten").EnumerateArray().Single(s =>
            s.GetProperty("karten").EnumerateArray().Any(k => k.GetProperty("aufgabe").GetGuid() == aufgabe));
        var karte = spalte.GetProperty("karten").EnumerateArray().Single(k => k.GetProperty("aufgabe").GetGuid() == aufgabe);
        DannTraegtKarteDenStand(karte.GetProperty("fortschritt"), fortschritt);

        var seite = await new BoardApi(_welt.Instanz).LiesSeiteAsync(board, spalte.GetProperty("id").GetInt32(), cookie);
        Assert.That(seite.Status, Is.EqualTo(200), seite.Inhalt);
        using var seitenbild = JsonDocument.Parse(seite.Inhalt);
        var seitenkarte = seitenbild.RootElement.GetProperty("karten").EnumerateArray().Single(k => k.GetProperty("aufgabe").GetGuid() == aufgabe);
        DannTraegtKarteDenStand(seitenkarte.GetProperty("fortschritt"), fortschritt);
    }

    private static void DannTraegtKarteDenStand(JsonElement karte, JsonElement fortschritt)
    {
        if (fortschritt.ValueKind == JsonValueKind.Null)
        {
            Assert.That(karte.ValueKind, Is.EqualTo(JsonValueKind.Null));
            return;
        }

        Assert.That(Felder(karte), Is.EqualTo(new[] { "gesetztAm", "kurzstatus", "prozent" }));
        foreach (var name in new[] { "gesetztAm", "kurzstatus", "prozent" })
        {
            Assert.That(karte.GetProperty(name).GetRawText(), Is.EqualTo(fortschritt.GetProperty(name).GetRawText()));
        }
    }

    public void DannProtokolliertFortschrittNurKennungUndLaenge(string kurzstatus, int laenge)
    {
        var protokoll = _welt.Konsolenprotokoll();
        Assert.That(protokoll.Select(zeile => zeile.Roh), Has.None.Contains(kurzstatus));
        var meldung = protokoll.Single(zeile => zeile.Ereignis == "aufgabe.fortschritt" && zeile.Text("ergebnis") == "gesetzt"
            && zeile.Zahl("prozent") == 75);
        Assert.That(meldung.Text("aufgabeid"), Is.EqualTo(Rechnung.ToString("D")));
        Assert.That(meldung.Zahl("kurzstatuslaenge"), Is.EqualTo(laenge));
    }

    public static async Task DannMeldetDerStromDreiFortschritteAsync(Func<Task<Stromrahmen?>> lies, Guid aufgabe, string board)
    {
        for (var index = 0; index < 3; index++)
        {
            var meldung = await lies();
            Assert.That(meldung?.Art, Is.EqualTo("aufgabe.fortschritt"));
            using var json = JsonDocument.Parse(meldung!.Daten);
            Assert.That(Felder(json.RootElement), Is.EqualTo(new[] { "art", "aufgabe", "board", "id", "zeit" }));
            Assert.That(json.RootElement.GetProperty("aufgabe").GetGuid(), Is.EqualTo(aufgabe));
            Assert.That(json.RootElement.GetProperty("board").GetString(), Is.EqualTo(board));
        }

        Assert.That((await lies())?.Art, Is.EqualTo("aufgabe.geaendert"), "Kontrollrahmen: keine weitere Fortschrittsmeldung");
    }

    public static JsonElement DannLiefertDieAntwortFortschritt(Apiantwort antwort)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        Assert.That(antwort.Kopfzeilen, Has.Some.StartWith("Content-Type: application/json").IgnoreCase);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(json.RootElement.EnumerateObject().Select(feld => feld.Name), Is.EqualTo(new[] { "fortschritt" }));
        return json.RootElement.GetProperty("fortschritt").Clone();
    }

    public static void DannLiefertDieAntwortDenFortschrittsfehler(Apiantwort antwort, int status, string fehler)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        Assert.That(antwort.Kopfzeilen, Has.Some.StartWith("Content-Type: application/json").IgnoreCase);
        Assert.That(antwort.Inhalt, Is.EqualTo($$"""{"fehler":"{{fehler}}"}"""));
    }
}
