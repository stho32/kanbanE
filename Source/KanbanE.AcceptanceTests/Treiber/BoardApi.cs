using System.Net.Sockets;
using System.Text.Json;
using KanbanE.AcceptanceTests.Testsprache;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class BoardApi(Testinstanz instanz)
{
    public Task<Apiantwort> LegeAnAsync(string titel, string? cookie, string? herkunft = null)
    {
        var inhalt = JsonSerializer.Serialize(new { titel });
        return SendeAsync(inhalt, cookie, herkunft: herkunft);
    }

    public Task<Apiantwort> SendeAsync(string inhalt, string? cookie, string inhaltstyp = "application/json",
        string? herkunft = null, bool gestueckelt = false)
    {
        return instanz.SendeAsync(new Apianfrage(HttpMethod.Post, "/api/boards", inhalt, inhaltstyp, cookie, herkunft,
            Gestueckelt: gestueckelt));
    }

    public Task<Apiantwort> LiesAsync(string slug, string? cookie, string abfrage = "") =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, $"/api/boards/{slug}{abfrage}", Cookie: cookie));

    public Task<Apiantwort> SetzeTitelAsync(string slug, string? cookie, string rumpf,
        string inhaltstyp = "application/json", bool gestueckelt = false, string? autorisierung = null, string? herkunft = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Put, $"/api/boards/{Uri.EscapeDataString(slug)}/titel", rumpf,
            inhaltstyp, Cookie: cookie, Herkunft: herkunft, Gestueckelt: gestueckelt, Autorisierung: autorisierung));

    public Task LiesBoardstromAsync(string slug, string cookie, Func<Func<Task<Stromrahmen?>>, Task> pruefe) =>
        instanz.LiesStromrahmenAsync(Strompfad(slug), cookie, pruefe, fristInSekunden: 20);

    public async Task PruefeTitelWirdVorDemRumpfAbgewiesenAsync(string slug, string cookie, int status)
    {
        var pfad = $"/api/boards/{Uri.EscapeDataString(slug)}/titel";
        var kopf = await instanz.SendeAngekuendigtenRumpfNieAsync(pfad, cookie, fristInSekunden: 5);
        Assert.That(kopf, Does.StartWith($"HTTP/1.1 {status} "));
    }

    public static void PruefeTitelantwort(Apiantwort antwort, string slug, string titel)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        Assert.That(antwort.Kopfzeilen, Has.Some.StartWith("content-type: application/json"));
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        var board = dokument.RootElement;
        Assert.That(board.EnumerateObject().Select(feld => feld.Name), Is.EquivalentTo(new[] { "slug", "titel" }));
        Assert.That(board.GetProperty("slug").GetString(), Is.EqualTo(slug));
        Assert.That(board.GetProperty("titel").GetString(), Is.EqualTo(titel));
    }

    public static void PruefeTitelabweisung(Apiantwort antwort, int status, string fehler)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), antwort.Inhalt);
        Assert.That(antwort.Kopfzeilen, Has.Some.StartWith("content-type: application/json"));
        Assert.That(antwort.Inhalt, Is.EqualTo(JsonSerializer.Serialize(new { fehler })));
    }

    public async Task PruefeTitelAsync(string slug, string cookie, string titel)
    {
        var antwort = await LiesAsync(slug, cookie);
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
        using var dokument = JsonDocument.Parse(antwort.Inhalt);
        Assert.That(dokument.RootElement.GetProperty("slug").GetString(), Is.EqualTo(slug));
        Assert.That(dokument.RootElement.GetProperty("titel").GetString(), Is.EqualTo(titel));
    }

    public Task<Apiantwort> SendeKopieAsync(string slug, string rumpf, string? cookie, bool gestueckelt = false,
        string inhaltstyp = "application/json", string? autorisierung = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Post, $"/api/boards/{Uri.EscapeDataString(slug)}/kopien",
            rumpf, inhaltstyp, Cookie: cookie, Gestueckelt: gestueckelt, Autorisierung: autorisierung));

    public Task<Apiantwort> BewegeAsync(string slug, string? cookie, Guid aufgabe, int spalte, int? platz)
    {
        var felder = new Dictionary<string, object> { ["aufgabe"] = aufgabe, ["spalte"] = spalte };
        if (platz is int gewuenschterPlatz)
        {
            felder["index"] = gewuenschterPlatz - 1;
        }

        return SendeBewegungAsync(slug, cookie, JsonSerializer.Serialize(felder));
    }

    public Task<Apiantwort> LiesInfoAsync(string slug, string? cookie) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, $"/api/boards/{Uri.EscapeDataString(slug)}/info", Cookie: cookie));

    public Task<Apiantwort> LiesTranskriptwertAsync(string slug, string cookie) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, $"/api/boards/{Uri.EscapeDataString(slug)}/transkripte", Cookie: cookie));

    public Task<Apiantwort> SetzeInfoAsync(string slug, string? cookie, string rumpf, string? inhaltstyp, bool gestueckelt, string? herkunft,
        string? abrufstelle) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Put, $"/api/boards/{Uri.EscapeDataString(slug)}/info", rumpf, inhaltstyp,
            Cookie: cookie, Herkunft: herkunft, AbrufStelle: abrufstelle, Gestueckelt: gestueckelt));

    public Task<string?> SetzeInfoMitNieGeliefertemRumpfAsync(string slug, string cookie, int fristInSekunden) =>
        instanz.SendeAngekuendigtenRumpfNieAsync($"/api/boards/{Uri.EscapeDataString(slug)}/info", cookie, fristInSekunden);

    public Task<Apiantwort> VersucheStromAsync(string slug, string? cookie, string? abrufstelle, string? herkunft = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, Strompfad(slug), Cookie: cookie, Herkunft: herkunft, AbrufStelle: abrufstelle));

    public Task LiesStromAsync(string slug, string cookie, Func<Func<Task<string>>, Task> pruefe, int fristInSekunden) =>
        instanz.LiesStromAsync(Strompfad(slug), cookie, pruefe, fristInSekunden);

    public Task<Apiantwort> VersucheStromMitAbfrageAsync(string abfrage, string cookie) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, "/api/ereignisse" + abfrage, Cookie: cookie));

    private static string Strompfad(string slug) => $"/api/ereignisse?board={Uri.EscapeDataString(slug)}";

    public Task<Apiantwort> SendeBewegungAsync(string slug, string? cookie, string rumpf, string inhaltstyp = "application/json",
        bool gestueckelt = false, string? herkunft = null) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Post, $"/api/boards/{slug}/bewegen", rumpf, inhaltstyp, cookie, herkunft, Gestueckelt: gestueckelt));

    public Task<string?> BeginneGrossenKartenzugAsync(string slug, string cookie, string anfang) =>
        instanz.SendeOffenenChunkAsync($"/api/boards/{slug}/bewegen", cookie, anfang);

    public Task<Apiantwort> LiesSeiteAsync(string slug, int spalteId, string? cookie, string abfrage = "") =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, $"/api/boards/{slug}/spalten/{spalteId}/karten{abfrage}", Cookie: cookie));

    public Task<Apiantwort> LiesAuswahlAsync(string? cookie, string abfrage = "?sortierung=zuletzt&proSeite=1") =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Get, $"/api/boards{abfrage}", Cookie: cookie));

    public Task<Apiantwort> SucheAsync(string text, string? cookie, bool mitSortierung = false, int seite = 1, int proSeite = 40)
    {
        var abfrage = FormattableString.Invariant($"?q={Uri.EscapeDataString(text)}&seite={seite}&proSeite={proSeite}");
        if (mitSortierung)
        {
            abfrage += "&sortierung=zuletzt";
        }

        return LiesAuswahlAsync(cookie, abfrage);
    }

    public Task<Apiantwort> MerkeAsync(string slug, string? cookie, string? inhalt = null, bool gestueckelt = false) =>
        instanz.SendeAsync(new Apianfrage(HttpMethod.Post, $"/api/boards/{slug}/benutzt", inhalt, Cookie: cookie,
            Gestueckelt: gestueckelt));

    public async Task<bool> WeistOffenenMerkrumpfAbAsync(string slug, string cookie)
    {
        try
        {
            var status = await instanz.SendeOffenenChunkAsync($"/api/boards/{slug}/benutzt", cookie, "x");
            return status is null || status.StartsWith("HTTP/1.1 413 ", StringComparison.Ordinal);
        }
        catch (IOException fehler) when (fehler.InnerException is SocketException { SocketErrorCode: SocketError.ConnectionReset })
        {
            // Die Board-Nutzung darf eine Anfrage mit Körper durch Verbindungsabbruch abweisen.
            return true;
        }
    }

    public async Task PruefeGleichzeitigeAnlageAsync(string titel, string cookie, int anzahl)
    {
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var anfragen = new Task<Apiantwort>[anzahl];
        for (var index = 0; index < anzahl; index++)
        {
            anfragen[index] = LegeNachStartAnAsync(start.Task, titel, cookie);
        }

        start.SetResult();
        var antworten = await Task.WhenAll(anfragen);
        Assert.That(antworten.Count(antwort => antwort.Status == 201), Is.EqualTo(1));
        Assert.That(antworten.Count(antwort => antwort.Status == 409), Is.EqualTo(anzahl - 1));
    }

    private async Task<Apiantwort> LegeNachStartAnAsync(Task start, string titel, string cookie)
    {
        await start;
        return await LegeAnAsync(titel, cookie);
    }
}
