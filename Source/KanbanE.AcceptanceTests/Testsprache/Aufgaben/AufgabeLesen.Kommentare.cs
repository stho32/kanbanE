using System.Text.Json;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

// Bausteine der Testfälle „Kommentieren über die API“ (R00049 K1–K3, B0577) in der Testwelt aus R00042: Login nur auf „Entwicklung“,
// Rechnung auch auf „Personal“, Gehalt nur auf „Personal“.
internal sealed partial class AufgabeLesen
{
    private KommentarApi Kommentare => new(_welt.Instanz);

    public Task<Apiantwort> WennKommentiertWirdAsync(string? cookie, Guid aufgabe, string text) =>
        Kommentare.HaengeAnAsync(cookie, aufgabe.ToString(), JsonSerializer.Serialize(new { text }));

    // R00120 (I0241): eine Aufgabe, die im Februar 2026 angelegt wurde (Superadmin, Nachtrag am Anlegen) — nur so lässt sich später nachtragen.
    public async Task<Guid> GegebenEineAltlastAsync(string titel)
    {
        var antwort = await Api.SendeAsync(
            JsonSerializer.Serialize(new { titel, board = AufgabeAnlegen.Board, zeitpunkt = "2026-02-01T08:00:00Z" }), Superadmin);
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        using var json = JsonDocument.Parse(antwort.Inhalt);
        return json.RootElement.GetProperty("id").GetGuid();
    }

    public Task<Apiantwort> WennNachgetragenWirdAsync(string? cookie, Guid aufgabe, string text, string zeitpunkt) =>
        Kommentare.HaengeAnAsync(cookie, aufgabe.ToString(), JsonSerializer.Serialize(new { text, zeitpunkt }));

    public Task<Apiantwort> WennRohKommentiertWirdAsync(string? cookie, string kennung, string koerper, string inhaltstyp = "application/json",
        string? autorisierung = null, string? herkunft = null, IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null,
        bool gestueckelt = false) =>
        Kommentare.HaengeAnAsync(cookie, kennung, koerper, inhaltstyp, autorisierung, herkunft, zusatzkoepfe, gestueckelt);

    public Task<Apiantwort> WennKommentareGelesenWerdenAsync(string? cookie, string kennung, string abfrage = "", string? autorisierung = null,
        IReadOnlyList<KeyValuePair<string, string>>? zusatzkoepfe = null) =>
        Kommentare.LiesAsync(cookie, kennung, abfrage, autorisierung, zusatzkoepfe);

    public Task<Rohantwort> WennDerKommentarwegRohGerufenWirdAsync(string methode, string? cookie, string ziel, IReadOnlyList<string>? kopfzeilen = null,
        string? rumpf = null) =>
        Kommentare.RufeRohAsync(methode, cookie, ziel, kopfzeilen, rumpf);

    public Task<string?> WennEinKommentarkoerperAngekuendigtWirdAsync(string cookie, Guid aufgabe, int inhaltslaenge) =>
        Kommentare.KuendigeKoerperAnAsync(cookie, aufgabe, inhaltslaenge);

    public Task<string?> WennEinUnendlicherKommentarChunkKommtAsync(string cookie, Guid aufgabe, int laenge) =>
        Kommentare.SendeUnendlichenChunkAsync(cookie, aufgabe, laenge);

    public Task GegebenDieKommentareAsync(Guid aufgabe, string anmeldename, string praefix, int anzahl) =>
        Kommentarbestand.GibAsync(_welt.Testdatenbank, aufgabe, anmeldename, praefix, anzahl);

    public Task<string> KommentarbestandVonAsync(Guid aufgabe) => Kommentarbestand.BestandAsync(_welt.Testdatenbank, aufgabe);

    public Task<string> KommentarzeilenVonAsync(Guid aufgabe) => Kommentarbestand.ZeilenAsync(_welt.Testdatenbank, aufgabe);

    public async Task<IReadOnlyList<Protokollzeile>> KommentarzeilenImProtokollAsync(Func<IReadOnlyList<Protokollzeile>, bool> genug)
    {
        await _welt.ProtokollEnthaeltAsync(_ => genug(KommentarzeilenImProtokoll()));
        return KommentarzeilenImProtokoll();
    }

    private IReadOnlyList<Protokollzeile> KommentarzeilenImProtokoll() =>
        _welt.Konsolenprotokoll().Where(zeile => zeile.Ereignis.StartsWith("kommentar", StringComparison.Ordinal)).ToList();

    public static JsonElement DannIstAngehaengt(Apiantwort antwort, string text, string kuerzel)
    {
        Assert.That(antwort.Status, Is.EqualTo(201), antwort.Inhalt);
        DannIstNichtZwischengespeichert(antwort);
        Assert.That(antwort.Kopfzeilen, Has.None.StartsWith("location:"), "kein Leseweg je Kommentar (E9)");
        using var json = JsonDocument.Parse(antwort.Inhalt);
        var kommentar = json.RootElement.Clone();
        Assert.That(Felder(kommentar), Is.EqualTo(new[] { "geschriebenAm", "id", "nachgetragen", "person", "text", "ueber", "zeitpunkt" }));
        Assert.That(Felder(kommentar.GetProperty("person")), Is.EqualTo(new[] { "kuerzel", "name" }));
        Assert.That(kommentar.GetProperty("text").GetString(), Is.EqualTo(text));
        Assert.That(kommentar.GetProperty("person").GetProperty("kuerzel").GetString(), Is.EqualTo(kuerzel));
        Assert.That(kommentar.GetProperty("zeitpunkt").GetDateTimeOffset(), Is.EqualTo(DateTimeOffset.UtcNow).Within(TimeSpan.FromMinutes(5)));
        Assert.That(kommentar.GetProperty("geschriebenAm").GetDateTimeOffset(), Is.EqualTo(kommentar.GetProperty("zeitpunkt").GetDateTimeOffset()), "ohne Nachtrag gleich");
        Assert.That(kommentar.GetProperty("nachgetragen").GetBoolean(), Is.False);
        return kommentar;
    }

    public static Kommentarseitenbild DannIstDieSeite(Apiantwort antwort)
    {
        var seite = DannIstGelesen(antwort);
        Assert.That(Felder(seite), Is.SubsetOf(new[] { "anzahl", "frueher", "kommentare" }).And.Contains("anzahl").And.Contains("kommentare"));
        var texte = seite.GetProperty("kommentare").EnumerateArray().Select(kommentar => kommentar.GetProperty("text").GetString()!).ToArray();
        string? frueher = null;
        if (seite.TryGetProperty("frueher", out var cursor))
        {
            frueher = cursor.GetRawText();
        }

        return new Kommentarseitenbild(seite.GetProperty("anzahl").GetInt32(), texte, frueher, seite);
    }

    public static string[] Nummerntexte(string praefix, int ab, int anzahl) =>
        Enumerable.Range(ab, anzahl).Select(nummer => praefix + nummer).ToArray();
}

internal sealed record Kommentarseitenbild(int Anzahl, string[] Texte, string? Frueher, JsonElement Seite);
