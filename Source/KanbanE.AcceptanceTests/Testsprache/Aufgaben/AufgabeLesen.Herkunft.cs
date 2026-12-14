using System.Text.Json;
using KanbanE.AcceptanceTests.Testumgebung;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

// Bausteine der Testfälle „Herkunft über die API“ (R00047 K1–K3, B0541) in der Testwelt aus R00042; das Register kommt über die
// Anwendung (I0024). Das Element geht roh hinaus: Treiber mit wörtlichem Request-Target (Angriffsmatrix I0108, „L2 roh“).
internal sealed partial class AufgabeLesen
{
    public async Task GegebenDieAnwendungAsync(string kuerzel, string name)
    {
        var angelegt = await new AnwendungsregisterApi(_welt.Instanz).LegeAnAsync(Superadmin, new Anwendungszeile(kuerzel, name, null));
        Assert.That(angelegt.Status, Is.EqualTo(201), angelegt.Inhalt);
    }

    public Task GegebenDieHerkuenfteAsync(Guid aufgabe, string kuerzel, IEnumerable<string> verweise) =>
        Herkunftsbestand.GibAsync(_welt.Testdatenbank, aufgabe, kuerzel, verweise);

    public static string Herkunftsweg(Guid aufgabe, string rohesElement) => $"{Pfadanfang}{aufgabe}/herkunft/{rohesElement}";

    public Task<Rohantwort> WennHerkunftGesetztWirdAsync(string? cookie, Guid aufgabe, string rohesElement, params string[] kopfzeilen) =>
        WennHerkunftGerufenWirdAsync("PUT", cookie, Herkunftsweg(aufgabe, rohesElement), kopfzeilen);

    public Task<Rohantwort> WennHerkunftEntferntWirdAsync(string? cookie, Guid aufgabe, string rohesElement, params string[] kopfzeilen) =>
        WennHerkunftGerufenWirdAsync("DELETE", cookie, Herkunftsweg(aufgabe, rohesElement), kopfzeilen);

    public Task<Rohantwort> WennHerkunftGerufenWirdAsync(string methode, string? cookie, string ziel, IReadOnlyList<string>? kopfzeilen = null,
        string? rumpf = null)
    {
        var zeilen = new List<string>(kopfzeilen ?? []);
        if (cookie is not null)
        {
            zeilen.Add("Cookie: " + cookie);
        }

        return _welt.Instanz.SendeRohMitMethodeAsync(methode, ziel, zeilen, rumpf);
    }

    public Task<string?> WennNurDerKopfAngekuendigtWirdAsync(string cookie, string ziel, int inhaltslaenge, string methode) =>
        _welt.Instanz.SendeNurKopfAsync(ziel, cookie, inhaltslaenge, methode);

    public Task<string?> WennEinUnendlicherChunkAnDenWegKommtAsync(string cookie, string ziel, int laenge, string methode) =>
        _welt.Instanz.SendeOffenenChunkAsync(ziel, cookie, new string(' ', laenge), methode);

    public Task<Apiantwort> WennDieAnwendungEntferntWirdAsync(string cookie, string kuerzel) =>
        new AnwendungsregisterApi(_welt.Instanz).EntferneAsync(cookie, kuerzel);

    public async Task WennDerSuperadminDasAnwendungskuerzelWechseltAsync(string bisher, string neu)
    {
        var register = new AnwendungsregisterApi(_welt.Instanz);
        var antwort = await register.WechsleKuerzelAsync(Superadmin, bisher, neu, "true");
        Assert.That(antwort.Status, Is.EqualTo(200), antwort.Inhalt);
    }

    public async Task DannKannNurDieAktuelleAnwendungHerkunftAendernAsync(Guid aufgabe, string alt, string aktuell,
        string vorhandenerVerweis, string neuerVerweis)
    {
        var vorher = await HerkunftsbestandVonAsync(aufgabe);
        var mi = await MiAsync();
        var setzen = await WennHerkunftGesetztWirdAsync(mi, aufgabe, $"{alt}%3A{neuerVerweis}");
        var entfernen = await WennHerkunftEntferntWirdAsync(mi, aufgabe, $"{alt}%3A{vorhandenerVerweis}");
        var abweisung = (400, """{"fehler":"herkunft.anwendung-unbekannt"}""");
        Assert.That((setzen.Status, Text(setzen)), Is.EqualTo(abweisung));
        Assert.That((entfernen.Status, Text(entfernen)), Is.EqualTo(abweisung));
        Assert.That(await HerkunftsbestandVonAsync(aufgabe), Is.EqualTo(vorher));

        var gesetzt = await WennHerkunftGesetztWirdAsync(mi, aufgabe, $"{aktuell}%3A{neuerVerweis}");
        var entfernt = await WennHerkunftEntferntWirdAsync(mi, aufgabe, $"{aktuell}%3A{vorhandenerVerweis}");
        Assert.That(gesetzt.Status, Is.EqualTo(200), Text(gesetzt));
        Assert.That(entfernt.Status, Is.EqualTo(200), Text(entfernt));
        using var aufgabenstand = JsonDocument.Parse(entfernt.Koerper);
        Assert.That(Herkunft(aufgabenstand.RootElement), Is.EqualTo(new[] { $"{aktuell}:{neuerVerweis}" }));
    }

    public Task<string> HerkunftsbestandVonAsync(Guid aufgabe) => Herkunftsbestand.BestandAsync(_welt.Testdatenbank, aufgabe);

    public Task<string> HerkunftshistorieVonAsync(Guid aufgabe) => Herkunftsbestand.HistorieAsync(_welt.Testdatenbank, aufgabe);

    public Task<int> AnwendungIdAsync(string kuerzel) => Herkunftsbestand.AnwendungIdAsync(_welt.Testdatenbank, kuerzel);

    public async Task<IReadOnlyList<Protokollzeile>> HerkunftszeilenAsync(int erfolgreiche)
    {
        await _welt.ProtokollEnthaeltAsync(_ => Herkunftszeilen().Count(zeile => zeile.Ereignis == "aufgabe.herkunft") >= erfolgreiche);
        return Herkunftszeilen();
    }

    private IReadOnlyList<Protokollzeile> Herkunftszeilen() =>
        _welt.Konsolenprotokoll().Where(zeile => zeile.Ereignis.StartsWith("aufgabe.herkunft", StringComparison.Ordinal)).ToList();

    public async Task<IReadOnlyList<Protokollzeile>> CommitzeilenAsync(int erfolgreiche)
    {
        await _welt.ProtokollEnthaeltAsync(_ => Commitzeilen().Count(zeile => zeile.Ereignis == "aufgabe.commits") >= erfolgreiche);
        return Commitzeilen();
    }

    private IReadOnlyList<Protokollzeile> Commitzeilen() =>
        _welt.Konsolenprotokoll().Where(zeile => zeile.Ereignis == "aufgabe.commits" || zeile.Ereignis == "aufgabe.abgewiesen").ToList();

    public static JsonElement DannNenntDieAufgabeDieHerkunft(Rohantwort antwort, int version, params string[] herkunft)
    {
        Assert.That(antwort.Status, Is.EqualTo(200), Text(antwort));
        Assert.That(antwort.Kopfzeilen, Does.Contain("cache-control: no-store"));
        using var json = JsonDocument.Parse(antwort.Koerper);
        var aufgabe = json.RootElement.Clone();
        Assert.That(aufgabe.GetProperty("version").GetInt32(), Is.EqualTo(version), Text(antwort));
        Assert.That(Herkunft(aufgabe), Is.EqualTo(herkunft));
        return aufgabe;
    }

    public static string[] Herkunft(JsonElement aufgabe) =>
        aufgabe.GetProperty("herkunft").EnumerateArray()
            .Select(angabe => angabe.GetProperty("anwendung").GetString() + ":" + angabe.GetProperty("verweis").GetString()).ToArray();

    public static void DannWurdeRohAbgewiesen(Rohantwort antwort, int status, string fehler)
    {
        Assert.That(antwort.Status, Is.EqualTo(status), Text(antwort));
        Assert.That(Text(antwort), Is.EqualTo($"{{\"fehler\":\"{fehler}\"}}"), "nur der Code, kein Echo");
    }

    public static string Text(Rohantwort antwort) => System.Text.Encoding.UTF8.GetString(antwort.Koerper);
}
