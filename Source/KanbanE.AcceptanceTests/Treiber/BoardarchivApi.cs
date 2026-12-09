using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;
using KanbanE.AcceptanceTests.Testumgebung;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class BoardarchivApi(Testinstanz instanz, string mira)
{
    private static IEnumerable<string> Rumpftypen() => ["text/plain", "application/json"];
    private readonly BoardApi _boards = new(instanz);

    public async Task MerkeBenutzungAsync(string slug)
    {
        var antwort = await _boards.MerkeAsync(slug, mira);
        Assert.That(antwort.Status, Is.EqualTo(204), antwort.Inhalt);
    }

    public async Task<string> ArchiviereAsync(string slug, string titel)
    {
        using var archivmarke = await AendereAsync(HttpMethod.Put, slug, titel);
        Assert.That(archivmarke.RootElement.GetProperty("archiviertAm").TryGetDateTimeOffset(out _), Is.True);
        return archivmarke.RootElement.GetRawText();
    }

    public async Task HoleZurueckAsync(string slug, string titel)
    {
        using var board = await AendereAsync(HttpMethod.Delete, slug, titel);
        Assert.That(board.RootElement.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(new[] { "slug", "titel" }));
    }

    public async Task PruefeBoardVerborgenAsync(string slug, string titel)
    {
        var unbekannt = await _boards.LiesAsync("gibt-es-nicht", mira);
        var archiviert = await _boards.LiesAsync(slug, mira);
        BoardApi.PruefeTitelabweisung(unbekannt, 404, "board.nicht-gefunden");
        BoardApi.PruefeTitelabweisung(archiviert, 404, "board.nicht-gefunden");
        Assert.That(archiviert.Inhalt, Is.EqualTo(unbekannt.Inhalt));
        await PruefeAuswahlAsync(slug, titel, false);
    }

    public async Task PruefeArchiveintragAsync(string slug, string titel, int karten)
    {
        using var archiv = await LiesArchivAsync();
        var zeile = archiv.RootElement.GetProperty("boards").EnumerateArray().Single();
        PruefeBoarddaten(zeile, slug, titel);
        Assert.That(zeile.GetProperty("karten").GetInt32(), Is.EqualTo(karten));
        Assert.That(zeile.GetProperty("archiviertVon").GetProperty("kuerzel").GetString(), Is.EqualTo("mi"));
    }

    public async Task PruefeArchivzeileAsync(string cookie, string slug, string titel, int karten, DateTimeOffset fruehestens, DateTimeOffset spaetestens)
    {
        using var archiv = LeseJson(await instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/archivierte-boards", Cookie: cookie)), 200);
        var zeile = archiv.RootElement.GetProperty("boards").EnumerateArray().Single();
        PruefeBoarddaten(zeile, slug, titel);
        Assert.That(zeile.GetProperty("karten").GetInt32(), Is.EqualTo(karten));
        Assert.That(zeile.GetProperty("archiviertVon").EnumerateObject().ToDictionary(feld => feld.Name, feld => feld.Value.GetString()),
            Is.EqualTo(new Dictionary<string, string?> { ["kuerzel"] = "mi", ["name"] = "Mira Imhof" }));
        var archiviertAm = zeile.GetProperty("archiviertAm").GetDateTimeOffset();
        Assert.That(archiviertAm, Is.InRange(fruehestens, spaetestens));
    }

    // Die Boardliste und die Suche nennen ein archiviertes Board nie, auch nicht dem, der es archivieren darf; `archivierte` ist nur eine Zahl.
    public async Task PruefeBoardlisteOhneArchivAsync(string cookie, string slug, string titel, int archivierte)
    {
        var auswahl = await _boards.LiesAuswahlAsync(cookie, "?sortierung=zuletzt");
        using var liste = LeseJson(auswahl, 200);
        Assert.That(liste.RootElement.GetProperty("archivierte").GetInt32(), Is.EqualTo(archivierte));
        var suche = await _boards.SucheAsync("alt", cookie);
        using var treffer = LeseJson(suche, 200);
        foreach (var (antwort, dokument) in new[] { (auswahl, liste), (suche, treffer) })
        {
            Assert.That(HatEintrag(dokument, slug), Is.False);
            Assert.That(antwort.Inhalt, Does.Not.Contain(titel).IgnoreCase.And.Not.Contain(slug).IgnoreCase);
        }
    }

    public async Task PruefeAktivesBoardAsync(string slug, string titel, int karten)
    {
        using var board = LeseJson(await _boards.LiesAsync(slug, mira), 200);
        PruefeBoarddaten(board.RootElement, slug, titel);
        var kartenzahl = board.RootElement.GetProperty("spalten").EnumerateArray().Sum(spalte => spalte.GetProperty("karten").GetArrayLength());
        Assert.That(kartenzahl, Is.EqualTo(karten));
        await PruefeAuswahlAsync(slug, titel, true);
    }

    public async Task PruefeNaechsteAufgabennummerAsync(string slug, string nummer)
    {
        using var archiv = await LiesArchivAsync();
        Assert.That(archiv.RootElement.GetProperty("boards").GetArrayLength(), Is.Zero);
        var aufgaben = new AufgabeApi(instanz);
        using var aufgabe = LeseJson(await aufgaben.LegeAnAsync(mira, "Neue Karte", slug, []), 201);
        Assert.That(aufgabe.RootElement.GetProperty("nummer").GetProperty("anzeige").GetString(), Is.EqualTo(nummer));
    }

    public async Task PruefeSitzungErforderlichAsync(string slug, string key)
    {
        var wege = new[]
        {
            new Apianfrage(HttpMethod.Put, Archivierungsweg(slug)),
            new Apianfrage(HttpMethod.Delete, Archivierungsweg(slug)),
            new Apianfrage(HttpMethod.Get, "/api/archivierte-boards")
        };
        foreach (var weg in wege)
        {
            BoardApi.PruefeTitelabweisung(await instanz.SendeAsync(weg), 401, "anmeldung.erforderlich");
            BoardApi.PruefeTitelabweisung(await instanz.SendeAsync(weg with { Autorisierung = key }), 403, "anmeldung.sitzung-erforderlich");
            var mitCookie = weg with { Cookie = mira, Autorisierung = key };
            BoardApi.PruefeTitelabweisung(await instanz.SendeAsync(mitCookie), 403, "anmeldung.sitzung-erforderlich");
        }
    }

    public async Task PruefeArchivOhneEintragAsync(string cookie)
    {
        using var archiv = LeseJson(await instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/archivierte-boards", Cookie: cookie)), 200);
        Assert.That(archiv.RootElement.GetProperty("boards").GetArrayLength(), Is.Zero);
    }

    public async Task PruefeSchreibwegeHabenKeinenKoerperAsync(string slug)
    {
        var archiviert = await instanz.SendeNurKopfAsync(Archivierungsweg(slug), mira, 64 * 1024, "PUT");
        Assert.That(archiviert, Does.StartWith("HTTP/1.1 200 "));
        await PruefeBoardVerborgenAsync(slug, "Entwicklung");
        var zurueckgeholt = await instanz.SendeNurKopfAsync(Archivierungsweg(slug), mira, 64 * 1024, "DELETE");
        Assert.That(zurueckgeholt, Does.StartWith("HTTP/1.1 200 "));
        await PruefeAktivesBoardAsync(slug, "Entwicklung", 0);
    }

    public async Task<Guid[]> LegeDreiKartenAnAsync(string slug, string zweitesBoard, string verbindung)
    {
        var aufgaben = new AufgabeApi(instanz);
        Guid[] karten =
        [
            await LegeKarteAnAsync(aufgaben, "Karte 1", slug),
            await LegeKarteAnAsync(aufgaben, "Karte 2", slug),
            await LegeKarteAnAsync(aufgaben, "Karte 3", slug)
        ];
        await Zweitplatz.PlatziereAuchAsync(verbindung, karten[1], zweitesBoard, "Zu erledigen");
        return karten;
    }

    // Spalten und Karten des Boards, wie `mi` sie liest: vorher/nachher verglichen, ob das Zurückholen alles an seinem Platz lässt.
    public async Task<string> LiesBoardstandAsync(string slug)
    {
        var antwort = await _boards.LiesAsync(slug, mira);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        return antwort.Inhalt;
    }

    public async Task<BoardarchivSichtprobe.Archivkarten> LegeKartenFuerDieSichtprobeAnAsync(string slug, string zweitesBoard, string verbindung)
    {
        var aufgaben = new AufgabeApi(instanz);
        var nurImArchiv = await LegeKarteAnAsync(aufgaben, "Nur im Archiv", slug);
        var gemeinsame = await LegeKarteAnAsync(aufgaben, "Auch auf dem zweiten Board", slug);
        await Zweitplatz.PlatziereAuchAsync(verbindung, gemeinsame, zweitesBoard, "Zu erledigen");
        var teilaufgabe = Guid.NewGuid();
        var angelegt = await new TeilaufgabeApi(instanz).LegeAnAsync(mira, gemeinsame.ToString("D"),
            JsonSerializer.Serialize(new { id = teilaufgabe, text = "Teil" }));
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
        using var json = JsonDocument.Parse(angelegt.Inhalt);
        return new BoardarchivSichtprobe.Archivkarten(nurImArchiv, gemeinsame, teilaufgabe, LiesVersion(json.RootElement));
    }

    public async Task PruefeNurDieGemeinsameAufgabeIstSichtbarAsync(Guid alleinImArchiv, Guid auchAufBau)
    {
        var api = new AufgabeApi(instanz);
        var verborgen = await api.LiesAsync(mira, alleinImArchiv.ToString("D"));
        var unbekannt = await api.LiesAsync(mira, Guid.NewGuid().ToString("D"));
        BoardApi.PruefeTitelabweisung(verborgen, 404, "aufgabe.nicht-gefunden");
        Assert.That(verborgen.Koerperbytes.Span.SequenceEqual(unbekannt.Koerperbytes.Span), Is.True);
        using var gemeinsam = LeseJson(await api.LiesAsync(mira, auchAufBau.ToString("D")), 200);
        var boards = gemeinsam.RootElement.GetProperty("boards").EnumerateArray();
        Assert.That(boards.Select(board => board.GetProperty("slug").GetString()), Is.EqualTo(new[] { "bau" }));
    }

    public async Task PruefeAenderungAbgewiesenAsync(HttpMethod methode, string slug, string cookie, bool gestueckelt, int status, string code)
    {
        foreach (var inhaltstyp in Rumpftypen())
        {
            var antwort = await SendeMitRumpfAsync(methode, slug, cookie, gestueckelt, inhaltstyp);
            BoardApi.PruefeTitelabweisung(antwort, status, code);
            if (status == 404)
            {
                var unbekannt = await SendeMitRumpfAsync(methode, "gibt-es-nicht", cookie, gestueckelt, inhaltstyp);
                BoardApi.PruefeTitelabweisung(unbekannt, status, code);
                Assert.That(antwort.Koerperbytes.Span.SequenceEqual(unbekannt.Koerperbytes.Span), Is.True);
            }
        }
    }

    public async Task PruefeAenderungTrotzRumpfAsync(HttpMethod methode, string slug, string cookie, bool gestueckelt)
    {
        foreach (var inhaltstyp in Rumpftypen())
        {
            using var antwort = LeseJson(await SendeMitRumpfAsync(methode, slug, cookie, gestueckelt, inhaltstyp), 200);
            Assert.That(antwort.RootElement.GetProperty("slug").GetString(), Is.EqualTo(slug));
        }
    }

    public async Task PruefeStromEndetBeimArchivierenAsync(string slug, string titel)
    {
        using var strom = await instanz.OeffneStromAsync($"/api/ereignisse?board={slug}", mira, null, 10);
        var schlussrahmen = strom.LiesNaechstenAsync();
        await ArchiviereAsync(slug, titel);

        var frist = TimeSpan.FromSeconds(1);
        var rahmen = await schlussrahmen.WaitAsync(frist);
        Assert.That(rahmen?.Art, Is.EqualTo("zugriff.beendet"));
        Assert.That(rahmen?.Daten, Is.EqualTo("{}"));
        Assert.That(await strom.LiesNaechstenAsync().WaitAsync(frist), Is.Null);
    }

    public async Task PruefeStroemeEndenNurAufDemArchiviertenBoardAsync(string slug, string titel, string tom,
        string superadmin, string key, string zweitesBoard)
    {
        var archivstrom = $"/api/ereignisse?board={slug}";
        using var stromMi = await instanz.OeffneStromAsync(archivstrom, mira, null, 15);
        using var stromTk = await instanz.OeffneStromAsync(archivstrom, tom, null, 15);
        using var stromSa = await instanz.OeffneStromAsync(archivstrom, superadmin, null, 15);
        using var stromKey = await instanz.OeffneStromAsync(archivstrom, null, key, 15);
        using var stromBau = await instanz.OeffneStromAsync($"/api/ereignisse?board={zweitesBoard}", tom, null, 15);
        var schluesse = new[] { stromMi, stromTk, stromSa, stromKey }.Select(LiesSchlussUndEndeAsync).ToArray();

        await ArchiviereAsync(slug, titel);

        await Task.WhenAll(schluesse).WaitAsync(TimeSpan.FromSeconds(1));
        const string neuesBau = "Bau neu";
        var umbenannt = await _boards.SetzeTitelAsync(zweitesBoard, mira, """{"titel":"Bau neu"}""");
        BoardApi.PruefeTitelantwort(umbenannt, zweitesBoard, neuesBau);
        var bestaetigung = await stromBau.LiesNaechstenAsync().WaitAsync(TimeSpan.FromSeconds(3));
        Assert.That(bestaetigung?.Art, Is.EqualTo("board.umbenannt"), "Der Strom des zweiten Boards bleibt offen und bekommt keinen Archivschluss.");
    }

    private static async Task LiesSchlussUndEndeAsync(Stromoeffnung strom)
    {
        var rahmen = await strom.LiesNaechstenAsync();
        Assert.That(rahmen?.Art, Is.EqualTo("zugriff.beendet"));
        Assert.That(rahmen?.Daten, Is.EqualTo("{}"));
        Assert.That(await strom.LiesNaechstenAsync(), Is.Null);
    }

    private Task<Apiantwort> SendeMitRumpfAsync(HttpMethod methode, string slug, string cookie, bool gestueckelt, string inhaltstyp)
    {
        var rumpf = "[".PadRight(64 * 1024);
        return instanz.SendeAsync(new Apianfrage(methode, Archivierungsweg(slug), rumpf, inhaltstyp,
            Cookie: cookie, Gestueckelt: gestueckelt, KoerperbytesLesen: true));
    }

    private async Task<Guid> LegeKarteAnAsync(AufgabeApi aufgaben, string titel, string slug)
    {
        using var karte = LeseJson(await aufgaben.LegeAnAsync(mira, titel, slug, []), 201);
        return karte.RootElement.GetProperty("id").GetGuid();
    }

    private static int LiesVersion(JsonElement teilaufgabe) => teilaufgabe.GetProperty("version").GetInt32();

    private static string Archivierungsweg(string slug) => $"/api/boards/{slug}/archivierung";

    private async Task<JsonDocument> AendereAsync(HttpMethod methode, string slug, string titel)
    {
        var antwort = await instanz.SendeAsync(new Apianfrage(methode, Archivierungsweg(slug), Cookie: mira));
        var dokument = LeseJson(antwort, 200);
        PruefeBoarddaten(dokument.RootElement, slug, titel);
        return dokument;
    }

    private async Task<JsonDocument> LiesArchivAsync() =>
        LeseJson(await instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/archivierte-boards", Cookie: mira)), 200);

    private async Task PruefeAuswahlAsync(string slug, string titel, bool sichtbar)
    {
        using var auswahl = LeseJson(await _boards.LiesAuswahlAsync(mira, "?sortierung=zuletzt"), 200);
        using var suche = LeseJson(await _boards.SucheAsync(titel, mira), 200);
        Assert.That(HatEintrag(auswahl, slug), Is.EqualTo(sichtbar));
        Assert.That(HatEintrag(suche, slug), Is.EqualTo(sichtbar));
        if (!sichtbar)
        {
            Assert.That(auswahl.RootElement.GetProperty("archivierte").GetInt32(), Is.EqualTo(1));
        }
    }

    private static bool HatEintrag(JsonDocument auswahl, string slug) =>
        auswahl.RootElement.GetProperty("boards").EnumerateArray().Any(board => board.GetProperty("slug").GetString() == slug);

    private static void PruefeBoarddaten(JsonElement board, string slug, string titel)
    {
        Assert.That(board.GetProperty("slug").GetString(), Is.EqualTo(slug));
        Assert.That(board.GetProperty("titel").GetString(), Is.EqualTo(titel));
    }

    private static JsonDocument LeseJson(Apiantwort antwort, int status)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        Assert.That(antwort.Kopfzeilen, Has.Some.StartWith("content-type: application/json"));
        return JsonDocument.Parse(antwort.Inhalt);
    }
}
